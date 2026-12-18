using System;
using Game.Enemies;
using Game.Units;
using UnityEngine;

namespace Game.Weapons
{
    /// <summary>Настройки отдельной ближней атаки. Урон проходит через тот же IWeaponHitHandler, что и выстрел.</summary>
    [Serializable]
    public sealed class MeleeAttackSettings
    {
        [Tooltip("Радиус поиска цели вокруг груди бойца.")]
        [Min(0.1f)] public float range = 1.35f;

        [Tooltip("Базовый урон до личных множителей и критического удара.")]
        [Min(0f)] public float damage = 30f;

        [Tooltip("Минимальная пауза между двумя ближними атаками.")]
        [Min(0.05f)] public float interval = 0.7f;

        [Tooltip("Косинус половины угла атаки. 0,35 соответствует широкому фронту около 140 градусов.")]
        [Range(-1f, 1f)] public float minDirectionDot = 0.35f;

        [Tooltip("Слои, участвующие в поиске цели и проверке препятствий.")]
        public LayerMask hitMask = -1;
    }

    /// <summary>
    /// Отдельная механика ближнего боя для управляемого бойца. UnitWeapon и его hitscan-таймер не участвуют.
    /// Начало атаки задаёт Trigger, а единственный урон приходит из AnimationEvent OnMeleeImpact в клипе.
    /// </summary>
    public sealed class UnitMeleeAttack
    {
        private const float InputBufferDuration = 0.15f;
        private const float StateStartGrace = 0.1f;
        private const int MaxOverlapHits = 24;
        private const int MaxRayHits = 24;

        private readonly Unit _unit;
        private readonly MeleeAttackSettings _settings;
        private readonly Collider[] _overlapHits = new Collider[MaxOverlapHits];
        private readonly RaycastHit[] _rayHits = new RaycastHit[MaxRayHits];
        private IWeaponHitHandler _hitHandler;
        private bool _held;
        private bool _hasControl;
        private bool _attackActive;
        private float _attackAge;
        private float _inputBuffer;
        private float _cooldown;

        public UnitMeleeAttack(Unit unit, MeleeAttackSettings settings)
        {
            _unit = unit;
            _settings = settings ?? new MeleeAttackSettings();
        }

        /// <summary>Подключает общие правила урона, критов, событий и attribution при выдаче бойца.</summary>
        public void Compose(IWeaponHitHandler hitHandler) => _hitHandler = hitHandler;

        /// <summary>Запоминает передний фронт отдельной кнопки ближнего боя.</summary>
        public void SetInput(bool held)
        {
            if (held && !_held) _inputBuffer = InputBufferDuration;
            _held = held;
            _hasControl = true;
        }

        /// <summary>Снимает управление и отменяет ещё не нанесённый удар старого лидера.</summary>
        public void ReleaseControl()
        {
            _hasControl = false;
            _held = false;
            _inputBuffer = 0f;
            CancelAttack();
        }

        /// <summary>Очищает временные команды перед новой выдачей из пула.</summary>
        public void Reset()
        {
            ReleaseControl();
            _cooldown = 0f;
        }

        /// <summary>Принимает ровно один impact из клипа; повторный event той же атаки игнорируется.</summary>
        public void Impact()
        {
            if (!_attackActive) return;
            CancelAttack();
            if (!_hasControl || _unit == null || !_unit.IsAlive || !_unit.IsGrounded || _unit.IsClimbing) return;
            Strike();
        }

        /// <summary>Запускает атаку по вводу; время удара принадлежит импортированному AnimationClip.</summary>
        public void Tick(float deltaTime)
        {
            if (_unit == null || !_unit.IsAlive || deltaTime <= 0f) return;
            _cooldown = Mathf.Max(0f, _cooldown - deltaTime);

            if (_attackActive)
            {
                _attackAge += deltaTime;
                // Если клип закончился без event (старый controller или ошибка импорта), не блокируем бойца
                // навсегда. Grace нужен, потому что Trigger переходит в state не в тот же кадр.
                if (_attackAge >= StateStartGrace && !_unit.IsMeleeAnimationPlaying) CancelAttack();
            }

            if (!_hasControl) return;
            _inputBuffer = Mathf.Max(0f, _inputBuffer - deltaTime);
            // Standing Melee Attack Downward и урон используют одинаковые условия: никакого невидимого
            // удара в воздухе или во время лазанья и никакого древнего буфера после приземления.
            if (!_unit.IsGrounded || _unit.IsClimbing)
            {
                _inputBuffer = 0f;
                CancelAttack();
                return;
            }

            if (_inputBuffer <= 0f || _cooldown > 0f || _attackActive) return;
            _inputBuffer = 0f;
            _cooldown = Mathf.Max(0.05f, _settings.interval);
            _attackActive = true;
            _attackAge = 0f;
            _unit.NotifyMeleeAttack();
        }

        private void CancelAttack()
        {
            _attackActive = false;
            _attackAge = 0f;
        }

        /// <summary>Находит ближайшую цель в фронте и передаёт её в общий обработчик попаданий.</summary>
        private void Strike()
        {
            if (_hitHandler == null || !TryCreateHit(out WeaponHit hit)) return;
            _hitHandler.TryConsume(in hit);
        }

        /// <summary>Строит WeaponHit без поддельного RaycastHit, сохраняя все правила UnitWeaponHitHandler.</summary>
        private bool TryCreateHit(out WeaponHit result)
        {
            result = default;
            Vector3 origin = _unit.transform.position + Vector3.up * 0.55f;
            Vector3 direction = _unit.ViewForward;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) direction = Vector3.forward;
            direction.Normalize();

            int mask = _settings.hitMask.value != 0
                ? _settings.hitMask.value
                : Physics.DefaultRaycastLayers;
            float range = Mathf.Max(0.1f, _settings.range);
            int count = Physics.OverlapSphereNonAlloc(
                origin, range, _overlapHits, mask, QueryTriggerInteraction.Collide);
            float nearestDistance = float.MaxValue;
            bool found = false;

            for (int i = 0; i < count; i++)
            {
                Collider candidate = _overlapHits[i];
                if (candidate == null) continue;
                Enemy enemy = candidate.GetComponentInParent<Enemy>();
                if (enemy == null || !enemy.IsAlive) continue;

                Vector3 center = enemy.transform.position + Vector3.up * 0.45f;
                Vector3 offset = center - origin;
                offset.y = 0f;
                float distance = offset.magnitude;
                if (distance > range || distance < 0.001f) continue;
                if (Vector3.Dot(offset / distance, direction) < _settings.minDirectionDot) continue;

                Vector3 point = candidate.ClosestPoint(origin);
                if (!HasLineOfSight(origin, point, enemy, mask)) continue;
                if (distance >= nearestDistance) continue;

                Vector3 normal = origin - point;
                if (normal.sqrMagnitude < 0.0001f) normal = -direction;
                normal.Normalize();
                result = new WeaponHit(
                    Mathf.Max(0f, _settings.damage), direction, candidate, point, normal, _unit);
                nearestDistance = distance;
                found = true;
            }

            return found;
        }

        /// <summary>Не позволяет ударить сквозь стену или другого персонажа, оказавшегося ближе цели.</summary>
        private bool HasLineOfSight(Vector3 origin, Vector3 point, Enemy target, int mask)
        {
            Vector3 offset = point - origin;
            float distance = offset.magnitude;
            if (distance < 0.01f) return true;

            int count = Physics.RaycastNonAlloc(
                origin,
                offset / distance,
                _rayHits,
                distance + 0.08f,
                mask,
                QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _rayHits[i];
                if (hit.collider == null) continue;
                if (hit.collider.GetComponentInParent<Unit>() == _unit) continue;
                if (hit.collider.GetComponentInParent<Enemy>() == target) continue;
                if (hit.distance < distance - 0.08f) return false;
            }
            return true;
        }
    }
}
