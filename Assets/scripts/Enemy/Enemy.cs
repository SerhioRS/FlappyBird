using System;
using Game.Configs;
using Game.Core;
using Game.Units;
using UnityEngine;

namespace Game.Enemy
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Enemy : MonoBehaviour, IDamageable
    {
        [SerializeField] private EnemyConfig _config;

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
        }

        public void TakeDamage(float amount)
        {
            _hitPoints -= amount;

            if (_hitPoints <= 0f) Died?.Invoke(this);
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


        private void FixedUpdate()
        {
            _chasedUnit = FindUnitInRadius();
            
            if(_chasedUnit != null)
            {
                Debug.Log($"finded {_chasedUnit.name}");
                Vector3 toUnit = _chasedUnit.transform.position - transform.position;
                if(toUnit.sqrMagnitude > 0.0001f)
                {
                    _rb.linearVelocity = toUnit.normalized * _config.MoveSpeed;
                }
                else
                {
                    _rb.linearVelocity = Vector3.zero;
                }
                return;
            }


            _rb.linearVelocity = transform.right * _config.MoveSpeed;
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