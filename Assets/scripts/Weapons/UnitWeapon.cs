using Game.Configs;
using Game.Upgrades;
using UnityEngine;

namespace Game.Weapons
{
    /// <summary>
    /// Оружие юнита: единственная ответственность — стрелять по расписанию.
    /// Выстрел это hitscan-луч из _muzzle: один Physics.RaycastNonAlloc,
    /// без инстанцирования префабов, Rigidbody и пула снарядов.
    /// Правила попадания (свои/бонусы/враги, урон, импакт) — в <see cref="IWeaponHitHandler"/>.
    /// </summary>
    public sealed class UnitWeapon : MonoBehaviour
    {
        // Буфер под все коллайдеры на луче. RaycastNonAlloc не аллоцирует,
        // а одного выстрела хватает, чтобы пройти их от ближнего к дальнему.
        private const int MaxHitsPerShot = 32;

        [SerializeField] private Transform _muzzle;
        [SerializeField] private WeaponConfig _config;

        private readonly RaycastHit[] _hits = new RaycastHit[MaxHitsPerShot];

        private IWeaponHitHandler _hitHandler;
        private PlayerUpgrades _upgrades;
        private float _timer;
        private bool _handlerWarningShown;
        private ParticleSystem _muzzleFlash;
        private ParticleSystem _impactEffect;

        private void Awake()
        {
            _muzzleFlash = CreateEffect("Muzzle Flash", 0.18f, 24, new Vector3(0.14f, 0.14f, 0.35f),
                new Color(1f, 0.72f, 0.18f), new Color(1f, 0.18f, 0.025f));
            _impactEffect = CreateEffect("Bullet Impact", 0.28f, 16, new Vector3(0.1f, 0.1f, 0.18f),
                new Color(1f, 0.78f, 0.25f), new Color(1f, 0.28f, 0.06f));
            _muzzleFlash.transform.SetParent(transform, true);
            _impactEffect.transform.SetParent(transform, true);
        }

        private static ParticleSystem CreateEffect(string effectName, float duration, int particleCount,
            Vector3 startSize, Color startColor, Color endColor)
        {
            var effectObject = new GameObject(effectName);
            var particles = effectObject.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.duration = duration;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(duration * 0.55f, duration);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 5f);
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(startSize.x * 0.55f, startSize.x);
            main.startSizeY = new ParticleSystem.MinMaxCurve(startSize.y * 0.55f, startSize.y);
            main.startSizeZ = new ParticleSystem.MinMaxCurve(startSize.z * 0.55f, startSize.z);
            main.startColor = startColor;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = particleCount;
            main.gravityModifier = 0.15f;
            main.stopAction = ParticleSystemStopAction.Disable;

            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 24f;
            shape.radius = 0.025f;
            shape.arc = 360f;

            var color = particles.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(startColor, endColor);

            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f,
                new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));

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
            if (_hitHandler == null)
            {
                if (!_handlerWarningShown)
                {
                    _handlerWarningShown = true;
                    Debug.LogWarning($"[{name}] Не стреляет: _hitHandler == null", this);
                }

                return;
            }

            if (_config == null || _muzzle == null || _upgrades == null) return;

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
            EmitEffect(_muzzleFlash, origin, direction, 9);

            // Триггеры нужны, чтобы луч видел бонусы (BuffPickup) так же,
            // как их видел триггер-коллайдер пули. Ignore Raycast исключён стандартной маской.
            int count = Physics.RaycastNonAlloc(
                origin,
                direction,
                _hits,
                _config.Range,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide);

            if (count <= 0) return;

            // RaycastNonAlloc не гарантирует порядок: сортируем по дистанции,
            // чтобы сработал ближайший коллайдер — как первое столкновение пули.
            SortByDistance(count);

            for (int i = 0; i < count; i++)
            {
                if (_hits[i].collider == null) continue;

                var hit = new WeaponHit(_config.Damage, direction, in _hits[i]);

                // true = выстрел израсходован (пуля вернулась бы в пул), дальше луч не идёт.
                if (!_hitHandler.TryConsume(in hit)) continue;

                EmitEffect(_impactEffect, _hits[i].point, _hits[i].normal, 12);
                break;
            }
        }

        private static void EmitEffect(ParticleSystem effect, Vector3 position, Vector3 direction, int count)
        {
            if (effect == null) return;

            if (direction.sqrMagnitude < 0.0001f) direction = Vector3.up;
            effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            effect.transform.SetPositionAndRotation(position, Quaternion.FromToRotation(Vector3.up, direction));
            effect.gameObject.SetActive(true);
            effect.Play(true);
            effect.Emit(count);
        }

        /// <summary>
        /// Простая сортировка вставками: на луче обычно 1–3 цели, массив маленький.
        /// </summary>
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
