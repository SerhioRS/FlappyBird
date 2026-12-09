using Game.Core;
using Game.Units;
using UnityEngine;

namespace Game.Buffs
{
    [RequireComponent(typeof(Collider))]
    public sealed class BuffPickup : MonoBehaviour
    {
        [SerializeField] private BuffConfig _config;

        private GameEvents _events;
        private int _score;
        private float _timer;
        private bool _active;
        private bool _subscribed;

        public void Initialize(GameEvents events)
        {
            Unsubscribe();
            _events = events;
            _events.BuffHitRequested += OnBuffHitRequested;
            _subscribed = true;

            _score = Random.Range(_config.MinScore, _config.MaxScore + 1);
            _timer = 0f;
            _active = true;
        }

        private void Update()
        {
            if (!_active || _events == null || !_events.IsRunning) return;

            _timer += Time.deltaTime;
            if (_timer >= _config.Lifetime)
            {
                Return();
                return;
            }

            transform.position += Vector3.right * _config.MoveSpeed * Time.deltaTime;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_active || _events == null || !_events.IsRunning) return;
            if (!other.TryGetComponentInParent<Unit>(out Unit unit) || !unit.IsAlive) return;

            Collect();
        }

        private void OnBuffHitRequested(BuffHitRequest request)
        {
            if (!_active || request.Pickup != this) return;
            _score += _config.ScorePerHit;
        }

        private void Collect()
        {
            int score = _score;
            Vector3 position = transform.position;
            Deactivate();
            _events.RequestArmyChange(score, position);
            _events.PublishBuffReleased(this);
        }

        private void Return()
        {
            Deactivate();
            _events.PublishBuffReleased(this);
        }

        private void Deactivate() => _active = false;

        private void OnDisable() => Unsubscribe();

        private void OnDestroy() => Unsubscribe();

        private void Unsubscribe()
        {
            if (_events == null || !_subscribed) return;
            _subscribed = false;
            _events.BuffHitRequested -= OnBuffHitRequested;
        }
    }
}
