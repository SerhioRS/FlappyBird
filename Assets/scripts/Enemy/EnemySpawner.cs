using Game.Core;
using UnityEngine;

namespace Game.Enemy
{
    public sealed class EnemySpawner : MonoBehaviour
    {
        [SerializeField] private Enemy _enemyPrefab;
        [SerializeField] private float _interval = 2f;
        [SerializeField] private float _randomOffsetZ = 4f;

        private PrefabPool<Enemy> _pool;
        private Transform _target;
        private float _timer;

        private void Awake() => _pool = new PrefabPool<Enemy>(_enemyPrefab, transform);

        public void Init(Transform target) => _target = target;

        private void Spawn()
        {
            Vector3 pos = transform.position;
            pos.z += Random.Range(-_randomOffsetZ, _randomOffsetZ);

            Enemy enemy = _pool.Get();
            enemy.transform.position = pos;
            enemy.Init(_target);
            enemy.Died += OnEnemyDied;
        }

         private void Update()
        {
            _timer += Time.deltaTime;
            if (_timer < _interval) return;

            _timer = 0f;
            Spawn();
        }

        private void OnEnemyDied(Enemy enemy)
        {
            enemy.Died -= OnEnemyDied;
            _pool.Release(enemy);
        }
    }
}