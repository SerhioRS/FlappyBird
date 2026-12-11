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
    /// Единственная ответственность: правила попадания луча юнита —
    /// не бить своих, заряжать бонусы, наносить урон и импакт только живым врагам.
    /// Все цели находятся по реестрам, без рантайм-поиска компонентов.
    /// </summary>
    public sealed class UnitWeaponHitHandler : IWeaponHitHandler
    {
        // Длина уточняющего луча, если RaycastHit не дал нормаль поверхности
        // (например, выстрел начался внутри коллайдера).
        private const float ImpactRayLength = 2f;

        // Ссылки на реестры сущностей (чтобы быстро понимать, во что мы попали)
        private readonly EntityRegistry<Unit> _ownUnits;
        private readonly EntityRegistry<Enemy> _enemies;
        private readonly EntityRegistry<BuffPickup> _buffs;

        // Шина событий (для отправки сигналов UI и эффектов)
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
        /// Вызывается из <see cref="UnitWeapon"/> для каждого коллайдера на луче,
        /// от ближнего к дальнему. Возвращает true, если выстрел принят и должен
        /// остановиться (раньше пуля в этом случае возвращалась в пул).
        /// </summary>
        public bool TryConsume(in WeaponHit hit)
        {
            // Пустой коллайдер — луч просто идёт дальше.
            if (hit.Collider == null) return false;

            GameObject target = hit.Collider.gameObject;

            // 1. ПРОВЕРКА НА СВОИХ:
            // В своего юнита не стреляем — луч проходит насквозь, как пуля раньше.
            if (_ownUnits.TryGetOwner(target, out _)) return false;

            // 2. ПРОВЕРКА НА БОНУСЫ:
            // Попадание в бонус увеличивает его «заряд» и расходует выстрел.
            if (_buffs.TryGetOwner(target, out BuffPickup pickup))
            {
                pickup.OnShot();
                return true;
            }

            // 3. ПРОВЕРКА НА ВРАГА:
            // Урон, кровь и стаггер считаются только по живым врагам из реестра.
            if (_enemies.TryGetOwner(target, out Enemy enemy) && enemy.IsAlive)
            {
                // 4. УСПЕШНОЕ ПОПАДАНИЕ ВО ВРАГА:
                ResolveImpact(in hit, out Vector3 point, out Vector3 normal);

                // Событие для визуальных эффектов (брызги крови). IsEnemy: true
                _events.Publish(new EntityHitEvent(point, normal, true));

                // Итоговый урон с учетом всех прокачек
                float actualDamage = hit.Damage * _upgrades.DamageMultiplier;

                // Наносим урон врагу (Health сам опубликует событие для чисел урона)
                enemy.Health.TakeDamage(actualDamage);

                // ФИЗИЧЕСКИЙ ЭФФЕКТ: откидываем врага в сторону выстрела и вводим в стан.
                enemy.ApplyStagger(hit.Direction, 12f);

                return true; // Выстрел остановлен
            }

            // 5. ПОПАДАНИЕ В ОКРУЖЕНИЕ (Стены, пол, декорации):
            // Если это не свой, не бонус и не враг — значит это препятствие.
            ResolveImpact(in hit, out Vector3 impactPoint, out Vector3 impactNormal);
            
            // Публикуем событие с IsEnemy: false, чтобы сервис фидбека создал искры
            _events.Publish(new EntityHitEvent(impactPoint, impactNormal, false));
            
            return true; // Останавливаем луч на стене
        }

        /// <summary>
        /// Определяет точку и нормаль импакта для спавна партиклов и декалей.
        /// </summary>
        private static void ResolveImpact(in WeaponHit hit, out Vector3 point, out Vector3 normal)
        {
            point = hit.Point;

            // Обычный путь: RaycastHit уже содержит поверхность.
            if (hit.Normal.sqrMagnitude > 0.0001f)
            {
                normal = hit.Normal;
                return;
            }

            // Фолбэк: луч стартовал внутри коллайдера — уточняем поверхность
            // коротким лучом, как это делала пуля.
            if (Physics.Raycast(
                    point - hit.Direction,
                    hit.Direction,
                    out RaycastHit surface,
                    ImpactRayLength,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Collide))
            {
                point = surface.point;
                normal = surface.normal;
                return;
            }

            normal = hit.Direction;
        }
    }
}