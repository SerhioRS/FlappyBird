using Game.Buffs;
using Game.Core.Entities;
using Game.Core.Events;
using Game.Enemies;
using Game.Events;
using Game.Units;
using Game.Upgrades;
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
        // Максимальная длина луча для поиска точной точки попадания (для эффектов крови)
        private const float ImpactRayLength = 2f;

        // Ссылки на реестры сущностей (чтобы быстро понимать, во что мы попали)
        private readonly EntityRegistry<Unit> _ownUnits;
        private readonly EntityRegistry<Enemy> _enemies;
        private readonly EntityRegistry<BuffPickup> _buffs;

        // Шина событий (для отправки сигналов UI, например, для спавна чисел урона)
        private readonly IEventBus _events;
        
        // Ссылка на прокачку игрока (чтобы учитывать множитель урона)
        private readonly PlayerUpgrades _upgrades;

        public UnitWeaponHitHandler(EntityIndex index, IEventBus events, PlayerUpgrades upgrades)
        {
            // Кэшируем реестры из общего индекса
            _ownUnits = index.Units;
            _enemies = index.Enemies;
            _buffs = index.Buffs;
            
            _events = events;
            _upgrades = upgrades;
        }

        /// <summary>
        /// Вызывается из класса Bullet, когда пуля сталкивается с коллайдером.
        /// Возвращает true, если пуля попала в цель и должна быть уничтожена/возвращена в пул.
        /// </summary>
        public bool TryConsume(Bullet bullet, Collider other, out Vector3 point, out Vector3 normal)
        {
            // Базовые значения для точки и нормали (если рейкаст не удастся)
            point = bullet.transform.position;
            normal = bullet.transform.forward;

            // Если пуля столкнулась с пустотой или триггером без коллайдера — игнорируем
            if (other == null) return false;

            // 1. ПРОВЕРКА НА СВОИХ: 
            // Если мы попали в юнита из своего реестра — пуля пролетает мимо (или уничтожается без урона).
            // В нашем случае возвращаем false, чтобы пуля продолжила полет.
            if (_ownUnits.TryGetOwner(other.gameObject, out _)) return false;

            // 2. ПРОВЕРКА НА БОНУСЫ:
            // Если попали в бонус (например, монетку или апгрейд), вызываем его логику и уничтожаем пулю.
            if (_buffs.TryGetOwner(other.gameObject, out BuffPickup pickup))
            {
                pickup.OnShot();
                return true;
            }

            // 3. ПРОВЕРКА НА ВРАГА:
            // Если мы попали не во врага или враг уже мертв — игнорируем.
            if (!_enemies.TryGetOwner(other.gameObject, out Enemy enemy) || !enemy.IsAlive) return false;

            // 4. УСПЕШНОЕ ПОПАДАНИЕ ВО ВРАГА:
            
            // Отправляем событие для визуальных эффектов (кровь на полу)
            _events.Publish(new EntityHitEvent(point, normal));

            // Вычисляем точную точку касания луча (чтобы кровь вылетала из правильного места)
            ResolveImpact(bullet, out point, out normal);
            
            // Считаем итоговый урон с учетом всех прокачек
            float actualDamage = bullet.Damage * _upgrades.DamageMultiplier;
            
            // Наносим урон врагу (внутри Health сам опубликует событие для чисел урона)
            enemy.Health.TakeDamage(actualDamage);
            
            // 5. ФИЗИЧЕСКИЙ ЭФФЕКТ:
            // Откидываем врага назад и вводим в состояние "стаггера" (пошатывания).
            // Сила передается в Enemy, где применяется импульс по локальной оси -Z.
            enemy.ApplyStagger(force: 0.3f); 
            
            return true; // Пуля выполнила свою задачу и должна вернуться в пул
        }

        /// <summary>
        /// Вспомогательный метод для определения точной точки попадания и нормали поверхности.
        /// Нужен для красивого спавна партиклов и декалей крови.
        /// </summary>
        private static void ResolveImpact(Bullet bullet, out Vector3 point, out Vector3 normal)
        {
            // Направление полета пули
            Vector3 direction = bullet.transform.forward;

            // Пускаем луч из позиции пули (чуть отступив назад) вперед, чтобы найти поверхность
            if (Physics.Raycast(bullet.transform.position - direction, direction, out RaycastHit hit, ImpactRayLength))
            {
                point = hit.point;
                normal = hit.normal;
                return;
            }

            // Если луч не нашел поверхность (например, пуля пролетела сквозь триггер),
            // используем позицию самой пули
            point = bullet.transform.position;
            normal = direction;
        }
    }
}