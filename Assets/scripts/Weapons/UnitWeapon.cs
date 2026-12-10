using Game.Configs;
using Game.Core.Pooling;
using Game.Upgrades;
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

        private PlayerUpgrades _upgrades;

        public void Compose(IWeaponHitHandler hitHandler, PlayerUpgrades upgrades)
        {
            _upgrades = upgrades;
            _hitHandler = hitHandler;
            _pool ??= new PrefabPool<Bullet>(_bulletPrefab, transform);
        }

      private void Update()
        {
            // 1. Проверяем, не отвалился ли хендлер (очень частая причина)
            if (_hitHandler == null) 
            {
                Debug.LogWarning($"[{name}] Не стреляет: _hitHandler == null");
                return;
            }

            _timer += Time.deltaTime;

            // 2. Смотрим, какие значения получаются в формуле
            float multiplier = Mathf.Max(_upgrades.FireRateMultiplier, 0.01f);
            float actualDelay = Mathf.Max(_config.Interval - multiplier, 0.01f);

            if (_timer < actualDelay) 
            {
                return;
            }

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
