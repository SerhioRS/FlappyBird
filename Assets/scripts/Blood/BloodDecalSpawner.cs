using Game.Core.Entities;
using Game.Enemies;
using Game.Units;
using Game.World;
using UnityEngine;

namespace Game.Blood
{
    /// <summary>
    /// Спавн декалей крови по событиям столкновения партиклов.
    /// Кому принадлежит объект, определяется реестром — без GetComponent в рантайме.
    /// Префаб создаётся в рантайме (снарядом), поэтому зависимости берутся из
    /// <see cref="GameContext"/>, а точечный <see cref="Compose"/> позволяет переопределить их.
    /// </summary>
    public sealed class BloodDecalSpawner : MonoBehaviour
    {
        private const int MaxCollisionEvents = 16;
        private const float UpNormalThreshold = 0.7f;
        private const float SurfaceOffset = 0.01f;

        [SerializeField] private GameObject _bloodDecalPrefab;
        [SerializeField] private float _decalLifeTime = 10f;
        [SerializeField] private Vector2 _scaleRange = new(0.5f, 1.2f);
        [SerializeField] private ParticleSystem _particleSystem;

        private readonly ParticleCollisionEvent[] _collisionEvents = new ParticleCollisionEvent[MaxCollisionEvents];

        private EntityRegistry<Enemy> _enemies;
        private EntityRegistry<Unit> _units;

        /// <summary>
        /// Внедряет реестры явно. Если не вызывался (объект создан эффектом),
        /// зависимости берутся из <see cref="GameContext"/>.
        /// </summary>
        public void Compose(EntityIndex index)
        {
            if (index == null) return;

            _enemies = index.Enemies;
            _units = index.Units;
        }

        private bool TryResolveRegistries()
        {
            if (_enemies != null && _units != null) return true;

            EntityIndex index = GameContext.Entities;
            if (index == null) return false;

            _enemies = index.Enemies;
            _units = index.Units;
            return true;
        }

        private void OnParticleCollision(GameObject other)
        {
            if (_bloodDecalPrefab == null || _particleSystem == null || other == null) return;
            if (!TryResolveRegistries()) return;

            if (_enemies.TryGetOwner(other, out _) || _units.TryGetOwner(other, out _)) return;

            int count = _particleSystem.GetCollisionEvents(other, _collisionEvents);

            for (int i = 0; i < count; i++)
            {
                TrySpawnDecal(_collisionEvents[i]);
            }
        }

        private void TrySpawnDecal(ParticleCollisionEvent collisionEvent)
        {
            if (Vector3.Dot(collisionEvent.normal, Vector3.up) < UpNormalThreshold) return;

            Vector3 spawnPosition = collisionEvent.intersection + collisionEvent.normal * SurfaceOffset;
            Quaternion rotation = Quaternion.LookRotation(collisionEvent.normal)
                                  * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            GameObject decal = Instantiate(_bloodDecalPrefab, spawnPosition, rotation);

            float scale = Random.Range(_scaleRange.x, _scaleRange.y);
            decal.transform.localScale = new Vector3(scale, scale, 1f);

            Destroy(decal, _decalLifeTime);
        }

        private void OnDisable()
        {
            _enemies = null;
            _units = null;
        }
    }
}
