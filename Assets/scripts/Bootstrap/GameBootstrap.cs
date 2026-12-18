using Game.Blood;
using Game.Buffs;
using Game.Configs;
using Game.Core.Entities;
using Game.Core.Events;
using Game.Core.Loop;
using Game.Core.Pooling;
using Game.Economy;
using Game.Enemies;
using Game.Events;
using Game.Expiriance;
using Game.Player;
using Game.Save;
using Game.Shop;
using Game.UI.DamageNumber;
using Game.UI.GameOverUIController;
using Game.UI.HealthBar;
using Game.UI.LevelUIController;
using Game.UI.Minimap;
using Game.UI.ShopUIController;
using Game.Units;
using Game.Upgrades;
using Game.Weapons;
using Game.World;
using UnityEngine;

namespace Game.Bootstrap
{
    /// <summary>
    /// Точка сборки игровой сцены. Соединяет компоненты из Inspector с объектами C#, создаёт общие реестры и
    /// шину, запускает отряд и связывает экономику с событиями мира.
    /// </summary>
    /// <remarks>
    /// Порядок сборки определяет, кто получит начальные сообщения и в какой очередности будут вызываться
    /// обработчики. После запуска компонент также передаёт управление текущему лидеру и перемещает камеру.
    /// </remarks>
    public sealed class GameBootstrap : MonoBehaviour
    {
        /// <summary>Общий источник кадровых и физических шагов для игровых сервисов.</summary>
        [Header("Инфраструктура")]
        [SerializeField] private GameLoop _gameLoop;

        /// <summary>Получает ввод и перенаправляет его в тело выбранного бойца.</summary>
        [Header("Геймплей")]
        [SerializeField] private Player.Player _player;

        /// <summary>Владелец состава отряда, его пула и выбора лидера.</summary>
        [SerializeField] private UnitService _unitService;

        /// <summary>Управляет расписанием противников и обновляет преследование на шагах физики.</summary>
        [SerializeField] private EnemyService _enemyService;

        /// <summary>Создаёт бонусы и выбирает один из двух эффектов по знаку заряда.</summary>
        [SerializeField] private BuffService _buffService;

        /// <summary>Пересматривает ближайшие цели бойцов, используя реестры мира.</summary>
        [SerializeField] private UnitTargetingService _unitTargeting;

        /// <summary>Ведёт остальных бойцов за первым элементом списка отряда.</summary>
        [SerializeField] private UnitFollowService _unitFollowService;

        /// <summary>Материал общих эффектов вспышек и искр; не подменяет материал на префабе юнита.</summary>
        [Header("Визуал и Звук Оружия")]
        [SerializeField] private Material _flashMaterial;

        /// <summary>Материал частиц попадания по противнику для общего сервиса эффектов.</summary>
        [SerializeField] private Material _bloodMaterial;

        /// <summary>Клип, используемый общим сервисом при получении <c>WeaponFiredEvent</c>.</summary>
        [SerializeField] private AudioClip _shootSound;

        /// <summary>Клип общего отклика на <c>EntityHitEvent</c>.</summary>
        [SerializeField] private AudioClip _hitSound;

        /// <summary>Доля громкости общего звука выстрела от 0 до 1.</summary>
        [SerializeField, Range(0f, 1f)] private float _shootVolume = 0.3f;

        /// <summary>Громкость общего звука попадания в диапазоне от 0 до 1.</summary>
        [SerializeField, Range(0f, 1f)] private float _hitVolume = 0.5f;

        /// <summary>Связывает сообщения о попаданиях со столкновениями частиц и выдачей декалей.</summary>
        [Header("Кровь (Декали)")]
        [SerializeField] private BloodDecalSpawner _bloodDecalSpawner;

        /// <summary>Префаб одной временной отметки, из которого создаются экземпляры пула.</summary>
        [SerializeField] private BloodDecal _bloodDecalPrefab;

        /// <summary>
        /// Опорная точка, передаваемая при покупке бойца. Для непустого отряда размещение привязано к лидеру.
        /// </summary>
        [Header("Экономика")]
        [SerializeField] private Transform _unitSpawnPoint;

        /// <summary>
        /// Начальный баланс только при отсутствии ключа <c>Save_Money</c>, в том числе после сброса.
        /// </summary>
        [SerializeField] private int _startMoney = 0;

        /// <summary>Панель магазина, которой передаются каталог, баланс и данные отряда.</summary>
        [Header("UI")]
        [SerializeField] private ShopUIController _shopUI;

        /// <summary>Проецирует сообщения о величине урона в координаты экранной панели.</summary>
        [SerializeField] private DamageNumberUIManager _damageNumbers;

        /// <summary>Получатель начального состояния и дальнейших изменений прогресса.</summary>
        [SerializeField] private LevelUIController _levelUI;

        /// <summary>Показывает выбор между перезапуском с сохранением и полным сбросом.</summary>
        [SerializeField] private GameOverUIController _gameOverUI;

        /// <summary>
        /// Обязательная ссылка на контроллер радара: <see cref="Awake"/> вызывает его <c>Compose</c>
        /// напрямую.
        /// </summary>
        [SerializeField] private MinimapController _minimap;


        /// <summary>Общий индекс бойцов, противников и предметов на время жизни сцены.</summary>
        private EntityIndex _entities;
        /// <summary>Шина текущей сцены, одна для сервисов, сущностей и интерфейса.</summary>
        private IEventBus _events;
        /// <summary>Провайдер главной камеры для интерфейса и системы сопровождения.</summary>
        private ICameraProvider _cameras;
        /// <summary>Общий источник ввода для движения, прицела и камеры.</summary>
        private IPlayerInput _input;
        /// <summary>Орбитальная камера от третьего лица, следящая за текущим лидером.</summary>
        private ThirdPersonCameraController _cameraController;
        /// <summary>Прицел управляемого лидера по курсору и запрос ручного огня.</summary>
        private LeaderAimController _leaderAim;
        /// <summary>Визуальная подсветка текущего управляемого бойца.</summary>
        private LeaderHighlight _leaderHighlight;

        /// <summary>Пул следов на поверхностях; создаётся только при наличии спавнера и префаба.</summary>
        private PrefabPool<BloodDecal> _decalPool;

        /// <summary>Общий баланс для наград, покупок и сохранения при перезапуске.</summary>
        private Wallet _wallet;
        /// <summary>Общие для всех бойцов модификаторы уровня и покупок.</summary>
        private PlayerUpgrades _upgrades;
        /// <summary>Каталог товаров и проверка условий покупки.</summary>
        private ShopService _shopService;
        /// <summary>Подписчик на гибель врагов, который переводит награду в изменение баланса.</summary>
        private MoneyRewardService _rewardService;
        /// <summary>
        /// Хранит текущий уровень и остаток опыта; подключается к наградам через
        /// <see cref="OnEnemyDiedForExp"/>.
        /// </summary>
        private ExpirianceService _expService;
        
        /// <summary>
        /// Реакции на сообщения о боевых эффектах, отдельные от расчёта урона и состава отряда.
        /// </summary>
        private CombatFeedbackService _feedbackService;

        /// <summary>
        /// Источник стартовых коэффициентов. Для последующих уровней <c>UnitService</c> читает свою ссылку на
        /// конфиг.
        /// </summary>
        [SerializeField] private UnitUpgradeConfig _unitUpgradeConf;

        /// <summary>
        /// Создаёт контекст сцены, подключает сервисы и готовит первые данные UI до начала обычных тиков
        /// Unity.
        /// </summary>
        /// <remarks>
        /// Большинство ссылок на компоненты обязательны. Например, без <c>_minimap</c> выполнение прервётся
        /// до подключения следования, опыта, бонусов и обработки конца игры.
        /// </remarks>
        /// 
        private void Awake()
        {
            // Создаём один комплект зависимостей на сцену. Издатель и подписчики должны получить именно
            // одну шину, а не просто разные экземпляры одного типа.
            _entities = new EntityIndex();
            _events = new EventBus();
            _cameras = new CameraProvider();
            Transform cameraTransform = _cameras.Transform;
            // Отсоединяем камеру с сохранением мировой позы: дальше её координаты вычисляются независимо от
            // перемещения бывшего родителя.
            if (cameraTransform != null) cameraTransform.SetParent(null, true);

            // Один экземпляр ввода читают движение, камера и прицел. Камера создаётся до игрока, чтобы
            // движение сразу переводило оси относительно её текущего угла.
            _input = new KeyboardPlayerInput();
            _cameraController = new ThirdPersonCameraController(cameraTransform, _input);

            // Сначала связываем ввод и загружаем улучшения. Первый боец получит уже рассчитанные HP и
            // скорость, а обработчик попаданий — тот же объект улучшений, что и магазин.
            ComposePlayer(); Debug.Log("1 Player");
            ComposeEconomy(); Debug.Log("2 Economy");
            
            // Общий обработчик подписывается до первых игровых тиков. Его материалы и звуки приходят из
            // полей GameBootstrap, а не с префаба отдельного бойца.
            _feedbackService = new CombatFeedbackService(
                _events, transform, _cameras, _flashMaterial, _bloodMaterial, _shootSound, _hitSound,
                _shootVolume, _hitVolume);

            // После появления лидера системы наведения, противники и радар смогут читать один и тот же
            // реестр. Фактический порядок задают вызовы, а не номера в диагностических сообщениях.
            ComposeUnits();  Debug.Log("3 Units");
            ComposeLeaderControl();
            _damageNumbers.Compose(_events, _cameras); Debug.Log("4 DamageUI");
            ComposeTargeting();  Debug.Log("5 Targeting");
            ComposeEnemies();  Debug.Log("7 Enemies");
            _minimap.Compose(_entities, _cameras.Camera);
            ComposeFollow();   Debug.Log("6 Follow");
           
            // Восстанавливаем опыт без генерации LevelUpEvent. Шкала должна подписаться до первой
            // публикации: шина не повторит сообщение позднему слушателю.
            ComposeExpService(); Debug.Log("8 Exp");
            _levelUI.Compose(_events);
            _gameOverUI.Compose(_events, _wallet, _upgrades, _expService);
            _expService.PublishCurrentState();
            ComposeBuffs();
            ComposeBlood();

            // Сначала свои реакции на поражение регистрируют контроллеры. Этот обработчик отключит игровые
            // панели после того, как они получат событие.
            _events.Subscribe<GameOverEvent>(OnGameOver);
        }

        /// <summary>
        /// Выключает объекты магазина, индикатора уровня и чисел урона. Экран поражения, радар и цикл времени
        /// управляются отдельно.
        /// </summary>
        /// <param name="e">Сигнал об удалении последнего бойца; дополнительных данных не требуется.</param>
        private void OnGameOver(GameOverEvent e)
        {
            // SetActive(false) запускает OnDisable у контроллеров: они снимают подписки и убирают временные
            // элементы интерфейса.
            if (_shopUI != null) _shopUI.gameObject.SetActive(false);
            if (_levelUI != null) _levelUI.gameObject.SetActive(false);
            if (_damageNumbers != null) _damageNumbers.gameObject.SetActive(false);
        }

        /// <summary>
        /// Восстанавливает уровень и опыт внутри уровня, затем подключает получение наград за противников.
        /// </summary>
        private void ComposeExpService()
        {
            _expService = new ExpirianceService(_events, SaveService.GetLevel(), SaveService.GetExp());
            // Публикация EnemyDiedEvent к этому моменту уже имеет получателей для кошелька и удаления
            // врага. Опыт начисляется после них, даже если он сразу меняет уровень.
            _events.Subscribe<EnemyDiedEvent>(OnEnemyDiedForExp);
        }

        /// <summary>
        /// Подключает следование за лидером. Отсутствие компонента оставляет ведомых без команд строя, но не
        /// прерывает остальную сборку.
        /// </summary>
        private void ComposeFollow()
        {
            if (_unitFollowService == null)
            {
                Debug.LogError("[GameBootstrap] _unitFollowService НЕ НАЗНАЧЕН в инспекторе!");
                return;
            }
            _unitFollowService.Compose(_gameLoop, _unitService);
        }

        /// <summary>Передаёт сервису опыта рассчитанную врагом награду без применения денежного бонуса.</summary>
        /// <param name="e">Снимок наград. Сама ссылка на врага для начисления уже не требуется.</param>
        private void OnEnemyDiedForExp(EnemyDiedEvent e)
        {
            // Глобальная шкала по-прежнему получает полную награду: от неё зависят сохранение, сложность,
            // деньги и витрина магазина.
            _expService.AddExp(e.ExpReward);
            if (e.ExpReward <= 0f || _unitService == null) return;

            // Личный опыт получает убийца. Если источник неизвестен или он уже выбыл, награду получают
            // все живые бойцы, чтобы опыт не терялся.
            Unit killer = e.Killer;
            if (killer != null && killer.IsAlive)
            {
                killer.AddExp(e.ExpReward);
                return;
            }

            var units = _unitService.Units;
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                if (unit != null && unit.IsAlive) unit.AddExp(e.ExpReward);
            }
        }

        /// <summary>
        /// Создаёт контроллер прицела лидера и рантайм-подсветку управляемого бойца. Вызывается после
        /// появления первого бойца, чтобы прицел сразу видел актуальный состав.
        /// </summary>
        private void ComposeLeaderControl()
        {
            _leaderAim = new LeaderAimController();
            _leaderAim.Compose(_input, _cameras, _unitService);
            _leaderHighlight = new LeaderHighlight();
        }

        /// <summary>
        /// Выбирает баланс, восстанавливает улучшения, создаёт магазин с пятью эффектами и только затем
        /// строит его интерфейс.
        /// </summary>
        /// <remarks>
        /// Регистрация товара не применяет его эффект. Состав отряда и доступные места проверяются при
        /// покупке.
        /// </remarks>
        private void ComposeEconomy()
        {
            int savedMoney = SaveService.GetMoney();
            int currentLevel = SaveService.GetLevel();

            // Нулевой сохранённый баланс и отсутствие сохранения — разные состояния. Проверка самого ключа
            // не позволяет заново выдавать стартовую сумму после траты всех монет.
            bool isNewGame = !PlayerPrefs.HasKey("Save_Money");
            int actualMoney = Mathf.Max(0, isNewGame ? _startMoney : savedMoney);

            // Все эффекты магазина и обработчики наград работают с этими же экземплярами. Изменение бонуса
            // сразу доступно следующему расчёту урона.
            _wallet = new Wallet(_events, actualMoney);
            _upgrades = new PlayerUpgrades();
            _upgrades.Init(_unitUpgradeConf);
            _shopService = new ShopService(_wallet, _events);
            _rewardService = new MoneyRewardService(_events, _wallet, _upgrades);

            // Восстанавливаем отдельные слагаемые покупок, затем пересчитываем уровневую часть от
            // сохранённого уровня. При отсутствии конфига ApplyLevel ничего не меняет.
            _upgrades.LoadBonuses(
                SaveService.GetDmgBonus(), 
                SaveService.GetFireRateBonus(),
                SaveService.GetCritChanceBonus(),
                SaveService.GetCritDamageBonus()
            );
            _upgrades.ApplyLevel(currentLevel, _unitUpgradeConf);

            // Аргументы цен идут в порядке BasePrice, startPrice. Первая реальная цена берётся из
            // сохранения или из второго числа, а не из BasePrice. Id входит в ключ сохранения.
            _shopService.Register(new ShopItem(1, "Солдат", 100, 100, new SpawnUnitUpgrade(_unitService, _unitSpawnPoint)));
            _shopService.Register(new ShopItem(2, "Урон +10%", 80, 80, new DamageUpgrade(_upgrades, 0.1f)));
            // Скорострельность уменьшает задержку между выстрелами на 0.06 с, а не умножает её на процент.
            _shopService.Register(new ShopItem(3, "Скорострельность +0.06с", 120, 120, new FirerateUpgrade(_upgrades, 0.06f)));
            // Шанс растёт на 1 процентный пункт, а критический множитель — на 0.25 абсолютно.
            _shopService.Register(new ShopItem(4, "Шанс крита +1%", 60, 60, new CritChanceUpgrade(_upgrades, 0.01f)));
            _shopService.Register(new ShopItem(5, "Крит. урон +25%", 90, 90, new CritDamageUpgrade(_upgrades, 0.25f)));

            // Список товаров должен быть заполнен заранее: Compose сразу создаёт карточки. Первый боец
            // появится только в ComposeUnits.
            _shopUI.Compose(_events, _shopService, _wallet, _upgrades, _unitService);
        }

        /// <summary>
        /// Выбирает реализацию ввода с клавиатуры и подключает движение к физическому шагу общего цикла.
        /// </summary>
        private void ComposePlayer() => _player.Compose(_input, _gameLoop, _cameraController);

        /// <summary>
        /// Настраивает отряд, создаёт первого бойца от позиции игрока и сразу передаёт ему управление.
        /// </summary>
        private void ComposeUnits()
        {
            // Один обработчик читает три реестра и текущие улучшения для всех бойцов. Попадания не требуют
            // отдельного обработчика на каждый экземпляр.
            var hitHandler = new UnitWeaponHitHandler(_entities, _events, _upgrades);

            // UnitService должен успеть создать пул и подписаться на смерти до первого Spawn. Сам Unit
            // публикует начальное состояние уже внутри вызова Spawn.
            _unitService.Compose(
                _events, _entities.Units, hitHandler, _upgrades,
                new HealthBarFactory(_events), _cameras, _unitUpgradeConf);
            Unit mainUnit = _unitService.Spawn(_player.transform.position);
            if (mainUnit != null)
            {
                // Не ждём первого LateUpdate: следующий физический тик должен менять скорость лидера, а не
                // исходного тела объекта player.
                _player.SetControlledBody(mainUnit.Body);
            }
        }

        /// <summary>
        /// Обновляет короткоживущие эффекты, у которых нет собственного компонента: трассеры, вспышки света,
        /// гильзы и комикс-берсты.
        /// </summary>
        private void Update()
        {
            _feedbackService?.Tick(Time.deltaTime);
        }

        /// <summary>
        /// После кадровых обновлений уточняет лидера, перенаправляет ввод и плавно смещает камеру вслед за
        /// актуальной целью.
        /// </summary>
        private void LateUpdate()
        {
            if (_unitService == null || _player == null) return;

            // После удаления первого бойца следующий сам занимает индекс 0. Повторная передача того же тела
            // безопасна: PlayerMovement.SetBody сравнивает ссылки.
            Unit mainUnit = _unitService.MainUnit;
            
            if (mainUnit != null)
            {
                _player.SetControlledBody(mainUnit.Body);
            }
            else
            {
                // Когда список пуст, возвращаем управление собственному Rigidbody игрока. Это отдельный
                // путь, на котором компонент ищется прямо в кадре.
                _player.SetControlledBody(_player.GetComponent<Rigidbody>());
            }

            // Выбор тела не зависит от наличия камеры. Для камеры выбираем положение по тому же правилу:
            // лидер, а при пустом отряде — объект игрока.
            Transform target = mainUnit != null ? mainUnit.transform : _player.transform;
            _cameraController?.Tick(target, Time.deltaTime);

            // Прицел считается после камеры: луч из центра экрана использует уже обновлённый в этом кадре
            // поворот, поэтому выстрел на следующем кадре точно соответствует видимому перекрестию.
            _leaderAim?.Tick();

            // Подсветка привязана только к живому лидеру; пустой отряд скрывает её.
            _leaderHighlight?.Tick(Time.deltaTime, mainUnit != null ? mainUnit.transform : null);
        }

        /// <summary>
        /// Передаёт системе наведения общие реестры и тот же физический цикл, который использует движение.
        /// </summary>
        private void ComposeTargeting() => _unitTargeting.Compose(_gameLoop, _entities, _unitService);

        /// <summary>
        /// Передаёт противникам контекст мира и фабрику полосок HP, после чего разрешает накопление таймера
        /// появления.
        /// </summary>
        private void ComposeEnemies()
        {
            _enemyService.Compose(_events, _gameLoop, _entities, _cameras, new HealthBarFactory(_events));
            // Сохранённый уровень игрока должен сразу задавать уровень новых врагов после перезапуска.
            _enemyService.SetStartingLevel(SaveService.GetLevel());
            // Команда только поднимает флаг. Первый экземпляр появится, когда OnTick накопит заданный в
            // сцене интервал.
            _enemyService.StartSpawning();
        }

        /// <summary>
        /// Подключает две стратегии к одному сервису предметов: положительный заряд добавляет бойцов,
        /// отрицательный снимает их с конца списка.
        /// </summary>
        private void ComposeBuffs() =>
            _buffService.Compose(
                _events,
                _gameLoop,
                _entities,
                new SpawnUnitsEffect(_unitService),
                new RemoveUnitsEffect(_unitService));

        /// <summary>
        /// Проверяет ссылки на визуальный эффект, создаёт пул декалей и передаёт его получателю событий
        /// попадания.
        /// </summary>
        private void ComposeBlood()
        {
            // При ошибке завершается только настройка следов на поверхностях. Расчёт урона и обработчики
            // остальных событий от этого пула не зависят.
            if (_bloodDecalSpawner == null)
            {
                Debug.LogError("В GameBootstrap не назначен _bloodDecalSpawner!");
                return;
            }

            if (_bloodDecalPrefab == null)
            {
                Debug.LogError("В GameBootstrap не назначен _bloodDecalPrefab!");
                return;
            }

            // Декаль получает случайный размер при каждом размещении. Возврат к единичному масштабу не даёт
            // перенести прежнее растяжение в следующую выдачу.
            _decalPool = new PrefabPool<BloodDecal>(
                _bloodDecalPrefab,
                onRelease: d => d.transform.localScale = Vector3.one);

            _bloodDecalSpawner.Compose(_entities, _decalPool, _events);
            
            Debug.Log("Спавнер крови успешно инициализирован!"); 
        }

        /// <summary>
        /// Отключает явно управляемые сервисы и собственные обработчики при разборке сцены. Другие компоненты
        /// снимают свои подписки в <c>OnDisable</c> или <c>OnDestroy</c>.
        /// </summary>
        private void OnDestroy()
        {
            // Сначала снимаем управление с бойцов и убираем рантайм-объекты подсветки, пока состав ещё
            // существует.
            _leaderAim?.Dispose();
            _leaderHighlight?.Dispose();
            _leaderAim = null;
            _leaderHighlight = null;

            // Затем даём сервисам обработать свои объекты, пока записи в реестрах ещё доступны. Затем
            // удаляем оставшиеся ссылки из общего индекса.
            _unitService?.Dispose();
            _enemyService?.Dispose();
            _buffService?.Dispose();
            _player?.Dispose();
            _entities?.Clear();

            _decalPool = null;
            _feedbackService?.Dispose();

            // Эти две подписки принадлежат самому GameBootstrap, а не сервису опыта. Dispose сервиса не
            // может снять их вместо владельца.
            _events?.Unsubscribe<EnemyDiedEvent>(OnEnemyDiedForExp);
            _events?.Unsubscribe<GameOverEvent>(OnGameOver);
            _expService?.Dispose();
        }
    }
}