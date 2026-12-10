using Game.Configs;
using Game.Core.Pooling;
using UnityEngine;

namespace Game.Weapons
{
    /// <summary>
    /// Оружие юнита: единственная ответственность — стрелять по расписанию
    /// и управлять пулом снарядов. Правила попадания — в <see cref="IWeaponHitHandler"/>.
    /// </summary>
    public sealed class UnitWeapon : MonoBehaviour
    {
        [SerializeField] private Bullet _bulletPrefab;
        [SerializeField] private Transform _muzzle;
        [SerializeField] private WeaponConfig _config;

        private PrefabPool<Bullet> _pool;
        private IWeaponHitHandler _hitHandler;
        private float _timer;

        public void Compose(IWeaponHitHandler hitHandler)
        {
            _hitHandler = hitHandler;
            _pool ??= new PrefabPool<Bullet>(_bulletPrefab, transform);
        }

        private void Update()
        {
            if (_hitHandler == null) return;

            _timer += Time.deltaTime;
            if (_timer < _config.Interval) return;

            _timer = 0f;
            Fire();
        }

        private void Fire()
        {
            Bullet bullet = _pool.Get();
            bullet.transform.SetParent(null, worldPositionStays: false);

            Vector3 direction = _muzzle.forward;

            bullet.Launch(
                position: _muzzle.position,
                rotation: _muzzle.rotation,
                direction: direction,
                force: _config.ShootForce,
                damage: _config.Damage,
                lifetime: _config.BulletLifetime,
                release: OnBulletReleased,
                hitHandler: _hitHandler);
        }

        private void OnBulletReleased(Bullet bullet) => _pool.Release(bullet);
    }
}
