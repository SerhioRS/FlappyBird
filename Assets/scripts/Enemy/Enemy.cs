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

        public event Action<Enemy> Died;

        private void Awake() => _rb = GetComponent<Rigidbody>();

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

        private void FixedUpdate()
        {
            if (_target == null) return;
            
            Vector3 targetPos = _target.position;
            targetPos.x -= _targetOffsetX;

            Vector3 direction = (targetPos - transform.position).normalized;
            _rb.MovePosition(transform.position + direction * _config.MoveSpeed * Time.deltaTime);
        }

        private void OnCollisionEnter(Collision other)
        {
            if(other.gameObject.TryGetComponent<Unit>(out Unit unit))
            {
                unit.TakeDamage(_config.ContactDamage);
            }            
        }
    }
}