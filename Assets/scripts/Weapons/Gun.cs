using Game.Configs;
using Game.Core;
using UnityEngine;

namespace Game.Weapons
{
    public sealed class Gun : MonoBehaviour
    {
        [SerializeField] private WeaponConfig _config;
        [SerializeField] private Vector3 _muzzleOffset = new(0f, 0.15f, 0.55f);

        private GameEvents _events;
        private Transform _owner;
        private float _timer;

        public void Initialize(GameEvents events, Transform owner)
        {
            _events = events;
            _owner = owner;
            _timer = 0f;
        }

        private void Update()
        {
            if (_events == null || !_events.IsRunning || _owner == null) return;

            _timer += Time.deltaTime;
            if (_timer < _config.Interval) return;

            _timer %= _config.Interval;
            Fire();
        }

        private void Fire()
        {
            Vector3 position = _owner.position
                + (_owner.rotation * _muzzleOffset);
            Vector3 direction = _owner.forward;

            _events.PublishWeaponFire(
                position,
                _owner.rotation,
                direction,
                _config.Damage,
                _config.ShootForce,
                _config.BulletLifetime);
        }
    }
}
