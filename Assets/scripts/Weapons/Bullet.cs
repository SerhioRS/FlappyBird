using Game.Buffs;
using Game.Core;
using Game.Units;
using UnityEngine;

namespace Game.Weapons
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public sealed class Bullet : MonoBehaviour
    {
        private GameEvents _events;
        private Rigidbody _rb;
        private float _damage;
        private float _lifetime;
        private float _timer;
        private bool _active;

        private void Awake() => _rb = GetComponent<Rigidbody>();

        public void Initialize(GameEvents events, float damage, float lifetime)
        {
            _events = events;
            _damage = damage;
            _lifetime = lifetime;
            _timer = 0f;
            _active = true;
        }

        public void Launch(Vector3 direction, float speed)
        {
            if (_rb == null) _rb = GetComponent<Rigidbody>();
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            _rb.linearVelocity = direction.normalized * speed;
        }

        public void Return()
        {
            if (!_active) return;

            _active = false;
            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
            _events?.PublishProjectileReleased(this);
        }

        private void Update()
        {
            if (!_active || _events == null || !_events.IsRunning) return;

            _timer += Time.deltaTime;
            if (_timer >= _lifetime) Return();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_active || _events == null || !_events.IsRunning) return;
            if (other.TryGetComponentInParent<Unit>(out _)) return;

            if (other.TryGetComponent<BuffPickup>(out BuffPickup buff))
            {
                _events.RequestBuffHit(buff, this);
                Return();
                return;
            }

            if (!other.TryGetComponent<IDamageable>(out IDamageable target)) return;

            Vector3 normal = other.contacts.Length > 0
                ? other.contacts[0].normal
                : transform.forward;
            _events.PublishImpact(transform.position, normal);
            _events.RequestDamage(target, _damage, transform.position);
            Return();
        }
    }
}
