using System;
using Game.Configs;
using Game.Core;
using Game.Enemy;
using UnityEngine;

namespace Game.Units
{
    public sealed class UnitCombat : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] private float _searchInterval = 0.1f;
        [SerializeField, Min(1f)] private float _rotationSpeed = 600f;

        private readonly Collider[] _overlapResults = new Collider[16];
        private GameEvents _events;
        private Rigidbody _rb;
        private UnitConfig _config;
        private LayerMask _enemyLayer;
        private Enemy _currentTarget;
        private float _nextSearchTime;
        private static readonly Quaternion DefaultRotation = Quaternion.Euler(0f, -90f, 0f);

        private void Awake() => _rb = GetComponent<Rigidbody>();

        public void Initialize(GameEvents events, UnitConfig config, LayerMask enemyLayer)
        {
            _events = events;
            _config = config;
            _enemyLayer = enemyLayer;
            _currentTarget = null;
            _nextSearchTime = 0f;
        }

        private void FixedUpdate()
        {
            if (_events == null || !_events.IsRunning || _rb == null) return;

            if (Time.time >= _nextSearchTime)
            {
                _currentTarget = FindClosestEnemy();
                _nextSearchTime = Time.time + _searchInterval;
            }

            if (_currentTarget == null || !_currentTarget.isActiveAndEnabled)
            {
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation, DefaultRotation, _rotationSpeed * Time.fixedDeltaTime);
                return;
            }

            Vector3 direction = _currentTarget.transform.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;

            Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, targetRotation, _rotationSpeed * Time.fixedDeltaTime);
        }

        private Enemy FindClosestEnemy()
        {
            int count = Physics.OverlapSphereNonAlloc(
                transform.position, _config.FindEnemyRadius, _overlapResults, _enemyLayer);

            Enemy closest = null;
            float closestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (!_overlapResults[i].TryGetComponent<Enemy>(out Enemy enemy)) continue;
                if (!enemy.isActiveAndEnabled) continue;

                float distance = (enemy.transform.position - transform.position).sqrMagnitude;
                if (distance >= closestDistance) continue;

                closestDistance = distance;
                closest = enemy;
            }

            Array.Clear(_overlapResults, 0, count);
            return closest;
        }
    }
}
