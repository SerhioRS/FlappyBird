using Game.Core;
using UnityEngine;

namespace Game.Buffs
{
    public sealed class BuffSpawner : MonoBehaviour
    {
        [SerializeField] private BuffPickup _buffPrefab;
        [SerializeField] private float _intervalMin = 1f;
        [SerializeField] private float _intervalMax = 10f;
        [SerializeField] private float _spawnPointRangeZ = 2f;

        private PrefabPool<BuffPickup> _pool;
        private IBuffEffect _positiveEffect;
        private IBuffEffect _negativeEffect;
        private float _timer;
        private float _interval;

        private void Awake()
        {
            _pool = new PrefabPool<BuffPickup>(_buffPrefab, transform);
            _interval = _intervalMax;
        }

        public void Init(IBuffEffect positiveEffect, IBuffEffect negativeEffect)
        {
            _positiveEffect = positiveEffect;
            _negativeEffect = negativeEffect;
        }

        private void Update()
        {
            _timer += Time.deltaTime;
            if (_timer < _interval) return;

            _timer = 0f;
            _interval = Random.Range(_intervalMin, _intervalMax);
            Spawn();
        }

        private void Spawn()
        {
            Vector3 pos = transform.position;
            pos.z += Random.Range(-_spawnPointRangeZ, _spawnPointRangeZ);

            BuffPickup buff = _pool.Get();
            buff.transform.position = pos;
            buff.Init(_positiveEffect, _negativeEffect, OnBuffReleased);
        }

        private void OnBuffReleased(BuffPickup buff) => _pool.Release(buff);
    }
}