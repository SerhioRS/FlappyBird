using Game.Core.Events;
using Game.Events;
using UnityEngine;

namespace Game.Weapons
{
    public sealed class CombatFeedbackService
    {
        private readonly IEventBus _events;
        
        private readonly ParticleSystem _muzzleFlash;
        private readonly ParticleSystem _impactEffect; 
        private readonly ParticleSystem _bloodSplash;
        private readonly AudioSource _audioSource;
        
        private readonly AudioClip _shootSound;
        private readonly AudioClip _hitSound;
        private readonly float _shootVolume;
        private readonly float _hitVolume;

        public CombatFeedbackService(
            IEventBus events, Transform parent, 
            Material flashMaterial, Material bloodMaterial, 
            AudioClip shootSound, AudioClip hitSound, 
            float shootVolume, float hitVolume)
        {
            _events = events;
            _shootSound = shootSound;
            _hitSound = hitSound;
            _shootVolume = shootVolume;
            _hitVolume = hitVolume;

            // Создаем AudioSource один раз
            var audioObj = new GameObject("WeaponAudio");
            audioObj.transform.SetParent(parent);
            _audioSource = audioObj.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.spatialBlend = 1f;

            // Создаем эффекты
            _muzzleFlash = CreateEffect("Muzzle Flash", 0.18f, 15, new Vector3(0.05f, 0.05f, 0.05f),
                new Color(1f, 0.72f, 0.18f), new Color(1f, 0.18f, 0.025f), flashMaterial, parent);
                
            _impactEffect = CreateEffect("Bullet Impact", 0.28f, 8, new Vector3(0.04f, 0.04f, 0.04f),
                new Color(1f, 0.78f, 0.25f), new Color(1f, 0.28f, 0.06f), flashMaterial, parent);

            _bloodSplash = CreateBloodEffect("Blood Splash", 30, new Vector3(0.08f, 0.08f, 0.08f), bloodMaterial, parent);

            // Подписываемся на события
            _events.Subscribe<WeaponFiredEvent>(OnWeaponFired);
            _events.Subscribe<EntityHitEvent>(OnEntityHit);
        }

        public void Dispose()
        {
            _events.Unsubscribe<WeaponFiredEvent>(OnWeaponFired);
            _events.Unsubscribe<EntityHitEvent>(OnEntityHit);
        }

        private void OnWeaponFired(WeaponFiredEvent e)
        {
            EmitEffect(_muzzleFlash, e.Point, e.Direction, 15);
            
            if (_shootSound != null)
            {
                _audioSource.pitch = Random.Range(0.9f, 1.1f);
                _audioSource.PlayOneShot(_shootSound, _shootVolume);
            }
        }

        private void OnEntityHit(EntityHitEvent e)
        {
            if (e.IsEnemy)
            {
                Vector3 spawnPos = e.Point + e.Normal * 0.1f;
                EmitEffect(_bloodSplash, spawnPos, e.Normal, 30);
            }
            else
            {
                EmitEffect(_impactEffect, e.Point, e.Normal, 12);
            }

            if (_hitSound != null)
            {
                AudioSource.PlayClipAtPoint(_hitSound, e.Point, _hitVolume);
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

        // Методы CreateEffect и CreateBloodEffect (скопируй их сюда из UnitWeapon, они не меняются)
        // Единственное, что нужно добавить — параметр Transform parent, чтобы не засорять иерархию.
        private static ParticleSystem CreateEffect(string effectName, float duration, int particleCount,
            Vector3 startSize, Color startColor, Color endColor, Material material, Transform parent)
        {
            var effectObject = new GameObject(effectName);
            effectObject.transform.SetParent(parent);
            var particles = effectObject.AddComponent<ParticleSystem>();
            // ... (остальной код настройки ParticleSystem из твоего UnitWeapon)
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

        private static ParticleSystem CreateBloodEffect(string effectName, int particleCount, Vector3 startSize, Material material, Transform parent)
        {
            var effectObject = new GameObject(effectName);
            effectObject.transform.SetParent(parent);
            var particles = effectObject.AddComponent<ParticleSystem>();
            // ... (остальной код настройки крови из твоего UnitWeapon)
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
    }
}