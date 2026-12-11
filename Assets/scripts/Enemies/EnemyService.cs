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
    /// Сервис врагов. Единственная точка создания и уничтожения врагов,
    /// владелец их поведения и расписания спавна.
    /// Узнаёт о смерти через событие, а не через прямые ссылки на пул.
    /// </summary>
    public sealed class EnemyService : MonoBehaviour
    {
        [SerializeField] private Enemy _enemyPrefab;
        [SerializeField, Min(0.1f)] private float _interval = 0.6f;
        [SerializeField, Min(0f)] private float _randomOffsetZ = 4f;
        [SerializeField] DiffficultyConfig _diffConf;
        private int _currentEnemyLevel = 1;

        private readonly List<EnemyChaseBehaviour> _behaviours = new();

        private EntityIndex _index;
        private PrefabPool<Enemy> _pool;
        private IEventBus _events;
        private IGameLoop _loop;
        private ICameraProvider _cameras;
        private IHealthBarFactory _healthBars;

        private float _timer;
        private bool _spawning;

        public event Action<Enemy> Spawned;

        public void Compose(IEventBus events, IGameLoop loop, EntityIndex index, ICameraProvider cameras, IHealthBarFactory healthBars)
        {
            Dispose();

            _events = events;
            _loop = loop;
            _index = index;
            _cameras = cameras;
            _healthBars = healthBars;

            _pool = new PrefabPool<Enemy>(_enemyPrefab, null, onRelease: OnEnemyReleased);

            _events.Subscribe<EnemyDiedEvent>(OnEnemyDied);
            _events.Subscribe<LevelUpEvent>(OnLevelUp);

            _loop.FixedUpdated += OnFixedTick;
            _loop.Updated += OnTick;
        }

        public void StartSpawning() => _spawning = true;

        public void StopSpawning() => _spawning = false;

        private void OnLevelUp(LevelUpEvent e)
        {
            _currentEnemyLevel =  Mathf.Max(1, e.NewLevel + UnityEngine.Random.Range(0, 4));
        }

        private void OnTick(float deltaTime)
        {
            if (!_spawning) return;

            _timer += deltaTime;
            if (_timer < _interval) return;

            _timer = 0f;
            Spawn();
        }

        private void OnFixedTick(float _)
        {
            for (int i = 0; i < _behaviours.Count; i++)
            {
                _behaviours[i].Tick();
            }
        }

        private void Spawn()
        {
            if (_pool == null || _enemyPrefab == null) return;

            Vector3 position = transform.position;
            position.z += UnityEngine.Random.Range(-_randomOffsetZ, _randomOffsetZ);

            Enemy enemy = _pool.Get();
            enemy.MoveTo(position);

            float hpMult = _diffConf != null ? _diffConf.GetHealthMultiplier(_currentEnemyLevel) : 1f;
            float dmgMult = _diffConf != null ? _diffConf.GetDamageMultiplier(_currentEnemyLevel) : 1f;
            float spdMult = _diffConf != null ? _diffConf.GetSpeedMultiplier(_currentEnemyLevel) : 1f;

            float rewardMult = _diffConf != null ? _diffConf.GetRewardMultiplier(_currentEnemyLevel) : 1f;

            enemy.Compose(_events, _cameras, _index.Units, hpMult, dmgMult, spdMult, rewardMult);
            enemy.AttachHealthBar(_healthBars);

            _index.Enemies.Add(enemy);
            _behaviours.Add(new EnemyChaseBehaviour(enemy, _index.Units, _enemyPrefab.Config.PlayerFindRadius));

            Spawned?.Invoke(enemy);
        }

        private void OnEnemyDied(EnemyDiedEvent died)
        {
            Enemy enemy = died.Enemy;
            if (enemy == null) return;

            RemoveBehaviour(enemy);
            _index.Enemies.Remove(enemy);
            _pool.Release(enemy);
        }

        private void OnEnemyReleased(Enemy enemy)
        {
            if (enemy != null) enemy.DetachHealthBar();
        }

        private void RemoveBehaviour(Enemy enemy)
        {
            for (int i = _behaviours.Count - 1; i >= 0; i--)
            {
                if (_behaviours[i].Enemy != enemy) continue;

                _behaviours.RemoveAt(i);
                return;
            }
        }

        public void Dispose()
        {
            _events?.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
             _events?.Unsubscribe<LevelUpEvent>(OnLevelUp);

            if (_loop != null)
            {
                _loop.FixedUpdated -= OnFixedTick;
                _loop.Updated -= OnTick;
            }

            _behaviours.Clear();
            _index?.Enemies.Clear();
            _events = null;
            _loop = null;
            _spawning = false;
        }

        private void OnDestroy() => Dispose();
    }
}
