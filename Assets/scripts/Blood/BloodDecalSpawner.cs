using UnityEngine;
using Game.Enemy;
using Game.Units;

namespace Game.Blood
{
    public sealed class BloodDecalSpawner : MonoBehaviour 
    {
        [SerializeField] private GameObject _bloodDecalPrefab;
        [SerializeField] private float _decalLifeTime = 10f;
        
        [Header("Random Size")]
        [SerializeField] private float _minScale = 0.5f; // Минимальный размер пятна
        [SerializeField] private float _maxScale = 1.2f; // Максимальный размер пятна

        private ParticleSystem _particleSystem;
        private ParticleCollisionEvent[] collisionEvents = new ParticleCollisionEvent[16];

        private void Awake() 
        {
            _particleSystem = GetComponent<ParticleSystem>();    
        }

       private void OnParticleCollision(GameObject other) 
        {

            if (_bloodDecalPrefab == null ||other.GetComponent<Enemy.Enemy>() || other.GetComponent<Unit>())  return;

            int numCollisionEvents = _particleSystem.GetCollisionEvents(other, collisionEvents);

            for (int i = 0; i < numCollisionEvents; i++)
            {
                ParticleCollisionEvent collisionEvent = collisionEvents[i];
                
                if (Vector3.Dot(collisionEvent.normal, Vector3.up) < 0.7f) 
                    continue; 

                Vector3 spawnPos = collisionEvent.intersection + (collisionEvent.normal * 0.01f);

                Quaternion finalRotation = Quaternion.LookRotation(collisionEvent.normal) 
                                        * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

                GameObject decal = Instantiate(_bloodDecalPrefab, spawnPos, finalRotation);

                float randomScale = Random.Range(_minScale, _maxScale);
                decal.transform.localScale = new Vector3(randomScale, randomScale, 1f);

                Destroy(decal, _decalLifeTime);
            }
        }
    }
}