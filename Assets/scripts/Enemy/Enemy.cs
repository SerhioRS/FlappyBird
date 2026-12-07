using System;
using Game.Configs;
using Game.Core;
using Game.UI.HealthBar;
using Game.Units;
using UnityEngine;

namespace Game.Enemy
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Enemy : MonoBehaviour, IDamageable
    {
        [SerializeField] private EnemyConfig _config;
        [SerializeField] private GameObject _healthBarPrefab;

        private GameObject _enemyHealthBar;

        private Rigidbody _rb;
        private Transform _target;
        private float _hitPoints;
        private float _targetOffsetX;
        private float _detectRadius;
        private Unit _chasedUnit;

        public event Action<Enemy> Died;

        private void Awake() { 
            _rb = GetComponent<Rigidbody>();
            _detectRadius = _config.PlayerFindRadius * _config.PlayerFindRadius; 
        }



        public void Init(Transform target)
        {
            _target = target;
            _hitPoints = _config.HitPoints;
            _targetOffsetX = _config.TargetOffsetX;

            if(_healthBarPrefab != null)
            {
                 _enemyHealthBar = Instantiate(_healthBarPrefab);
            }

            var tracker = _enemyHealthBar.GetComponent<HealthBarPositioner>();
            if(tracker != null)
            {
                tracker.SetTarget(this.transform, _hitPoints);
            }
        }

        public void TakeDamage(float amount)
        {
            _hitPoints -= amount;
            _enemyHealthBar.GetComponent<HealthBarPositioner>().Decrement(amount);
            if (_hitPoints <= 0f) {
                Died?.Invoke(this);
                _chasedUnit = null;
            }
        }

        private Unit FindUnitInRadius()
        {
            if (_target == null) return null;

            Unit unitFinded = null;

            float unitSqr = _detectRadius;
            
            foreach (Transform childUnit in _target)
            {
                if (!childUnit.TryGetComponent<Unit>(out Unit unit)) continue;
                if (!unit.isActiveAndEnabled) continue;

                float sqr = (childUnit.position - transform.position).sqrMagnitude;

                if(sqr <= unitSqr)
                {
                    unitSqr = sqr;
                    unitFinded = unit;
                }
            }
            return unitFinded;
        }

        private void RotateTowardsTarget()
        {
            if (_chasedUnit == null || !_chasedUnit.isActiveAndEnabled)
            {
                transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                return;
            }
             

            Vector3 direction = (_chasedUnit.transform.position - transform.position).normalized;

            direction.y = 0f;

            if (direction.sqrMagnitude < 0.0001f) return;

            Quaternion targetRotation = Quaternion.LookRotation(direction);

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                600f * Time.deltaTime
            );
        }


        private void FixedUpdate()
        {
            _chasedUnit = FindUnitInRadius();

            RotateTowardsTarget();

            _rb.linearVelocity = transform.forward * _config.MoveSpeed;
        }

        private void OnCollisionEnter(Collision other)
        {
            if(other.gameObject.TryGetComponent<Unit>(out Unit unit))
            {
                unit.TakeDamage(_config.ContactDamage);
            }            
        }
          private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.magenta; 
            Gizmos.DrawWireSphere(transform.position, _detectRadius);
        }
    }
}