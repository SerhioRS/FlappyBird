using System;
using Game.Core.Entities;
using Game.Units;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Управляет прицелом лидера только вводом игрока: без режима прицеливания точка берётся под курсором,
    /// при удержании правой кнопки мыши — строго в центре экрана под перекрестием. Автонаведение на врагов
    /// для управляемого бойца не выполняется.
    /// </summary>
    public sealed class LeaderAimController : IDisposable
    {
        /// <summary>Высота плоскости запасного прицеливания над позицией лидера.</summary>
        private const float AimPlaneHeight = 1f;

        /// <summary>Максимальная дистанция точки прицела от камеры.</summary>
        private const float MaxAimDistance = 200f;

        /// <summary>Ёмкость буфера пересечений луча камеры для поиска точки прицела.</summary>
        private const int MaxAimHits = 32;

        private readonly RaycastHit[] _aimHits = new RaycastHit[MaxAimHits];

        private IPlayerInput _input;
        private ICameraProvider _cameras;
        private IUnitService _units;
        private Unit _controlled;
        private AimReticle _reticle;
        private bool _cursorLocked;

        /// <summary>Подготавливает контроллер и создаёт скрытое перекрестие для режима прицеливания.</summary>
        public void Compose(IPlayerInput input, ICameraProvider cameras, IUnitService units)
        {
            Dispose();
            _input = input;
            _cameras = cameras;
            _units = units;

            GameObject reticleObject = new GameObject("AimReticle");
            _reticle = reticleObject.AddComponent<AimReticle>();
            _reticle.SetVisible(false);
        }

        /// <summary>
        /// Обновляет флаги управления, точку прицела и поворот текущего лидера. Вызывается после обновления
        /// камеры, чтобы луч прицела совпадал с текущим кадром.
        /// </summary>
        public void Tick()
        {
            if (_input == null || _units == null) return;

            Unit leader = _units.MainUnit;
            if (!ReferenceEquals(_controlled, leader))
            {
                if (_controlled != null) _controlled.SetPlayerControlled(false);
                _controlled = leader;
                if (_controlled != null)
                {
                    _controlled.SetPlayerControlled(true);
                    _controlled.HasTarget = false;
                }
            }
            else if (_controlled != null && !_controlled.IsPlayerControlled)
            {
                // Тот же экземпляр из пула мог быть заново выдан и сбросить флаг управления в Compose.
                _controlled.SetPlayerControlled(true);
                _controlled.HasTarget = false;
            }

            if (leader == null || !leader.IsAlive)
            {
                SetAimState(false);
                return;
            }

            bool aiming = _input.AimHeld;
            SetAimState(aiming);

            // Управляемый боец не получает цель от системы автонаведения: даже если прежний флаг остался,
            // он сбрасывается до выбора ручной точки.
            leader.HasTarget = false;

            Vector2 screenPosition = aiming
                ? new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)
                : _input.AimScreenPosition;
            Vector3 aimPoint = ResolveAimPoint(leader.transform.position, screenPosition, out Vector3 aimDirection);
            leader.SetAimPoint(aimPoint, aimDirection);
            leader.FireRequested = _input.FireHeld;
            leader.FaceTowards(aimPoint);
        }

        /// <summary>Показывает перекрестие и блокирует курсор на время прицеливания либо возвращает обычный курсор.</summary>
        private void SetAimState(bool aiming)
        {
            _reticle?.SetVisible(aiming);

            if (aiming)
            {
                if (Cursor.lockState != CursorLockMode.Locked) Cursor.lockState = CursorLockMode.Locked;
                if (Cursor.visible) Cursor.visible = false;
                _cursorLocked = true;
            }
            else if (_cursorLocked)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                _cursorLocked = false;
            }
        }

        /// <summary>
        /// Строит точку прицела по лучу из камеры через экранную позицию. Сначала берётся ближайшее допустимое
        /// физическое пересечение, затем горизонтальная плоскость на высоте груди лидера и запасное направление.
        /// </summary>
        private Vector3 ResolveAimPoint(Vector3 leaderPosition, Vector2 screenPosition, out Vector3 aimDirection)
        {
            Camera camera = _cameras?.Camera;
            if (camera != null)
            {
                Ray ray = camera.ScreenPointToRay(screenPosition);
                aimDirection = ray.direction;

                if (TryRaycastAimPoint(ray, out Vector3 hitPoint)) return hitPoint;

                Plane plane = new Plane(Vector3.up, new Vector3(0f, leaderPosition.y + AimPlaneHeight, 0f));
                if (plane.Raycast(ray, out float enter) && enter > 0f && enter <= MaxAimDistance)
                {
                    Vector3 point = ray.GetPoint(enter);
                    Vector3 planar = point - leaderPosition;
                    planar.y = 0f;
                    if (planar.sqrMagnitude > 0.16f) return point;
                }

                return ray.origin + ray.direction * MaxAimDistance;
            }

            Vector3 forward = _controlled != null ? _controlled.transform.forward : Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            aimDirection = forward.normalized;
            return leaderPosition + aimDirection * 10f + Vector3.up * AimPlaneHeight;
        }

        /// <summary>
        /// Ищет ближайшее пересечение луча камеры вне собственных бойцов. Союзники пропускаются, чтобы
        /// перекрестие и выстрел не цеплялись за модель между камерой и целью.
        /// </summary>
        private bool TryRaycastAimPoint(Ray ray, out Vector3 point)
        {
            point = default;
            int count = Physics.RaycastNonAlloc(
                ray, _aimHits, MaxAimDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);

            float nearest = float.MaxValue;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _aimHits[i];
                Collider collider = hit.collider;
                if (collider == null) continue;
                if (collider.GetComponentInParent<Unit>() != null) continue;
                if (hit.distance < 0.01f) continue;

                if (hit.distance < nearest)
                {
                    nearest = hit.distance;
                    point = hit.point;
                    found = true;
                }
            }

            return found;
        }

        /// <summary>Снимает управление с лидера, освобождает курсор и уничтожает перекрестие.</summary>
        public void Dispose()
        {
            if (_controlled != null)
            {
                _controlled.SetPlayerControlled(false);
                _controlled = null;
            }

            if (_cursorLocked)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                _cursorLocked = false;
            }

            if (_reticle != null)
            {
                UnityEngine.Object.Destroy(_reticle.gameObject);
                _reticle = null;
            }

            _input = null;
            _cameras = null;
            _units = null;
        }
    }
}
