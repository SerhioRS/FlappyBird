using System;
using Game.Core.Combat;
using UnityEngine;

namespace Game.Weapons
{
    /// <summary>
    /// Снаряд. Единственная ответственность: лететь, попадать и сообщать о попадании.
    /// Кому и сколько урона нанести — решает <see cref="IWeaponHitHandler"/>, а не снаряд.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public sealed class Bullet : MonoBehaviour
    {
        [SerializeField] private Rigidbody _body;
        [SerializeField] private GameObject _bloodBurstPrefab;
        [SerializeField, Min(0f)] private float _bloodLifeTime = 2f;

        private float _damage;
        private float _lifetime;
        private float _timer;
        private bool _active;
        private Action<Bullet> _release;
        private IWeaponHitHandler _hitHandler;

        public float Damage => _damage;

        public void Launch(Vector3 position, Quaternion rotation, Vector3 direction, float force, float damage, float lifetime, Action<Bullet> release, IWeaponHitHandler hitHandler)
        {
            transform.SetPositionAndRotation(position, rotation);

            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.AddForce(direction.normalized * force, ForceMode.Impulse);

            _damage = damage;
            _lifetime = lifetime;
            _hitHandler = hitHandler;
            _release = release;
            _timer = 0f;
            _active = true;
        }

        public void Return()
        {
            if (!_active) return;

            _active = false;
            _hitHandler = null;
            _release?.Invoke(this);
        }

        private void Update()
        {
            if (!_active) return;

            _timer += Time.deltaTime;
            if (_timer >= _lifetime) Return();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_active || _hitHandler == null) return;
            if (!_hitHandler.TryConsume(this, other, out Vector3 point, out Vector3 normal)) return;

            SpawnBlood(point, normal);
            Return();
        }

        private void SpawnBlood(Vector3 point, Vector3 normal)
        {
            if (_bloodBurstPrefab == null) return;

            GameObject blood = Instantiate(_bloodBurstPrefab, point, Quaternion.LookRotation(normal));
            Destroy(blood, _bloodLifeTime);
        }
    }
}
