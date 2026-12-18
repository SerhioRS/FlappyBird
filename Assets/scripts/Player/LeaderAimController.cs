using System;
using Game.Core.Entities;
using Game.Core.Loop;
using Game.Units;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Переводит курсор мыши в мировую точку прицела лидера, поворачивает его к ней и передаёт запрос огня.
    /// Ведомые бойцы по-прежнему используют автоматический выбор цели.
    /// </summary>
    public sealed class LeaderAimController : IDisposable
    {
        /// <summary>Высота плоскости прицеливания над позицией лидера.</summary>
        private const float AimPlaneHeight = 1f;

        /// <summary>Максимальная дистанция точки прицела от камеры.</summary>
        private const float MaxAimDistance = 200f;

        private IPlayerInput _input;
        private ICameraProvider _cameras;
        private IUnitService _units;
        private IGameLoop _loop;
        private Unit _controlled;

        /// <summary>Подписывает обработку прицела на кадровые обновления сцены.</summary>
        public void Compose(IPlayerInput input, IGameLoop loop, ICameraProvider cameras, IUnitService units)
        {
            Dispose();
            _input = input;
            _loop = loop;
            _cameras = cameras;
            _units = units;
            if (_loop != null) _loop.Updated += OnUpdated;
        }

        /// <summary>Обновляет флаги управления, точку прицела и поворот текущего лидера.</summary>
        private void OnUpdated(float deltaTime)
        {
            if (_input == null || _units == null) return;

            Unit leader = _units.MainUnit;
            if (!ReferenceEquals(_controlled, leader))
            {
                if (_controlled != null) _controlled.SetPlayerControlled(false);
                _controlled = leader;
                if (_controlled != null) _controlled.SetPlayerControlled(true);
            }

            if (leader == null || !leader.IsAlive) return;

            Vector3 aimPoint = ResolveAimPoint(leader.transform.position);
            leader.SetAimPoint(aimPoint);
            leader.FireRequested = _input.FireHeld;
            leader.FaceTowards(aimPoint);
        }

        /// <summary>
        /// Пересекает луч камеры через позицию курсора с горизонтальной плоскостью на высоте груди лидера.
        /// При отсутствии корректного пересечения берёт направление камеры вперёд.
        /// </summary>
        private Vector3 ResolveAimPoint(Vector3 leaderPosition)
        {
            Camera camera = _cameras?.Camera;
            if (camera != null)
            {
                Ray ray = camera.ScreenPointToRay(_input.AimScreenPosition);
                Plane plane = new Plane(Vector3.up, new Vector3(0f, leaderPosition.y + AimPlaneHeight, 0f));
                if (plane.Raycast(ray, out float enter) && enter > 0f && enter <= MaxAimDistance)
                {
                    Vector3 point = ray.GetPoint(enter);
                    Vector3 planar = point - leaderPosition;
                    planar.y = 0f;
                    if (planar.sqrMagnitude > 0.16f) return point;
                }

                Vector3 fallback = camera.transform.forward;
                fallback.y = 0f;
                if (fallback.sqrMagnitude > 0.0001f)
                {
                    return leaderPosition + fallback.normalized * 10f + Vector3.up * AimPlaneHeight;
                }
            }

            Vector3 forward = _controlled != null ? _controlled.transform.forward : Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            return leaderPosition + forward.normalized * 10f + Vector3.up * AimPlaneHeight;
        }

        /// <summary>Отписывает контроллер и снимает с лидера флаг ручного управления и огня.</summary>
        public void Dispose()
        {
            if (_loop != null) _loop.Updated -= OnUpdated;
            if (_controlled != null)
            {
                _controlled.SetPlayerControlled(false);
                _controlled = null;
            }

            _loop = null;
            _input = null;
            _cameras = null;
            _units = null;
        }
    }
}
