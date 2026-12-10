using System;
using Game.Configs;
using Game.Core.Entities;
using Game.Core.Events;
using Game.Events;
using Game.Units;
using UnityEngine;

namespace Game.Buffs
{
    /// <summary>
    /// Бонус  в мире. Единственная ответственность: двигаться, жить ограниченное время
    /// и сообщить событием о подборе. Что делать с бонусом — решает сервис.
    /// Владелец коллайдера определяется по реестру, без GetComponent в рантайме.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class BuffPickup : MonoBehaviour
    {
        [SerializeField] private BuffConfig _config;

        private IEventBus _events;
        private EntityRegistry<Unit> _units;
        private Action<BuffPickup> _release;

        private int _score;
        private float _timer;
        private bool _active;

        public int Score => _score;

        public void Compose(IEventBus events, EntityRegistry<Unit> units, Action<BuffPickup> release)
        {
            _events = events;
            _units = units;
            _release = release;

            _score = UnityEngine.Random.Range(_config.MinScore, _config.MaxScore + 1);
            _timer = 0f;
            _active = true;
        }

        /// <summary>
        /// Попадание снарядом меняет «заряд» бонуса.
        /// </summary>
        public void OnShot() => _score += _config.ScorePerHit;

        private void Update()
        {
            if (!_active) return;

            _timer += Time.deltaTime;
            if (_timer >= _config.Lifetime)
            {
                Deactivate();
                return;
            }

            transform.position += Vector3.right * (_config.MoveSpeed * Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_active) return;
            if (_units == null || !_units.TryGetOwner(other.gameObject, out _)) return;

            _events?.Publish(new BuffCollectedEvent(_score, transform.position));
            Deactivate();
        }

       private void Deactivate()
        {
            if (!_active) return;

            _active = false;

            if (_release == null)
            {
                Debug.LogError("[Buff] _release == null — объект не скроется!", this);
                return;
            }

            Debug.Log($"[Buff] calling _release for {name}", this);
            _release.Invoke(this);
            Debug.Log($"[Buff] after _release: activeSelf = {gameObject.activeSelf}", this);
        }
    }
}
