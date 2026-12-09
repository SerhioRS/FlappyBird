using Game.Buffs;
using Game.Core;
using Game.Enemy;
using Game.Gameplay;
using Game.Player;
using Game.Weapons;
using UnityEngine;

namespace Game.Bootstrap
{
    [DefaultExecutionOrder(-100)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [Header("Scene references")]
        [SerializeField] private Player _player;
        [SerializeField] private Controller _input;
        [SerializeField] private UnitService _unitService;
        [SerializeField] private EnemySpawner _enemySpawner;
        [SerializeField] private BuffSpawner _buffSpawner;

        [Header("Runtime services")]
        [SerializeField] private Bullet _bulletPrefab;
        [SerializeField] private GameObject _impactPrefab;
        [SerializeField, Min(1f)] private float _roundDuration = 90f;

        private GameEvents _events;
        private GameSession _session;
        private GameHud _hud;
        private DamageHandler _damageHandler;
        private ProjectileService _projectileService;
        private ImpactEffectService _impactEffectService;

        private void Awake()
        {
            _events = new GameEvents();

            _damageHandler = new DamageHandler(_events);
            _projectileService = new ProjectileService(_events, _bulletPrefab);
            _impactEffectService = new ImpactEffectService(_events, _impactPrefab);

            _session = gameObject.AddComponent<GameSession>();
            _session.Initialize(_events, _roundDuration);
            _hud = gameObject.AddComponent<GameHud>();
            _hud.Initialize(_events, _session.Snapshot);

            _player.Initialize(_events);
            _input.Initialize(_events);
            _unitService.Initialize(_events, _player.Transform);
            _enemySpawner.Initialize(_events, _player.Transform);
            _buffSpawner.Initialize(_events);
        }

        private void Start() => _events.RequestStart();

        private void OnDestroy()
        {
            _projectileService?.Dispose();
            _impactEffectService?.Dispose();
            _damageHandler?.Dispose();
        }
    }
}
