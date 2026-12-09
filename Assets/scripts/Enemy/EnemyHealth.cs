using Game.Configs;
using Game.Core;
using UnityEngine;

namespace Game.Enemy
{
    public sealed class EnemyHealth : MonoBehaviour, IDamageable
    {
        private GameEvents _events;
        private float _hitPoints;

        public bool IsAlive { get; private set; }

        public void Initialize(GameEvents events, EnemyConfig config)
        {
            _events = events;
            _hitPoints = config.HitPoints;
            IsAlive = true;
        }

        public void TakeDamage(float amount)
        {
            if (!IsAlive || amount <= 0f) return;

            _hitPoints -= amount;
            if (_hitPoints > 0f) return;

            IsAlive = false;
            _events?.PublishEnemyDied(GetComponent<Enemy>());
        }
    }
}
