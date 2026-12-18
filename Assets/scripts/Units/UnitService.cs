using System;
using System.Collections.Generic;
using Game.Configs;
using Game.Core.Entities;
using Game.Core.Events;
using Game.Core.Motion;
using Game.Core.Pooling;
using Game.Events;
using Game.UI.HealthBar;
using Game.Upgrades;
using Game.Weapons;
using UnityEngine;

namespace Game.Units
{
    /// <summary>
    /// Управляет списком отряда, реестром мира и пулом бойцов. Общие настройки и обработчик попаданий
    /// получает извне; место появления выбирает <see cref="UnitPlacement"/>.
    /// </summary>
    /// <remarks>
    /// Порядок списка определяет управление: первый элемент — лидер. После его удаления отдельное событие
    /// назначения не нужно, следующий запрос <see cref="MainUnit"/> вернёт нового лидера.
    /// </remarks>
    public sealed class UnitService : MonoBehaviour, IUnitService
    {
        /// <summary>Префаб бойца с собственным конфигом, физическим телом и компонентом стрельбы.</summary>
        [SerializeField] private Unit _unitPrefab;

        /// <summary>
        /// Геометрия размещения. Для здоровья и движения сам <c>Unit</c> использует конфиг своего префаба.
        /// </summary>
        [SerializeField] private UnitConfig _unitConfig;

        /// <summary>Источник лимита, с которым сравнивается текущая численность.</summary>
        [SerializeField] private PlayerConfig _playerConfig;

        /// <summary>Родитель экземпляров пула; если не задан, используется трансформ сервиса.</summary>
        [SerializeField] private Transform _unitsParent;

        /// <summary>Мировое смещение для первого бойца и запасной точки при неудачном поиске.</summary>
        [SerializeField] private Vector3 _firstSpawnOffset = new(0.3f, 0f, 0.4f);

        /// <summary>Упорядоченный состав. Удаление не переставляет остальных бойцов местами.</summary>
        private readonly List<Unit> _units = new();

        /// <summary>Общий реестр для наведения, преследования, проверки коллайдеров и миникарты.</summary>
        private EntityRegistry<Unit> _registry;
        /// <summary>Выдаёт активные экземпляры и принимает выбывших бойцов на повторное использование.</summary>
        private PrefabPool<Unit> _pool;
        /// <summary>Выбирает позицию независимо от способа получения бойца.</summary>
        private UnitPlacement _placement;
        /// <summary>Канал входящих смертей, изменений уровня и исходящего сигнала конца игры.</summary>
        private IEventBus _events;
        /// <summary>Общие для отряда правила обработки пересечений луча.</summary>
        private IWeaponHitHandler _weaponHitHandler;
        /// <summary>
        /// Сохранённое направление; текущий расчёт строя не поворачивает смещения вслед за лидером.
        /// </summary>
        private Vector3 _lastLeaderDirection = Vector3.right;

        /// <summary>Представление актуального списка без копирования. Состав меняют методы сервиса.</summary>
        public IReadOnlyList<Unit> Units => _units;

        /// <summary>Первый боец, управляющий движением строя, или <c>null</c>, если отряд пуст.</summary>
        public Unit MainUnit => _units.Count > 0 ? _units[0] : null;

        /// <summary>Число бойцов в составе, включая лидера, но без возвращённых в пул.</summary>
        public int Count => _units.Count;

        /// <summary>Максимальная численность, полученная из <see cref="PlayerConfig.MaxUnits"/>.</summary>
        public int Max => _playerConfig.MaxUnits;

        /// <summary>
        /// Истина, пока число участников меньше лимита. Сам <see cref="Spawn"/> эту проверку не выполняет.
        /// </summary>
        public bool HasFreeSlot => Count < Max;

        /// <summary>Вызывается после успешного возврата бойца в пул, до проверки конца игры.</summary>
        public event Action Changed;

        /// <summary>Общий набор бонусов, который читают действующие и вновь выданные бойцы.</summary>
        private PlayerUpgrades _upgrades;

       /// <summary>Ссылка на префаб полоски. Текущий <see cref="Spawn"/> не создаёт полоски бойцов.</summary>
       [SerializeField] private GameObject _healthBarPrefab;
        /// <summary>Переданный провайдер камеры для UI. Размещение бойцов от камеры не зависит.</summary>
        private ICameraProvider _cameras;
        /// <summary>Сохранённая фабрика UI. В текущем пути выдачи бойцов её <c>Create</c> не вызывается.</summary>
        private IHealthBarFactory _healthBarFactory;
        /// <summary>Привязки для очистки при удалении. В текущей реализации новые записи не добавляются.</summary>
        private readonly Dictionary<Unit, HealthBarView> _healthBars = new();

        /// <summary>Конфиг пересчёта на событии уровня, отдельный от ссылки в <c>GameBootstrap</c>.</summary>
        [SerializeField] private UnitUpgradeConfig _unitUpgradeConf;

        /// <summary>
        /// Очищает предыдущее состояние, связывает реестр, создаёт алгоритм размещения и пул, подписывается
        /// на события текущей сессии.
        /// </summary>
        /// <param name="events">Шина для гибели бойцов, повышения уровня и поражения.</param>
        /// <param name="registry">Записываемый сервисом реестр бойцов из <c>EntityIndex</c>.</param>
        /// <param name="weaponHitHandler">Правила, передаваемые компонентам стрельбы через бойца.</param>
        /// <param name="upgrades">Изменяемые коэффициенты всего отряда.</param>
        /// <param name="healthBarFactory">Фабрика UI, сохраняемая сервисом.</param>
        /// <param name="cameras">Общий источник камеры для интерфейса.</param>
        /// <param name="upgradeConfig">Конфиг роста характеристик от личного уровня бойцов.</param>
        public void Compose(
            IEventBus events,
            EntityRegistry<Unit> registry,
            IWeaponHitHandler weaponHitHandler,
            PlayerUpgrades upgrades,
            IHealthBarFactory healthBarFactory,
            ICameraProvider cameras,
            UnitUpgradeConfig upgradeConfig)
        {
            // Сначала работаем со старыми ссылками: прежние подписки и экземпляры нельзя оставлять в
            // предыдущем мире после повторного Compose.
            Dispose();

            _events = events;
            _registry = registry;
            _weaponHitHandler = weaponHitHandler;
             _cameras = cameras;
            _healthBarFactory = healthBarFactory;
            _upgrades = upgrades;
            // В сцене поле сервиса может быть не заполнено, поэтому берём конфиг из точки сборки.
            if (upgradeConfig != null) _unitUpgradeConf = upgradeConfig;
            _placement = new UnitPlacement(_unitConfig, _firstSpawnOffset);
           
            // Родитель определяет иерархию объектов, но не позицию в строю: её отдельно рассчитывают при
            // выдаче и обновляют через UnitFollowService.
            Transform parent = _unitsParent != null ? _unitsParent : transform;
            _pool = new PrefabPool<Unit>(_unitPrefab, parent);

            // Эти подписки принадлежат сервису, а не отдельным бойцам. Количество слушателей не растёт
            // вместе с размером отряда.
            _events.Subscribe<UnitDiedEvent>(OnUnitDied);
            _events.Subscribe<LevelUpEvent>(OnLevelUp);
            _events.Subscribe<UnitLevelUpEvent>(OnUnitLevelUp);
        }

        /// <summary>
        /// Пересчитывает общие коэффициенты, затем обновляет сохранённые в каждом бойце скорость и максимум
        /// HP.
        /// </summary>
        /// <param name="e">Достигнутый абсолютный уровень, а не число уровней за одно начисление.</param>
        private void OnLevelUp(LevelUpEvent e)
        {
            // Глобальный уровень по-прежнему задаёт денежный бонус и общие расчёты магазина. Боевые
            // характеристики каждого бойца теперь считаются от его личного уровня.
            _upgrades.ApplyLevel(e.NewLevel, _unitUpgradeConf);
        }

        /// <summary>Обновляет подпись уровня над полоской бойца после его личного повышения.</summary>
        private void OnUnitLevelUp(UnitLevelUpEvent e)
        {
            if (e.Unit == null) return;
            if (_healthBars.TryGetValue(e.Unit, out HealthBarView bar) && bar != null)
            {
                bar.SetLevel(e.NewLevel);
            }
        }

        /// <summary>
        /// Размещает одного бойца, назначает смещение в строю, настраивает его и добавляет в оба списка
        /// учёта.
        /// </summary>
        /// <remarks>
        /// Проверку свободных мест проводят магазин и положительный эффект. Внутри этого метода нет ни отказа
        /// по лимиту, ни вызова <see cref="Changed"/>.
        /// </remarks>
        /// <param name="origin">Мировая точка отсчёта, если лидера ещё нет.</param>
        /// <returns>Готовый боец, доступный в списке отряда и в реестре мира.</returns>
        public Unit Spawn(Vector3 origin)
        {
            // Вычисляем опору до изменения состава. При пустом списке это точка игрока, иначе текущая
            // позиция первого бойца, даже если покупка пришла из другого места.
            Vector3 anchor = _units.Count > 0 ? _units[0].transform.position : origin;
            Vector3 spawnPos = _placement.FindFreePosition(_units, origin);

            Unit unit = _pool.Get();

            // MoveTo сбрасывает скорости прежней жизни. Разность мировых позиций фиксирует смещение; в
            // дальнейшем оно прибавляется к позиции актуального лидера.
            unit.MoveTo(spawnPos);
            unit.FormationOffset = spawnPos - anchor;
            // Внутри Compose уже публикуются сообщения о здоровье и появлении. Получатель UnitSpawnedEvent
            // должен использовать бойца из события: в реестре его пока нет.
            unit.Compose(_events, _weaponHitHandler, _upgrades, _unitUpgradeConf);

            // Полоска создаётся для каждой выдачи и показывает уровень бойца с первой секунды.
            if (_healthBarFactory != null && _healthBarPrefab != null)
            {
                HealthBarView bar = _healthBarFactory.Create(
                    _healthBarPrefab, unit.transform, unit.Health, _cameras, unit.Level);
                if (bar != null) _healthBars[unit] = bar;
            }

            // После добавления оба списка содержат один и тот же объект. Следующий вызов Spawn сразу учтёт
            // его при поиске свободной позиции.
            _units.Add(unit);
            _registry.Add(unit);
            IgnoreCollisionsBetweenAllies(unit);
            return unit;
        }

        /// <summary>Отключает физические столкновения нового бойца с уже существующими союзниками.</summary>
        private void IgnoreCollisionsBetweenAllies(Unit added)
        {
            Collider[] addedColliders = added.Colliders;
            if (addedColliders == null) return;

            for (int u = 0; u < _units.Count; u++)
            {
                Unit other = _units[u];
                if (other == null || other == added) continue;
                Collider[] otherColliders = other.Colliders;
                if (otherColliders == null) continue;

                for (int i = 0; i < addedColliders.Length; i++)
                {
                    if (addedColliders[i] == null) continue;
                    for (int j = 0; j < otherColliders.Length; j++)
                    {
                        if (otherColliders[j] == null) continue;
                        Physics.IgnoreCollision(addedColliders[i], otherColliders[j], true);
                    }
                }
            }
        }

        /// <summary>
        /// Исключает бойца, освобождает связанный UI, возвращает объект в пул и при опустевшем составе
        /// сообщает о поражении.
        /// </summary>
        /// <param name="unit">Боец для удаления. <c>null</c> и объекты вне списка игнорируются.</param>
        public void Remove(Unit unit)
        {
            // Успешное удаление из списка служит защитой от повторного Release. Это важно, потому что пул
            // не проверяет двойной возврат.
            if (unit == null) return;
            if (!_units.Remove(unit)) return;
            
            if (_healthBars.TryGetValue(unit, out HealthBarView bar))
            {
                if (bar != null) Destroy(bar.gameObject);
                _healthBars.Remove(unit);
            }

            // Удаляем запись до отключения объекта. К моменту Changed наблюдатель видит уже обновлённый
            // список, реестр и нового лидера, если он есть.
            _registry.Remove(unit);
            _pool.Release(unit);
            Changed?.Invoke();

             // Одинаковый исход для гибели и отрицательного бонуса. Поражение определяется пустым списком,
             // а не смертью конкретного лидера.
             if (_units.Count == 0 && _events != null)
            {
                _events.Publish(new GameOverEvent());
            }
        }

        /// <summary>
        /// Снимает до заданного количества бойцов с конца списка, используя обычный путь
        /// <see cref="Remove"/>.
        /// </summary>
        /// <param name="count">
        /// Сколько бойцов нужно убрать. При неположительном значении или пустом списке цикл не выполняется.
        /// </param>
        public void RemoveRange(int count)
        {
            // После каждого удаления список короче. Берём заново последний элемент, чтобы не пропустить
            // бойца и оставить лидера до последнего.
            for (int i = 0; i < count && _units.Count > 0; i++)
            {
                Remove(_units[^1]);
            }
        }

        /// <summary>Переводит сообщение о нулевом здоровье в обычное удаление из отряда.</summary>
        /// <param name="died">Ссылка на погибшего бойца, а не индекс, который мог измениться.</param>
        private void OnUnitDied(UnitDiedEvent died) => Remove(died.Unit);

        /// <summary>
        /// Отписывает сервис, освобождает элементы UI и возвращает оставшихся бойцов в пул без объявления
        /// поражения.
        /// </summary>
        public void Dispose()
        {
            _events?.Unsubscribe<UnitDiedEvent>(OnUnitDied);
            _events?.Unsubscribe<LevelUpEvent>(OnLevelUp);
            _events?.Unsubscribe<UnitLevelUpEvent>(OnUnitLevelUp);

            foreach (var bar in _healthBars.Values)
                if (bar != null) Destroy(bar.gameObject);
            _healthBars.Clear();

            // Для разбора сцены не подходит Remove: на последнем бойце он опубликовал бы GameOverEvent.
            // Возвращаем объекты напрямую и чистим оба индекса целиком.
            if(_pool != null)
            {
                 for (int i = _units.Count - 1; i >= 0; i--)
                 {
                     _pool.Release(_units[i]);
                 }
            }

            _units.Clear();
            _registry?.Clear();
            _events = null;
        }

        /// <summary>Запускает ту же очистку при уничтожении компонента Unity.</summary>
        private void OnDestroy() => Dispose();
    }
}
