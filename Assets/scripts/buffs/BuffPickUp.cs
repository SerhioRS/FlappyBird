using System;
using Game.Configs;
using Game.Units;
using Game.Weapons;
using UnityEngine;

namespace Game.Buffs
{
    [RequireComponent(typeof(Collider))]
    public sealed class BuffPickup : MonoBehaviour
    {
        [SerializeField] private BuffConfig _config;

        private int _score;
        private float _timer;
        private bool _active;
        private IBuffEffect _positiveEffect;
        private IBuffEffect _negativeEffect;
        private Action<BuffPickup> _release;

        public void Init(IBuffEffect positiveEffect, IBuffEffect negativeEffect, Action<BuffPickup> release)
        {
            _score = UnityEngine.Random.Range(_config.MinScore, _config.MaxScore + 1);
            _positiveEffect = positiveEffect;
            _negativeEffect = negativeEffect;
            _release = release;
            _timer = 0f;
            _active = true;
        }

        private void Update()
        {
            if (!_active) return;

            _timer += Time.deltaTime;
            if (_timer >= _config.Lifetime) { Return(); return; }

            transform.position += Vector3.right * _config.MoveSpeed * Time.deltaTime;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_active) return;

            if (other.TryGetComponent<Bullet>(out var bullet))
            {
                bullet.Return();
                _score += _config.ScorePerHit;
                return;
            }

            if (other.TryGetComponent<Unit>(out var unit))
            {
                Apply(unit);
                Return();
            }
        }

        private void Apply(Unit unit)
        {
            if (_score > 0) _positiveEffect?.Apply(_score, unit.transform.position);
            else if (_score < 0) _negativeEffect?.Apply(_score, unit.transform.position);
        }

        private void Return()
        {
            if (!_active) return;
            _active = false;
            _release?.Invoke(this);
        }
    }
}