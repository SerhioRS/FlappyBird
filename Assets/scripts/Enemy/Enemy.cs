using Game.Configs;
using Game.Core;
using UnityEngine;

namespace Game.Enemy
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(EnemyHealth))]
    [RequireComponent(typeof(EnemyMotor))]
    [RequireComponent(typeof(EnemyContactDamage))]
    public sealed class Enemy : MonoBehaviour
    {
        [SerializeField] private EnemyConfig _config;

        private EnemyHealth _health;
        private EnemyMotor _motor;
        private EnemyContactDamage _contactDamage;

        public bool IsAlive => _health != null && _health.IsAlive;

        private void Awake()
        {
            _health = GetComponent<EnemyHealth>();
            _motor = GetComponent<EnemyMotor>();
            _contactDamage = GetComponent<EnemyContactDamage>();
        }

        public void Initialize(GameEvents events, Transform anchor)
        {
            _health.Initialize(events, _config);
            _motor.Initialize(events, anchor, _config);
            _contactDamage.Initialize(events, _config);
        }
    }
}
