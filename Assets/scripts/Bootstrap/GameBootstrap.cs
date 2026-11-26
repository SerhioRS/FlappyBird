using Game.Buffs;
using Game.Enemy;
using Game.Player;
using UnityEngine;

namespace Game.Bootstrap
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        [Header("Scene refs")]
        [SerializeField] private Player.Player _player;
        [SerializeField] private UnitService _unitService;
        [SerializeField] private EnemySpawner _enemySpawner;
        [SerializeField] private BuffSpawner _buffSpawner;

        private void Start()
        {
            _player.Init(new KeyboardPlayerInput());
            _enemySpawner.Init(_player.transform);

            _buffSpawner.Init(
                positiveEffect: new SpawnUnitsEffect(_unitService),
                negativeEffect: new RemoveUnitsEffect(_unitService));
        }
    }
}