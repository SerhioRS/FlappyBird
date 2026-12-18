using Game.Core.Entities;
using Game.Core.Events;
using Game.Core.Loop;
using Game.Core.Pooling;
using Game.Events;
using Game.UI.HealthBar;
using Game.World;
using System.Collections.Generic;
using System;
using UnityEngine;
using Game.Configs;

namespace Game.Enemies
{
    /// <summary>
    /// Владеет пулом противников, расписанием их появления и списком поведений преследования. Кадровый таймер
    /// создаёт врагов, физические шаги двигают уже выданных.
    /// </summary>
    /// <remarks>
    /// Подписки и пул готовятся в <see cref="Compose"/>. Накопление времени начинается отдельно, по команде
    /// <see cref="StartSpawning"/>.
    /// </remarks>
    public sealed class EnemyService : MonoBehaviour
    {
        /// <summary>Минимальная задержка появления после ускорения частоты уровнем сложности.</summary>
        private const float MinSpawnInterval = 0.4f;

        /// <summary>Шаблон противника и источник радиуса первоначального поиска бойца.</summary>
        [SerializeField] private Enemy _enemyPrefab;

        /// <summary>Базовое время между появлениями в игровых секундах; сокращается множителем сложности.</summary>
        [SerializeField, Min(0.1f)] private float _interval = 0.6f;

        /// <summary>Максимальное случайное смещение от позиции сервиса в обе стороны по мировой оси Z.</summary>
        [SerializeField, Min(0f)] private float _randomOffsetY = 4f;

        /// <summary>
        /// Необязательная таблица роста характеристик врага. При её отсутствии все коэффициенты равны 1.
        /// </summary>
        [SerializeField] DiffficultyConfig _diffConf;

        /// <summary>
        /// Необязательная опорная точка появления. Если не назначена, используется трансформ самого сервиса.
        /// </summary>
        [SerializeField] private Transform locationTransform;
        /// <summary>
        /// Уровень для следующих выдач. Изначально 1, меняется по сообщению о повышении уровня игрока.
        /// </summary>
        private int _currentEnemyLevel = 1;

        /// <summary>Отдельный объект преследования для каждого активного врага в этой сессии.</summary>
        private readonly List<EnemyChaseBehaviour> _behaviours = new();

        /// <summary>Источник целей для врагов и общий реестр для их собственной регистрации.</summary>
        private EntityIndex _index;
        /// <summary>
        /// Хранилище переиспользуемых экземпляров. При возврате вызывает <see cref="OnEnemyReleased"/>.
        /// </summary>
        private PrefabPool<Enemy> _pool;
        /// <summary>Шина, на которой сервис получает сигналы о смерти врагов и уровнях игрока.</summary>
        private IEventBus _events;
        /// <summary>Цикл для планирования выдач и отдельных шагов преследования.</summary>
        private IGameLoop _loop;
        /// <summary>Источник камеры для экранных полосок противников.</summary>
        private ICameraProvider _cameras;
        /// <summary>Фабрика, создающая отдельное представление здоровья на каждую новую жизнь врага.</summary>
        private IHealthBarFactory _healthBars;

        /// <summary>
        /// Накопленные секунды с последнего появления; во время остановки расписания значение сохраняется.
        /// </summary>
        private float _timer;
        /// <summary>Разрешение на новые выдачи, не на движение уже выданных противников.</summary>
        private bool _spawning;

        /// <summary>
        /// Локальное уведомление о враге, который уже настроен, внесён в реестр и получил поведение.
        /// </summary>
        public event Action<Enemy> Spawned;

        /// <summary>
        /// Отключает прежние обработчики, создаёт пул и разделяет подписки по виду требуемого шага.
        /// </summary>
        /// <param name="events">Шина для гибели и смены уровня.</param>
        /// <param name="loop">Источник кадрового и фиксированного времени.</param>
        /// <param name="index">Общие реестры бойцов и противников.</param>
        /// <param name="cameras">Провайдер камеры для проекции UI.</param>
        /// <param name="healthBars">Фабрика полосок над появляющимися врагами.</param>
        public void Compose(IEventBus events, IGameLoop loop, EntityIndex index, ICameraProvider cameras, IHealthBarFactory healthBars)
        {
            Dispose();

            _events = events;
            _loop = loop;
            _index = index;
            _cameras = cameras;
            _healthBars = healthBars;

            // Пул сохраняет компоненты между жизнями, но не их UI. Снятие полоски привязано к возврату и не
            // зависит от того, кто вызвал Release.
            _pool = new PrefabPool<Enemy>(_enemyPrefab, null, onRelease: OnEnemyReleased);

            _events.Subscribe<EnemyDiedEvent>(OnEnemyDied);
            _events.Subscribe<LevelUpEvent>(OnLevelUp);

            // Подписки обе активны даже при остановленном расписании. Проверка _spawning есть только в
            // кадровом таймере, поэтому преследование не прерывается.
            _loop.FixedUpdated += OnFixedTick;
            _loop.Updated += OnTick;
        }

        /// <summary>
        /// Разрешает кадровому таймеру накапливать время. Мгновенного появления или обнуления таймера нет.
        /// </summary>
        public void StartSpawning() => _spawning = true;

        /// <summary>
        /// Приостанавливает новые появления, не отзывая существующих врагов и не сбрасывая прошедшее время.
        /// </summary>
        public void StopSpawning() => _spawning = false;

        /// <summary>Базовый интервал между появлениями в секундах; итоговый зависит от уровня сложности.</summary>
        public float SpawnInterval => _interval;

        /// <summary>Сколько противников этого спавнера сейчас участвует в симуляции.</summary>
        public int AliveCount => _behaviours.Count;

        /// <summary>Уровень, с которым появятся следующие противники этого спавнера.</summary>
        public int CurrentEnemyLevel => _currentEnemyLevel;

        /// <summary>
        /// Синхронизирует уровень будущих противников с сохранённым прогрессом при загрузке сцены.
        /// </summary>
        /// <param name="playerLevel">Сохранённый абсолютный уровень игрока, не меньше первого.</param>
        public void SetStartingLevel(int playerLevel)
        {
            _currentEnemyLevel = Mathf.Max(1, playerLevel);
        }

        /// <summary>Накапливается ли сейчас кадровый таймер появления.</summary>
        public bool IsSpawning => _spawning;

        /// <summary>
        /// Выдаёт одного противника немедленно, не дожидаясь интервала. Доступно только после
        /// <see cref="Compose"/>; при отсутствии пула вызов безопасно ничего не делает.
        /// </summary>
        public void SpawnNow() => Spawn();

        /// <summary>
        /// Один раз выбирает новый уровень для всех последующих противников до следующего повышения.
        /// </summary>
        /// <param name="e">
        /// Абсолютный уровень игрока. Начальная публикация состояния опыта не является этим событием.
        /// </param>
        private void OnLevelUp(LevelUpEvent e)
        {
            // Для целочисленного Random.Range верхняя граница исключена: добавится 0 или 1. Небольшой
            // разброс сохраняет давление, но не подбрасывает уровень врага на десятки ступеней.
            _currentEnemyLevel = Mathf.Max(1, e.NewLevel + UnityEngine.Random.Range(0, 2));
        }

        /// <summary>При работающем расписании выдаёт не больше одного врага за кадр.</summary>
        /// <param name="deltaTime">Прошедшие игровые секунды, переданные через <c>IGameLoop.Updated</c>.</param>
        private void OnTick(float deltaTime)
        {
            if (!_spawning) return;

            // Базовый интервал из сцены сокращается уровнем сложности, но не ниже минимального порога.
            // При превышении порога остаток не переносится на следующий цикл.
            float interval = _diffConf != null
                ? Mathf.Max(MinSpawnInterval, _interval * _diffConf.GetSpawnIntervalMultiplier(_currentEnemyLevel))
                : _interval;
            _timer += deltaTime;
            if (_timer < interval) return;

            _timer = 0f;
            Spawn();
        }

        /// <summary>Обновляет цель, поворот и команду скорости каждого зарегистрированного поведения.</summary>
        /// <param name="_">
        /// Длительность шага не передаётся далее: поведение задаёт скорости, а физика интегрирует их.
        /// </param>
        private void OnFixedTick(float _)
        {
            for (int i = 0; i < _behaviours.Count; i++)
            {
                _behaviours[i].Tick();
            }
        }

        /// <summary>
        /// Берёт экземпляр из пула, размещает его, применяет коэффициенты текущего уровня и регистрирует
        /// нового участника симуляции.
        /// </summary>
        private void Spawn()
        {
            if (_pool == null || _enemyPrefab == null) return;

            // Появление привязано к назначенной точке, а если она не задана в инспекторе — к самому сервису.
            // Пустая ссылка не должна прерывать спавн через UnassignedReferenceException.
            Transform spawnOrigin = locationTransform != null ? locationTransform : transform;
            Vector3 position = spawnOrigin.position;
            position.y += _randomOffsetY;
            Enemy enemy = _pool.Get();
            enemy.MoveTo(position);

            // Коэффициенты — снимок на момент появления. Следующий LevelUpEvent поменяет уровень для
            // будущих выдач, но не перепишет HP или награду уже активного врага.
            float hpMult = _diffConf != null ? _diffConf.GetHealthMultiplier(_currentEnemyLevel) : 1f;
            float dmgMult = _diffConf != null ? _diffConf.GetDamageMultiplier(_currentEnemyLevel) : 1f;
            float spdMult = _diffConf != null ? _diffConf.GetSpeedMultiplier(_currentEnemyLevel) : 1f;

            float rewardMult = _diffConf != null ? _diffConf.GetRewardMultiplier(_currentEnemyLevel) : 1f;

            // Сначала восстанавливаем модель здоровья. При подключении полоска сможет сразу прочитать
            // конечный максимум, даже если пропустила Changed во время ResetTo.
            enemy.Compose(_events, _cameras, _index.Units, hpMult, dmgMult, spdMult, rewardMult, _currentEnemyLevel);
            enemy.AttachHealthBar(_healthBars);

            // Поведение создаётся заново даже для экземпляра из пула: ссылка на преследуемого бойца из
            // прошлой жизни не переносится.
            _index.Enemies.Add(enemy);
            _behaviours.Add(new EnemyChaseBehaviour(enemy, _index.Units, _enemyPrefab.Config.PlayerFindRadius));

            Spawned?.Invoke(enemy);
        }

        /// <summary>
        /// Убирает противника из симуляции и реестра до деактивации. Распределение наград выполняют другие
        /// подписчики того же события. В пул объект возвращается только после процедурной анимации гибели.
        /// </summary>
        /// <param name="died">Сигнал с экземпляром врага и уже вычисленными наградами.</param>
        private void OnEnemyDied(EnemyDiedEvent died)
        {
            Enemy enemy = died.Enemy;
            if (enemy == null) return;

            // Обработчик вызывается внутри публикации смерти. К моменту возврата из TakeDamage враг уже
            // может быть выключен и недоступен в реестре.
            RemoveBehaviour(enemy);
            _index.Enemies.Remove(enemy);

            // Пул сохраняется в локальной переменной: анимация переживёт повторный Compose сервиса.
            PrefabPool<Enemy> pool = _pool;
            enemy.PlayDeathSequence(() => pool?.Release(enemy));
        }

        /// <summary>Убирает отдельный объект полоски перед выключением врага пулом.</summary>
        /// <param name="enemy">Возвращаемый экземпляр, если он ещё не уничтожен.</param>
        private void OnEnemyReleased(Enemy enemy)
        {
            if (enemy != null) enemy.DetachHealthBar();
        }

        /// <summary>
        /// Находит поведение по ссылке на его владельца и удаляет первое совпадение при обходе с конца.
        /// </summary>
        /// <param name="enemy">Противник, который больше не должен получать команды движения.</param>
        private void RemoveBehaviour(Enemy enemy)
        {
            for (int i = _behaviours.Count - 1; i >= 0; i--)
            {
                if (_behaviours[i].Enemy != enemy) continue;

                _behaviours.RemoveAt(i);
                return;
            }
        }

        /// <summary>
        /// Снимает подписки, останавливает расписание и очищает учёт противников. Не рассылает сообщения о
        /// гибели и не выдаёт награды.
        /// </summary>
        public void Dispose()
        {
            _events?.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
             _events?.Unsubscribe<LevelUpEvent>(OnLevelUp);

            if (_loop != null)
            {
                _loop.FixedUpdated -= OnFixedTick;
                _loop.Updated -= OnTick;
            }

            // В отличие от OnEnemyDied, этот путь не возвращает активные экземпляры в пул по одному.
            // Очистка списков прекращает управление ими, но не выключает объекты сцены.
            _behaviours.Clear();
            _index?.Enemies.Clear();
            _events = null;
            _loop = null;
            _spawning = false;
        }

        /// <summary>Отключает обработчики и учёт противников при разрушении компонента.</summary>
        private void OnDestroy() => Dispose();
    }
}
