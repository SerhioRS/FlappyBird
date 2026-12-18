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
    /// Применяет правила к очередному пересечению игрового луча. Принадлежность объекта определяет по
    /// реестрам, а не по тегу или наличию компонента на самом коллайдере.
    /// </summary>
    /// <remarks>
    /// Порядок проверок задаёт приоритет: свои не преграждают луч, предмет получает заряд, живой враг
    /// получает урон, всё остальное считается препятствием.
    /// </remarks>
    public sealed class UnitWeaponHitHandler : IWeaponHitHandler
    {
        /// <summary>Длина дополнительного запроса к физике, если исходная нормаль оказалась вырожденной.</summary>
        private const float ImpactRayLength = 2f;

        /// <summary>Реестр бойцов для пропуска собственных и союзных коллайдеров.</summary>
        private readonly EntityRegistry<Unit> _ownUnits;
        /// <summary>Реестр, подтверждающий принадлежность коллайдера выданному противнику.</summary>
        private readonly EntityRegistry<Enemy> _enemies;
        /// <summary>Реестр предметов, у которых попадание меняет заряд вместо списания HP.</summary>
        private readonly EntityRegistry<BuffPickup> _buffs;

        /// <summary>Передаёт геометрию для эффектов и отдельные данные для числа урона.</summary>
        private readonly IEventBus _events;

        /// <summary>Общие коэффициенты урона и критов, читаемые в момент каждого принятого попадания.</summary>
        private readonly PlayerUpgrades _upgrades;

        /// <summary>
        /// Получает ссылки на три реестра одного мира и общую модель прогресса, не копируя их состояние.
        /// </summary>
        /// <param name="index">Индекс с актуальными бойцами, противниками и бонусами.</param>
        /// <param name="events">Шина визуальных реакций и чисел урона.</param>
        /// <param name="upgrades">Коэффициенты, изменяемые покупками и повышением уровня.</param>
        public UnitWeaponHitHandler(EntityIndex index, IEventBus events, PlayerUpgrades upgrades)
        {
            // В полях остаются сами реестры, не снимки списков. При добавлении нового врага обработчик
            // увидит его без повторного создания.
            _ownUnits = index.Units;
            _enemies = index.Enemies;
            _buffs = index.Buffs;

            _events = events;
            _upgrades = upgrades;
        }

        /// <summary>
        /// Обрабатывает одно пересечение и сообщает <see cref="UnitWeapon"/>, нужно ли проверять следующее.
        /// </summary>
        /// <param name="hit">
        /// Базовый урон, направление и геометрия пересечения из текущего физического запроса.
        /// </param>
        /// <returns>
        /// <c>false</c> только для отсутствующего коллайдера или своего бойца. Предмет, противник и окружение
        /// останавливают дальнейший обход.
        /// </returns>
        public bool TryConsume(in WeaponHit hit)
        {
            if (hit.Collider == null) return false;

            GameObject target = hit.Collider.gameObject;

            // Проверка идёт от коллайдера по цепочке родителей: свой боец может иметь несколько дочерних
            // коллайдеров. Ни один из них не должен закрыть следующую цель.
            if (_ownUnits.TryGetOwner(target, out _)) return false;

            // Бонус расходует пересечение, но не подбирается от выстрела. Здесь меняется только заряд, а
            // эффект применится при входе бойца в триггер.
            if (_buffs.TryGetOwner(target, out BuffPickup pickup))
            {
                pickup.OnShot();
                return true;
            }

            // Одной ссылки на компонент недостаточно: враг должен быть зарегистрирован в этом мире и иметь
            // положительный остаток HP.
            if (_enemies.TryGetOwner(target, out Enemy enemy) && enemy.IsAlive)
            {
                // Сначала уточняем геометрию, затем считаем урон. Событие получает уже готовую силу и признак
                // крита, поэтому кровь, искры и вспышка масштабируются без повторного броска.
                ResolveImpact(in hit, out Vector3 point, out Vector3 normal);

                // Бонусы считаются по личному уровню стрелявшего, если он известен; иначе используются
                // общие коэффициенты игрока.
                Unit attacker = hit.Attacker;
                float damageMultiplier = attacker != null ? attacker.DamageMultiplier : _upgrades.DamageMultiplier;
                float critChance = attacker != null ? attacker.CritChance : _upgrades.CritChance;
                float critMultiplier = attacker != null ? attacker.CritMultiplier : _upgrades.CritMultiplier;

                float baseDamage = hit.Damage * damageMultiplier;

                // Одна выборка определяет и величину урона, и стиль числа. Второй независимой проверки для
                // интерфейса нет.
                bool isCritical = UnityEngine.Random.value <= critChance;

                float finalDamage = isCritical ? baseDamage * critMultiplier : baseDamage;

                _events.Publish(new EntityHitEvent(
                    point, normal, hit.Direction, finalDamage, isCritical, true));

                // Число публикуется до ограничения урона текущим HP. Например, если у противника осталось 2
                // HP, попадание на 12 покажет 12, хотя Health спишет только 2.
                _events.Publish(new DamageNumberEvent(
                    point + Vector3.up * 1.2f,
                    finalDamage,
                    isCritical
                ));

                // Вспышка ставится до списания HP: при смертельном уроне враг сразу вернётся в пул, и
                // подсвечивать уже нечего.
                enemy.FlashHit(isCritical);

                // Запоминаем стрелявшего до списания HP: при смертельном уроне внутри TakeDamage
                // публикуется событие гибели, по которому опыт получит именно этот боец.
                enemy.SetLastAttacker(attacker);

                // При смертельном уроне внутри TakeDamage успеют выполниться обработчики гибели, включая
                // начисление наград и возврат врага в пул.
                enemy.Health.TakeDamage(finalDamage);

                // Отбрасывание запрашивается после обработки HP без повторной проверки IsAlive. Нельзя
                // предполагать, что объект на этом шаге всё ещё активен.
                enemy.ApplyStagger(hit.Direction, 12f);

                return true;
            }

            // Оставшиеся коллайдеры, включая незарегистрированную или уже неживую цель, блокируют луч.
            // Событие для поверхности создаётся без изменения здоровья.
            ResolveImpact(in hit, out Vector3 impactPoint, out Vector3 impactNormal);

            _events.Publish(new EntityHitEvent(impactPoint, impactNormal, hit.Direction, 0f, false, false));
            
            return true;
        }

        /// <summary>
        /// Находит точку и ориентацию для эффектов. Сохраняет исходную геометрию, если нормаль пригодна,
        /// иначе уточняет её коротким запросом.
        /// </summary>
        /// <param name="hit">Данные пересечения, которые нельзя менять.</param>
        /// <param name="point">Точка исходного или уточнённого пересечения в мировых координатах.</param>
        /// <param name="normal">
        /// Нормаль поверхности; если уточнение не удалось, используется направление луча.
        /// </param>
        private static void ResolveImpact(in WeaponHit hit, out Vector3 point, out Vector3 normal)
        {
            point = hit.Point;

            // Обычный путь не делает второго запроса к физике. Сравнение квадрата длины с порогом отсекает
            // почти нулевую нормаль.
            if (hit.Normal.sqrMagnitude > 0.0001f)
            {
                normal = hit.Normal;
                return;
            }

            // Начинаем за одну единицу до точки и ищем поверхность по исходному направлению. Дополнительный
            // запрос влияет только на геометрию эффекта, не на выбор получателя урона.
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

            // Если поверхность не найдена, точка остаётся исходной. Направление запроса даёт визуалу
            // запасную ось вместо вырожденной нормали.
            normal = hit.Direction;
        }
    }
}