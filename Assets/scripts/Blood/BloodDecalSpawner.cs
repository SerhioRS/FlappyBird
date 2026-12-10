using Game.Core.Entities;
using Game.Core.Events;
using Game.Core.Pooling;
using Game.Enemies;
using Game.Events;
using Game.Units;
using Game.World;
using UnityEngine;

namespace Game.Blood
{
    /// <summary>
    /// Спавн декалей крови по событиям столкновения партиклов.
    /// Владелец объекта определяется реестром — без GetComponent в горячем пути.
    /// Декали выдаются пулом; время жизни возвращает их обратно (см. BloodDecal).
    /// </summary>
    public sealed class BloodDecalSpawner : MonoBehaviour
    {
        private const int MaxCollisionEvents = 16;
        private const float UpNormalThreshold = 0.7f;
        private const float SurfaceOffset = 0.01f;

        [SerializeField] private ParticleSystem _particleSystem;
        [SerializeField] private float _decalLifeTime = 10f;
        [SerializeField] private Vector2 _scaleRange = new(0.5f, 1.2f);

        private readonly ParticleCollisionEvent[] _collisionEvents =
            new ParticleCollisionEvent[MaxCollisionEvents];

        private EntityIndex _index;
        private PrefabPool<BloodDecal> _decalPool;

        private IEventBus _events;

        public void Compose(EntityIndex index, PrefabPool<BloodDecal> decalPool, IEventBus events)
        {
            _index = index;
            _decalPool = decalPool;
            _events = events;

             _events.Subscribe<EntityHitEvent>(OnEntityHit);
        }

        private void OnEntityHit(EntityHitEvent evt)
        {
            if (_particleSystem == null) return;

            _particleSystem.transform.SetPositionAndRotation(
                evt.Point, 
                Quaternion.LookRotation(evt.Normal)
            );

            _particleSystem.Emit(10); 
        }

         private void OnDisable()
        {
            if (_events != null)
                _events.Unsubscribe<EntityHitEvent>(OnEntityHit);
        }

       private void OnParticleCollision(GameObject other)
        {
            Debug.Log($"1. Коллизия с: {other.name}"); // Если этого нет - частицы не сталкиваются с полом!

            if (_particleSystem == null || other == null || _index == null || _decalPool == null) 
            {
                Debug.LogError($"2. Null! PS:{_particleSystem != null}, Other:{other != null}, Idx:{_index != null}, Pool:{_decalPool != null}");
                return;
            }

            if (_index.Enemies.TryGetOwner(other, out _) || _index.Units.TryGetOwner(other, out _)) 
            {
                Debug.Log("3. Попали в юнита/врага, игнорируем");
                return;
            }

            int count = _particleSystem.GetCollisionEvents(other, _collisionEvents);
            Debug.Log($"4. Количество событий: {count}");

            for (int i = 0; i < count; i++)
            {
                TrySpawnDecal(_collisionEvents[i]);
            }
        }

        private void TrySpawnDecal(in ParticleCollisionEvent collisionEvent)
        {
            Debug.Log($"5. Нормаль: {collisionEvent.normal.y}"); // Должно быть больше 0.7
            
            if (collisionEvent.normal.y < UpNormalThreshold) return;

            Vector3 position = collisionEvent.intersection + collisionEvent.normal * SurfaceOffset;
            Quaternion rotation =  Quaternion.LookRotation(collisionEvent.normal) 
                          * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            BloodDecal decal = _decalPool.Get();
            Debug.Log($"6. Декаль заспавнена в {position}"); 
            
            decal.transform.SetPositionAndRotation(position, rotation);
            float scale = Random.Range(_scaleRange.x, _scaleRange.y);
            decal.transform.localScale = new Vector3(scale, scale, 1f);
            decal.Init(_decalPool, _decalLifeTime);
        }
    }
}