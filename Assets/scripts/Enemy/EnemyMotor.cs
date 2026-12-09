using System;
using Game.Configs;
using Game.Core;
using Game.Units;
using UnityEngine;

namespace Game.Enemy
{
    public sealed class EnemyMotor : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float _rotationSpeed = 600f;
        [SerializeField, Min(0.05f)] private float _targetSearchInterval = 0.1f;

        private readonly Collider[] _overlapResults = new Collider[16];
        private GameEvents _events;
        private Rigidbody _rb;
        private EnemyConfig _config;
        private Transform _anchor;
        private Unit _currentTarget;
        private float _nextSearchTime;

        private void Awake() => _rb = GetComponent<Rigidbody>();

        public void Initialize(GameEvents events, Transform anchor, EnemyConfig config)
        {
            _events = events;
            _anchor = anchor;
            _config = config;
            _currentTarget = null;
            _nextSearchTime = 0f;

            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
        }

        private void FixedUpdate()
        {
            if (_events == null || !_events.IsRunning || _rb == null) return;

            if (Time.time >= _nextSearchTime)
            {
                _currentTarget = FindClosestUnit();
                _nextSearchTime = Time.time + _targetSearchInterval;
            }

            Transform target = _currentTarget != null && _currentTarget.isActiveAndEnabled
                ? _currentTarget.transform
                : _anchor;

            Vector3 direction = target != null
                ? target.position - transform.position
                : Vector3.left;
            direction.y = 0f;

            if (direction.sqrMagnitude < 0.0001f) return;

            Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, targetRotation, _rotationSpeed * Time.fixedDeltaTime);
            _rb.linearVelocity = transform.forward * _config.MoveSpeed;
        }

        private Unit FindClosestUnit()
        {
            int count = Physics.OverlapSphereNonAlloc(
                transform.position, _config.PlayerFindRadius, _overlapResults);

            Unit closest = null;
            float closestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (!_overlapResults[i].TryGetComponentInParent<Unit>(out Unit unit)) continue;
                if (!unit.isActiveAndEnabled || !unit.IsAlive) continue;

                float distance = (unit.transform.position - transform.position).sqrMagnitude;
                if (distance >= closestDistance) continue;

                closestDistance = distance;
                closest = unit;
            }

            Array.Clear(_overlapResults, 0, count);
            return closest;
        }
    }
}
