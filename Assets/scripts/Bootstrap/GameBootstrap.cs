using Game.Blood;
using Game.Buffs;
using Game.Core.Entities;
using Game.Core.Events;
using Game.Core.Loop;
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

        [Header("Опционально")]
        [SerializeField] private BloodDecalSpawner _bloodDecalSpawner;

        private EntityIndex _entities;
        private IEventBus _events;
        private ICameraProvider _cameras;

        private void Start()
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
            var hitHandler = new UnitWeaponHitHandler(_entities);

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

        private void ComposeBlood() => _bloodDecalSpawner?.Compose(_entities);

        private void OnDestroy()
        {
            _unitService?.Dispose();
            _enemyService?.Dispose();
            _buffService?.Dispose();
            _player?.Dispose();
            _entities?.Clear();
        }
    }
}
