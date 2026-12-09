using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Enemy
{
    public sealed class EnemySpawner : MonoBehaviour
    {
        [SerializeField] private Enemy _enemyPrefab;
        [SerializeField, Min(0.1f)] private float _interval = 1.5f;
        [SerializeField, Min(0f)] private float _randomOffsetZ = 4f;

        private readonly HashSet<Enemy> _activeEnemies = new();
        private PrefabPool<Enemy> _pool;
        private GameEvents _events;
        private Transform _target;
        private float _timer;
        private bool _subscribed;

        private void Awake() => _pool = new PrefabPool<Enemy>(_enemyPrefab, transform);

        public void Initialize(GameEvents events, Transform target)
        {
            Unsubscribe();
            _events = events;
            _target = target;
            Subscribe();
        }

        private void OnEnable() => Subscribe();

        private void OnDisable() => Unsubscribe();

        private void OnDestroy() => Unsubscribe();

        private void Subscribe()
        {
            if (_events == null || _subscribed) return;
            _subscribed = true;
            _events.GameStarted += OnGameStarted;
            _events.EnemyDied += OnEnemyDied;
        }

        private void Unsubscribe()
        {
            if (_events == null || !_subscribed) return;
            _subscribed = false;
            _events.GameStarted -= OnGameStarted;
            _events.EnemyDied -= OnEnemyDied;
        }

        private void Update()
        {
            if (_events == null || !_events.IsRunning) return;

            _timer += Time.deltaTime;
            if (_timer < _interval) return;

            _timer = 0f;
            Spawn();
        }

        private void OnGameStarted()
        {
            _timer = 0f;
            ReleaseAll();
        }

        private void Spawn()
        {
            if (_enemyPrefab == null) return;

            Vector3 position = transform.position;
            position.z += Random.Range(-_randomOffsetZ, _randomOffsetZ);

            Enemy enemy = _pool.Get();
            enemy.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 90f, 0f));
            enemy.Initialize(_events, _target);
            _activeEnemies.Add(enemy);
        }

        private void OnEnemyDied(Enemy enemy)
        {
            if (!_activeEnemies.Remove(enemy)) return;
            _pool.Release(enemy);
        }

        private void ReleaseAll()
        {
            foreach (Enemy enemy in _activeEnemies) _pool.Release(enemy);
            _activeEnemies.Clear();
        }
    }
}
