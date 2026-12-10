using Game.Core.Entities;
using Game.Core.Events;
using Game.Core.Loop;
using Game.Core.Pooling;
using Game.Events;
using Game.Units;
using Game.World;
using UnityEngine;

namespace Game.Buffs
{
    /// <summary>
    /// Сервис бонусов: спавнит их по расписанию, владеет пулом
    /// и применяет выбранную стратегию эффекта на <see cref="BuffCollectedEvent"/>.
    /// </summary>
    public sealed class BuffService : MonoBehaviour
    {
        [SerializeField] private BuffPickup _buffPrefab;
        [SerializeField, Min(0f)] private float _intervalMin = 1f;
        [SerializeField, Min(0.1f)] private float _intervalMax = 10f;
        [SerializeField, Min(0f)] private float _spawnPointRangeZ = 2f;

        private EntityRegistry<BuffPickup> _registry;
        private EntityRegistry<Unit> _units;
        private PrefabPool<BuffPickup> _pool;
        private IEventBus _events;
        private IGameLoop _loop;

        private IBuffEffect _positiveEffect;
        private IBuffEffect _negativeEffect;

        private float _timer;
        private float _interval;

        public void Compose(
            IEventBus events,
            IGameLoop loop,
            EntityIndex index,
            IBuffEffect positiveEffect,
            IBuffEffect negativeEffect
            )
        {
            Dispose();

            _events = events;
            _loop = loop;
            _units = index.Units;
            _registry = index.Buffs;

            _positiveEffect = positiveEffect;
            _negativeEffect = negativeEffect;

            _pool = new PrefabPool<BuffPickup>(_buffPrefab ,transform);
            _interval = _intervalMax;

            _events.Subscribe<BuffCollectedEvent>(OnBuffCollected);
            _loop.Updated += OnTick;
        }

        private void OnTick(float deltaTime)
        {
            _timer += deltaTime;
            if (_timer < _interval) return;

            _timer = 0f;
            _interval = Random.Range(_intervalMin, _intervalMax);
            Spawn();
        }

        private void Spawn()
        {
            if (_pool == null || _buffPrefab == null) return;

            Vector3 position = transform.position;
            position.z += Random.Range(-_spawnPointRangeZ, _spawnPointRangeZ);

            BuffPickup pickup = _pool.Get();
            pickup.transform.position = position;
            pickup.Compose(_events, _units, OnPickupReleased);

            _registry.Add(pickup);
        }

        private void OnBuffCollected(BuffCollectedEvent collected)
        {
            if (collected.Score > 0) _positiveEffect?.Apply(collected.Score, collected.Position);
            else if (collected.Score < 0) _negativeEffect?.Apply(collected.Score, collected.Position);
        }

        private void OnPickupReleased(BuffPickup pickup) {_registry.Remove(pickup); _pool.Release(pickup);}

        public void Dispose()
        {
            _events?.Unsubscribe<BuffCollectedEvent>(OnBuffCollected);
            if (_loop != null) _loop.Updated -= OnTick;

            if (_registry != null && _pool != null)
            {
                // Возвращаем все летающие бонусы обратно в пул, чтобы они скрылись
                for (int i = _registry.Items.Count - 1; i >= 0; i--)
                {
                    _pool.Release(_registry.Items[i]);
                }
            }

            _registry?.Clear();
            _events = null;
            _loop = null;
        }

        private void OnDestroy() => Dispose();
    }
}
