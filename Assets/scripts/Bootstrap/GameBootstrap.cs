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
using Game.UI.MiniMap;
using Game.UI.ShopUIController;
using Game.Units;
using Game.Upgrades;
using Game.Weapons;
using Game.World;
using UnityEngine;

namespace Game.Bootstrap
{
    /// <summary>
    /// Композиционный корень. Единственное место, где создаются сервисы
    /// и связываются зависимости. Игровой логики не содержит.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [Header("Камера")]
        [Tooltip("Смещение камеры относительно игрока (X, Y, Z). Y - высота, Z - наклон назад.")]
        [SerializeField] private Vector3 _cameraOffset = new Vector3(0f, 15f, -10f);
        [SerializeField] private float _cameraSmoothTime = 0.15f;

        [Header("Инфраструктура")]
        [SerializeField] private GameLoop _gameLoop;

        [Header("Геймплей")]
        [SerializeField] private Player.Player _player;
        [SerializeField] private UnitService _unitService;
        [SerializeField] private EnemyService _enemyService;
        [SerializeField] private BuffService _buffService;
        [SerializeField] private UnitTargetingService _unitTargeting;
        [SerializeField] private UnitFollowService _unitFollowService;

        [Header("Визуал и Звук Оружия")]
        [SerializeField] private Material _flashMaterial;
        [SerializeField] private Material _bloodMaterial;
        [SerializeField] private AudioClip _shootSound;
        [SerializeField] private AudioClip _hitSound;
        [SerializeField, Range(0f, 1f)] private float _shootVolume = 0.3f;
        [SerializeField, Range(0f, 1f)] private float _hitVolume = 0.5f;

        [Header("Кровь (Декали)")]
        [SerializeField] private BloodDecalSpawner _bloodDecalSpawner;
        [SerializeField] private BloodDecal _bloodDecalPrefab;

        [Header("Экономика")]
        [SerializeField] private Transform _unitSpawnPoint;
        [SerializeField] private int _startMoney = 0;

        [Header("UI")]
        [SerializeField] private ShopUIController _shopUI;
        [SerializeField] private DamageNumberUIManager _damageNumbers;
        [SerializeField] private LevelUIController _levelUI;
        [SerializeField] private GameOverUIController _gameOverUI;
        [SerializeField] private MinimapController _minimap;


        private EntityIndex _entities;
        private IEventBus _events;
        private ICameraProvider _cameras;
        private Transform _cameraTransform;
        private Transform _cameraTarget;
        
        private Vector3 _cameraFollowVelocity;
        private PrefabPool<BloodDecal> _decalPool;

        private Wallet _wallet;
        private PlayerUpgrades _upgrades;
        private ShopService _shopService;
        private MoneyRewardService _rewardService;
        private ExpirianceService _expService;
        
        private CombatFeedbackService _feedbackService;

        [SerializeField] private UnitUpgradeConfig _unitUpgradeConf;

        private void Awake()
        {
            _entities = new EntityIndex();
            _events = new EventBus();
            _cameras = new CameraProvider();
            _cameraTransform = _cameras.Transform;
            if (_cameraTransform != null) _cameraTransform.SetParent(null, true);

            ComposePlayer(); Debug.Log("1 Player");
            ComposeEconomy(); Debug.Log("2 Economy");
            
            // Создаем сервис визуала и звука (он подпишется на события)
            _feedbackService = new CombatFeedbackService(
                _events, transform, _flashMaterial, _bloodMaterial, _shootSound, _hitSound, _shootVolume, _hitVolume);

            ComposeUnits();  Debug.Log("3 Units");
            _damageNumbers.Compose(_events, _cameras); Debug.Log("4 DamageUI");
            ComposeTargeting();  Debug.Log("5 Targeting");
            ComposeEnemies();  Debug.Log("7 Enemies");
            _minimap.Compose(_entities, _cameras.Camera);
            ComposeFollow();   Debug.Log("6 Follow");
           
            ComposeExpService(); Debug.Log("8 Exp");
            _levelUI.Compose(_events);
            _gameOverUI.Compose(_events, _wallet, _upgrades, _expService);
            _expService.PublishCurrentState();
            ComposeBuffs();
            ComposeBlood();

            _events.Subscribe<GameOverEvent>(OnGameOver);
        }

        private void OnGameOver(GameOverEvent e)
        {
            if (_shopUI != null) _shopUI.gameObject.SetActive(false);
            if (_levelUI != null) _levelUI.gameObject.SetActive(false);
            if (_damageNumbers != null) _damageNumbers.gameObject.SetActive(false);
        }

        private void ComposeExpService()
        {
            _expService = new ExpirianceService(_events, SaveService.GetLevel(), SaveService.GetExp());
            _events.Subscribe<EnemyDiedEvent>(OnEnemyDiedForExp);
        }

        private void ComposeFollow()
        {
            if (_unitFollowService == null)
            {
                Debug.LogError("[GameBootstrap] _unitFollowService НЕ НАЗНАЧЕН в инспекторе!");
                return;
            }
            _unitFollowService.Compose(_gameLoop, _unitService);
        }

        private void OnEnemyDiedForExp(EnemyDiedEvent e)
        {
            _expService.AddExp(e.ExpReward); 
        }

        private void ComposeEconomy()
        {
            int savedMoney = SaveService.GetMoney();
            int currentLevel = SaveService.GetLevel();

            bool isNewGame = !PlayerPrefs.HasKey("Save_Money");
            int actualMoney = isNewGame ? _startMoney : savedMoney;

            _wallet = new Wallet(_events, actualMoney);
            _upgrades = new PlayerUpgrades();
            _upgrades.Init(_unitUpgradeConf);
            _shopService = new ShopService(_wallet, _events);
            _rewardService = new MoneyRewardService(_events, _wallet, _upgrades);

            _upgrades.LoadBonuses(
                SaveService.GetDmgBonus(), 
                SaveService.GetFireRateBonus(),
                SaveService.GetCritChanceBonus(),
                SaveService.GetCritDamageBonus()
            );
            _upgrades.ApplyLevel(currentLevel, _unitUpgradeConf);

            _shopService.Register(new ShopItem(1, "Солдат", 100, 80,new SpawnUnitUpgrade(_unitService, _unitSpawnPoint)));
            _shopService.Register(new ShopItem(2, "Урон +10%", 60, 50,  new DamageUpgrade(_upgrades, 0.1f)));
            _shopService.Register(new ShopItem(3, "Скорострельность +15%", 180, 190, new FirerateUpgrade(_upgrades, 0.0004f)));
            // Шанс крита: +5% (0.05f) за покупку
            _shopService.Register(new ShopItem(4, "Шанс крита +5%", 150, 100, new CritChanceUpgrade(_upgrades, 0.05f)));
            
            // Крит урон: +25% (0.25f) за покупку
            _shopService.Register(new ShopItem(5, "Крит. урон +25%", 200, 150, new CritDamageUpgrade(_upgrades, 0.25f)));

            _shopUI.Compose(_events, _shopService, _wallet, _upgrades, _unitService);
        }

        private void ComposePlayer() => _player.Compose(new KeyboardPlayerInput(), _gameLoop);

        private void ComposeUnits()
        {
            var hitHandler = new UnitWeaponHitHandler(_entities, _events, _upgrades);

            // Передаем _events в UnitService, чтобы он прокинул его дальше в оружие
            _unitService.Compose(_events, _entities.Units, hitHandler, _upgrades, new HealthBarFactory(_events), _cameras);
            Unit mainUnit = _unitService.Spawn(_player.transform.position);
            if (mainUnit != null)
            {
                _player.SetControlledBody(mainUnit.Body);
                _cameraTarget = mainUnit.transform;
            }
        }

        private void LateUpdate()
        {
            if (_unitService == null || _player == null) return;

            Unit mainUnit = _unitService.MainUnit;
            
            if (mainUnit != null)
            {
                _player.SetControlledBody(mainUnit.Body);
            }
            else
            {
                _player.SetControlledBody(_player.GetComponent<Rigidbody>());
            }

            Transform target = mainUnit != null ? mainUnit.transform : _player.transform;
            if (_cameraTransform == null || target == null) return;

            Vector3 desiredPosition = target.position + _cameraOffset;
            
            _cameraTransform.position = Vector3.SmoothDamp(
                _cameraTransform.position, desiredPosition, ref _cameraFollowVelocity, _cameraSmoothTime);
        }

        private void ComposeTargeting() => _unitTargeting.Compose(_gameLoop, _entities);

        private void ComposeEnemies()
        {
            _enemyService.Compose(_events, _gameLoop, _entities, _cameras, new HealthBarFactory(_events));
            _enemyService.StartSpawning();
        }

        private void ComposeBuffs() =>
            _buffService.Compose(
                _events,
                _gameLoop,
                _entities,
                new SpawnUnitsEffect(_unitService),
                new RemoveUnitsEffect(_unitService));

        private void ComposeBlood()
        {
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

            _decalPool = new PrefabPool<BloodDecal>(
                _bloodDecalPrefab,
                onRelease: d => d.transform.localScale = Vector3.one);

            _bloodDecalSpawner.Compose(_entities, _decalPool, _events);
            
            Debug.Log("Спавнер крови успешно инициализирован!"); 
        }

        private void OnDestroy()
        {
            _unitService?.Dispose();
            _enemyService?.Dispose();
            _buffService?.Dispose();
            _player?.Dispose();
            _entities?.Clear();

            _decalPool = null;
            _feedbackService?.Dispose(); // Обязательно чистим подписки сервиса

            _events?.Unsubscribe<EnemyDiedEvent>(OnEnemyDiedForExp);
            _events?.Unsubscribe<GameOverEvent>(OnGameOver);
            _expService?.Dispose();
        }
    }
}