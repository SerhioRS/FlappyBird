using System;
using Game.Configs;
using Game.Core;
using Game.Enemy;
using UnityEngine;

namespace Game.Units
{
    [RequireComponent(typeof(Collider))]
    public sealed class Unit : MonoBehaviour, IDamageable
    {
        [SerializeField] private UnitConfig _config;
        [SerializeField] private LayerMask _enemyLayer;
        [SerializeField] private float _modelYOffset;
        private float _hitPoints;
        public event Action<Unit> Died;
        private void OnEnable() => _hitPoints = _config.HitPoints;
        private float _detectRadius;
        private Enemy.Enemy _currentTarget;
        private Quaternion _defaultRotate;


        public void Awake()
        {
            _detectRadius = _config.FindEnemyRadius * _config.FindEnemyRadius;
            _defaultRotate = transform.rotation;
        }

        private void UpdateTarget ()
        {
            if(_currentTarget != null)
            {
                float sqrDist = (_currentTarget.transform.position - transform.position).sqrMagnitude;
                
                if(sqrDist <= _detectRadius && _currentTarget.isActiveAndEnabled)
                {
                    return;
                }

                _currentTarget = null;
            }

            Collider[] hits = Physics.OverlapSphere(transform.position, _detectRadius, _enemyLayer);
             

            float closestSqrtDist = float.MaxValue;
            Enemy.Enemy closestEnemy = null;

            foreach (Collider hit in hits)
            {
                Debug.Log($"enemy hit {hit.name}");
                if (hit.TryGetComponent<Enemy.Enemy>(out Enemy.Enemy enemy))
                {
                    float sqrDist = (enemy.transform.position - transform.position).sqrMagnitude;
                    if(sqrDist < closestSqrtDist)
                    {
                        closestSqrtDist = sqrDist;
                        closestEnemy = enemy;
                    }
                }
            }
            _currentTarget = closestEnemy;
        }

        private void RotateTowardsTarget()
        {
            if (_currentTarget == null) transform.rotation = _defaultRotate;
            
            Vector3 direction = (_currentTarget.transform.position - transform.position).normalized;

            if (direction.sqrMagnitude < 0.0001f) return;

            Quaternion targetRotation = Quaternion.LookRotation(direction);

             if (Mathf.Abs(_modelYOffset) > 0.01f)
                {
                    targetRotation *= Quaternion.Euler(0, _modelYOffset, 0);
                }
            
            targetRotation.z = 0f;
            targetRotation.x = 0f;

            Quaternion newRotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                600 * Time.deltaTime
            );

            transform.rotation = newRotation;
        }


        public void TakeDamage(float amount)
        {
            _hitPoints -= amount;
            if(_hitPoints <= 0) Died?.Invoke(this);
        }

        private void Update()
        {
            UpdateTarget();
           
            if(_currentTarget != null)
            {
                RotateTowardsTarget();
            }
        }

        private void OnDrawGizmos()
{
    if (Application.isPlaying && _currentTarget != null)
    {
        // Синяя линия — куда сейчас смотрит юнит (ось Z)
        Gizmos.color = Color.blue;
        Gizmos.DrawRay(transform.position, transform.forward * 3f);

        // Зеленая линия — куда он должен смотреть (на врага)
        Vector3 dir = (_currentTarget.transform.position - transform.position).normalized;
        dir.y = 0; 
        Gizmos.color = Color.green;
        Gizmos.DrawRay(transform.position, dir * 3f);
    }
}
    }
}