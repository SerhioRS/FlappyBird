using System;
using Game.Configs;
using Game.Core;
using UnityEngine;

namespace Game.Units
{
    [RequireComponent(typeof(Collider))]
    public sealed class Unit : MonoBehaviour, IDamageable
    {
        [SerializeField] private UnitConfig _config;
        private float _hitPoints;
        public event Action<Unit> Died;
        private void OnEnable() => _hitPoints = _config.HitPoints;
        public void TakeDamage(float amount)
        {
            _hitPoints -= amount;
            if(_hitPoints <= 0) Died?.Invoke(this);
        }
    }
}