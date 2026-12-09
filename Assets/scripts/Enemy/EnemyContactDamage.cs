using Game.Configs;
using Game.Core;
using Game.Units;
using UnityEngine;

namespace Game.Enemy
{
    public sealed class EnemyContactDamage : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float _damageInterval = 0.75f;

        private GameEvents _events;
        private EnemyConfig _config;
        private float _nextDamageTime;

        public void Initialize(GameEvents events, EnemyConfig config)
        {
            _events = events;
            _config = config;
            _nextDamageTime = 0f;
        }

        private void OnCollisionEnter(Collision other) => TryApplyDamage(other);

        private void OnCollisionStay(Collision other) => TryApplyDamage(other);

        private void TryApplyDamage(Collision other)
        {
            if (_events == null || !_events.IsRunning || Time.time < _nextDamageTime) return;
            if (!other.gameObject.TryGetComponentInParent<Unit>(out Unit unit)) return;
            if (!unit.IsAlive) return;

            Vector3 point = other.contactCount > 0 ? other.GetContact(0).point : transform.position;
            _events.RequestDamage(unit.GetComponent<IDamageable>(), _config.ContactDamage, point);
            _nextDamageTime = Time.time + _damageInterval;
        }
    }
}
