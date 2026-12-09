using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Buffs
{
    public sealed class BuffSpawner : MonoBehaviour
    {
        [SerializeField] private BuffPickup _buffPrefab;
        [SerializeField, Min(0.1f)] private float _intervalMin = 1f;
        [SerializeField, Min(0.1f)] private float _intervalMax = 8f;
        [SerializeField, Min(0f)] private float _spawnPointRangeZ = 2f;

        private readonly HashSet<BuffPickup> _activeBuffs = new();
        private PrefabPool<BuffPickup> _pool;
        private GameEvents _events;
        private float _timer;
        private float _interval;
        private bool _subscribed;

        private void Awake()
        {
            _pool = new PrefabPool<BuffPickup>(_buffPrefab, transform);
            _interval = _intervalMax;
        }

        public void Initialize(GameEvents events)
        {
            Unsubscribe();
            _events = events;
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
            _events.BuffReleased += OnBuffReleased;
        }

        private void Unsubscribe()
        {
            if (_events == null || !_subscribed) return;
            _subscribed = false;
            _events.GameStarted -= OnGameStarted;
            _events.BuffReleased -= OnBuffReleased;
        }

        private void Update()
        {
            if (_events == null || !_events.IsRunning) return;

            _timer += Time.deltaTime;
            if (_timer < _interval) return;

            _timer = 0f;
            _interval = Random.Range(_intervalMin, _intervalMax);
            Spawn();
        }

        private void OnGameStarted()
        {
            _timer = 0f;
            _interval = Random.Range(_intervalMin, _intervalMax);
            ReleaseAll();
        }

        private void Spawn()
        {
            if (_buffPrefab == null) return;

            Vector3 position = transform.position;
            position.z += Random.Range(-_spawnPointRangeZ, _spawnPointRangeZ);

            BuffPickup buff = _pool.Get();
            buff.transform.position = position;
            buff.Initialize(_events);
            _activeBuffs.Add(buff);
        }

        private void OnBuffReleased(BuffPickup buff)
        {
            if (!_activeBuffs.Remove(buff)) return;
            _pool.Release(buff);
        }

        private void ReleaseAll()
        {
            foreach (BuffPickup buff in _activeBuffs) _pool.Release(buff);
            _activeBuffs.Clear();
        }
    }
}
