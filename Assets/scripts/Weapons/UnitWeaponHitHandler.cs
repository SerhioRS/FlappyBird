using Game.Buffs;
using Game.Core.Entities;
using Game.Core.Events;
using Game.Enemies;
using Game.Events;
using Game.Units;
using Game.World;
using UnityEngine;

namespace Game.Weapons
{
    /// <summary>
    /// Единственная ответственность: правила попадания снаряда юнита —
    /// не бить своих, заряжать бонусы, наносить урон врагу.
    /// Все цели находятся по реестрам, без рантайм-поиска компонентов.
    /// </summary>
    public sealed class UnitWeaponHitHandler : IWeaponHitHandler
    {
        private const float ImpactRayLength = 2f;

        private readonly EntityRegistry<Unit> _ownUnits;
        private readonly EntityRegistry<Enemy> _enemies;
        private readonly EntityRegistry<BuffPickup> _buffs;

        private readonly IEventBus _events;

        public UnitWeaponHitHandler(EntityIndex index, IEventBus events)
        {
            _ownUnits = index.Units;
            _enemies = index.Enemies;
            _buffs = index.Buffs;
            _events = events;
        }

        public bool TryConsume(Bullet bullet, Collider other, out Vector3 point, out Vector3 normal)
        {
            point = bullet.transform.position;
            normal = bullet.transform.forward;

            if (other == null) return false;

            // По своим не стреляем.
            if (_ownUnits.TryGetOwner(other.gameObject, out _)) return false;

            // Попадание в бонус заряжает его и гасит снаряд.
            if (_buffs.TryGetOwner(other.gameObject, out BuffPickup pickup))
            {
                pickup.OnShot();
                return true;
            }

            // Урон получает только враг.
            if (!_enemies.TryGetOwner(other.gameObject, out Enemy enemy) || !enemy.IsAlive) return false;

            _events.Publish(new EntityHitEvent(point, normal));

            ResolveImpact(bullet, out point, out normal);
            enemy.Health.TakeDamage(bullet.Damage);
            return true;
        }

        private static void ResolveImpact(Bullet bullet, out Vector3 point, out Vector3 normal)
        {
            Vector3 direction = bullet.transform.forward;

            if (Physics.Raycast(bullet.transform.position - direction, direction, out RaycastHit hit, ImpactRayLength))
            {
                point = hit.point;
                normal = hit.normal;
                return;
            }

            point = bullet.transform.position;
            normal = direction;
        }
    }
}
