using Game.Configs;
using Game.Upgrades;
using UnityEngine;
using Game.Enemies;

namespace Game.Weapons
{
    public sealed class UnitWeapon : MonoBehaviour
    {
        private const int MaxHitsPerShot = 32;

        [SerializeField] private Transform _muzzle;
        [SerializeField] private WeaponConfig _config;
        
        [Header("Материалы эффектов")]
        [SerializeField] private Material _flashMaterial; 
        [SerializeField] private Material _bloodMaterial; 

        [Header("Звуки")]
        [SerializeField] private AudioClip _shootSound; 
        [SerializeField] private AudioClip _hitSound;   
        
        // Ползунки громкости (0 - тихо, 1 - максимум)
        [SerializeField, Range(0f, 1f)] private float _shootVolume = 0.3f; 
        [SerializeField, Range(0f, 1f)] private float _hitVolume = 0.5f;   

        private AudioSource _audioSource;
        private readonly RaycastHit[] _hits = new RaycastHit[MaxHitsPerShot];

        private IWeaponHitHandler _hitHandler;
        private PlayerUpgrades _upgrades;
        private float _timer;
        private bool _handlerWarningShown;
        
        private ParticleSystem _muzzleFlash;
        private ParticleSystem _impactEffect; 
        private ParticleSystem _bloodSplash;  

        private void Awake()
        {
            // Автоматически создаем или берем AudioSource
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
            }
            _audioSource.playOnAwake = false;
            _audioSource.spatialBlend = 1f; // 3D звук (слышно откуда стреляют)

            // Создаем визуальные эффекты
            _muzzleFlash = CreateEffect("Muzzle Flash", 0.18f, 15, new Vector3(0.05f, 0.05f, 0.05f),
                new Color(1f, 0.72f, 0.18f), new Color(1f, 0.18f, 0.025f), _flashMaterial);
                
            _impactEffect = CreateEffect("Bullet Impact", 0.28f, 8, new Vector3(0.04f, 0.04f, 0.04f),
                new Color(1f, 0.78f, 0.25f), new Color(1f, 0.28f, 0.06f), _flashMaterial);

            _bloodSplash = CreateBloodEffect("Blood Splash", 30, new Vector3(0.08f, 0.08f, 0.08f), _bloodMaterial);
                
            _muzzleFlash.transform.SetParent(transform, true);
            _impactEffect.transform.SetParent(transform, true);
            _bloodSplash.transform.SetParent(transform, true);
        }

        private static ParticleSystem CreateEffect(string effectName, float duration, int particleCount,
            Vector3 startSize, Color startColor, Color endColor, Material material)
        {
            var effectObject = new GameObject(effectName);
            var particles = effectObject.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            
            var main = particles.main;
            main.duration = duration;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.05f, 0.1f); 
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2f); 
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(startSize.x * 0.5f, startSize.x);
            main.startSizeY = new ParticleSystem.MinMaxCurve(startSize.y * 0.5f, startSize.y);
            main.startSizeZ = new ParticleSystem.MinMaxCurve(startSize.z * 0.5f, startSize.z);
            main.startColor = startColor;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = particleCount;
            main.gravityModifier = 0f; 
            main.stopAction = ParticleSystemStopAction.Disable;

            var emission = particles.emission;
            emission.enabled = false;
            
            var shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 15f; 
            shape.radius = 0.01f;

            var color = particles.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(startColor, endColor);

            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));

            var renderer = effectObject.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard; 
            renderer.sharedMaterial = material; 

            return particles;
        }

        private static ParticleSystem CreateBloodEffect(string effectName, int particleCount, Vector3 startSize, Material material)
        {
            var effectObject = new GameObject(effectName);
            var particles = effectObject.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            
            var main = particles.main;
            main.duration = 0.5f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f); 
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f); 
            
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(startSize.x * 0.5f, startSize.x);
            main.startSizeY = new ParticleSystem.MinMaxCurve(startSize.y * 0.5f, startSize.y);
            main.startSizeZ = new ParticleSystem.MinMaxCurve(startSize.z * 0.5f, startSize.z);
            
            main.startColor = Color.white; 
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = particleCount;
            main.gravityModifier = 2f; 
            main.stopAction = ParticleSystemStopAction.Disable;

            var emission = particles.emission;
            emission.enabled = false;
            
            var shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 45f; 
            shape.radius = 0.05f;

            var color = particles.colorOverLifetime;
            color.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) }
            );
            color.color = new ParticleSystem.MinMaxGradient(gradient);

            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.3f))); 

            var renderer = effectObject.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard; 
            renderer.sharedMaterial = material; 

            return particles;
        }

        public void Compose(IWeaponHitHandler hitHandler, PlayerUpgrades upgrades)
        {
            _upgrades = upgrades;
            _hitHandler = hitHandler;
            _handlerWarningShown = false;
        }

        private void Update()
        {
            if (_hitHandler == null || _config == null || _muzzle == null || _upgrades == null) return;

            _timer += Time.deltaTime;

            float multiplier = Mathf.Max(_upgrades.FireRateMultiplier, 0.01f);
            float actualDelay = Mathf.Max(_config.Interval - multiplier, 0.01f);

            if (_timer < actualDelay) return;

            _timer = 0f;
            Fire();
        }

        private void Fire()
        {
            Vector3 origin = _muzzle.position;
            Vector3 direction = _muzzle.forward;
            
            // Визуал и звук выстрела
            EmitEffect(_muzzleFlash, origin, direction, 15);
            PlayShootSound();

            int count = Physics.RaycastNonAlloc(
                origin, direction, _hits, _config.Range,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);

            if (count <= 0) return;

            SortByDistance(count);

            for (int i = 0; i < count; i++)
            {
                if (_hits[i].collider == null) continue;

                var hit = new WeaponHit(_config.Damage, direction, in _hits[i]);

                if (!_hitHandler.TryConsume(in hit)) continue;

                bool isEnemy = _hits[i].collider.GetComponentInParent<Enemy>() != null; 
                
                if (isEnemy)
                {
                    Vector3 spawnPos = _hits[i].point + _hits[i].normal * 0.1f;
                    EmitEffect(_bloodSplash, spawnPos, direction, 30);
                }
                else
                {
                    EmitEffect(_impactEffect, _hits[i].point, _hits[i].normal, 12);
                }

                if (_hitSound != null)
                {
                    // Используем _hitVolume для громкости попадания
                    AudioSource.PlayClipAtPoint(_hitSound, _hits[i].point, _hitVolume);
                }

                break; 
            }
        }

        private void PlayShootSound()
        {
            if (_audioSource != null && _shootSound != null)
            {
                // Небольшой рандом высоты тона, чтобы звуки отряда не сливались в кашу
                _audioSource.pitch = Random.Range(0.9f, 1.1f);
                
                // Используем _shootVolume для громкости выстрела
                _audioSource.PlayOneShot(_shootSound, _shootVolume);
            }
        }

        private static void EmitEffect(ParticleSystem effect, Vector3 position, Vector3 direction, int count)
        {
            if (effect == null) return;

            if (direction.sqrMagnitude < 0.0001f) direction = Vector3.up;
            
            effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            effect.transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
            
            effect.gameObject.SetActive(true);
            effect.Play(true);
            effect.Emit(count);
        }

        private void SortByDistance(int count)
        {
            for (int i = 1; i < count; i++)
            {
                RaycastHit current = _hits[i];
                int j = i - 1;
                while (j >= 0 && _hits[j].distance > current.distance)
                {
                    _hits[j + 1] = _hits[j];
                    j--;
                }
                _hits[j + 1] = current;
            }
        }
    }
}