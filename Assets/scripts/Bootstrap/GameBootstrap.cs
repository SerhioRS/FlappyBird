using Game.Blood;
using Game.Buffs;
using Game.Core.Entities;
using Game.Core.Events;
using Game.Core.Loop;
using Game.Core.Pooling;
using Game.Enemies;
using Game.Player;
using Game.UI.HealthBar;
using Game.Units;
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
        [Header("Инфраструктура")]
        [SerializeField] private GameLoop _gameLoop;

        [Header("Геймплей")]
        [SerializeField] private Player.Player _player;
        [SerializeField] private UnitService _unitService;
        [SerializeField] private EnemyService _enemyService;
        [SerializeField] private BuffService _buffService;
        [SerializeField] private UnitTargetingService _unitTargeting;

        [Header("Кровь")]
        [SerializeField] private BloodDecalSpawner _bloodDecalSpawner;
        [SerializeField] private BloodDecal _bloodDecalPrefab;
        


        private EntityIndex _entities;
        private IEventBus _events;
        private ICameraProvider _cameras;
        private PrefabPool<BloodDecal> _decalPool;

        private void Awake()
        {
            _entities = new EntityIndex();
            _events = new EventBus();
            _cameras = new CameraProvider();

            ComposePlayer();
            ComposeUnits();
            ComposeTargeting();
            ComposeEnemies();
            ComposeBuffs();
            ComposeBlood();
        }

        private void ComposePlayer() => _player.Compose(new KeyboardPlayerInput(), _gameLoop);

        private void ComposeUnits()
        {
            var hitHandler = new UnitWeaponHitHandler(_entities, _events);

            _unitService.Compose(_events, _entities.Units, _player.Movement, hitHandler);
            _unitService.Spawn(_player.transform.position);
        }

        private void ComposeTargeting() => _unitTargeting.Compose(_gameLoop, _entities);

        private void ComposeEnemies()
        {
            _enemyService.Compose(_events, _gameLoop, _entities, _cameras, new HealthBarFactory());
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
        
        Debug.Log("Спавнер крови успешно инициализирован!"); // Проверка
    }

        private void OnDestroy()
        {
            _unitService?.Dispose();
            _enemyService?.Dispose();
            _buffService?.Dispose();
            _player?.Dispose();
            _entities?.Clear();

             _decalPool = null;
        }
    }
}
