using Game.Configs;
using Game.Core;
using UnityEngine;

namespace Game.Weapons
{
    public sealed class Gun : MonoBehaviour
    {
        [SerializeField] private Bullet _bulletPrefab;
        [SerializeField] private Transform _muzzle;
        [SerializeField] private WeaponConfig _config;
        [SerializeField] private Vector3 _shootDirection = Vector3.left;

        private PrefabPool<Bullet> _pool;
        private float _timer;

        private void Awake() => _pool = new PrefabPool<Bullet>(_bulletPrefab, transform);

        private void Update()
        {
            _timer += Time.deltaTime;
            if (_timer < _config.Interval) return;

            _timer = 0f;
            Fire();
        }

        private void Fire()
        {
            Bullet bullet = _pool.Get();
            bullet.transform.SetParent(null);
            bullet.transform.SetPositionAndRotation(_muzzle.position, _muzzle.rotation);
            bullet.Init(_config.Damage, _config.BulletLifetime, OnBulletReleased);

            Vector3 shootDirection = _muzzle.forward;

            bullet.Launch(shootDirection, _config.ShootForce);
        }

        private void OnBulletReleased(Bullet bullet) => _pool.Release(bullet);
    }
}