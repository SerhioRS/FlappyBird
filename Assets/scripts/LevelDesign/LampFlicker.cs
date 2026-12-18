using UnityEngine;

namespace Game.LevelDesign
{
    /// <summary>
    /// Небольшое мерцание лампы: плавное «дыхание» яркости плюс редкие резкие просадки.
    /// </summary>
    /// <remarks>
    /// Компонент добавляется генератором арены к части уличных фонарей и к маяку на башне. Он работает
    /// только с <see cref="Light.intensity"/> и не трогает цвет и диапазон. Если сцена собрана вручную,
    /// компонент можно повесить на любой объект со светом.
    /// </remarks>
    [RequireComponent(typeof(Light))]
    [DisallowMultipleComponent]
    public sealed class LampFlicker : MonoBehaviour
    {
        /// <summary>Глубина мерцания: 0 — ровный свет, 1 — полное затухание.</summary>
        [SerializeField, Range(0f, 1f)] private float _amount = 0.35f;

        /// <summary>Скорость плавного изменения яркости.</summary>
        [SerializeField, Min(0.01f)] private float _speed = 6f;

        /// <summary>Средний интервал между резкими просадками в секундах.</summary>
        [SerializeField, Min(0.1f)] private float _dropoutInterval = 4.5f;

        /// <summary>Длительность резкой просадки в секундах.</summary>
        [SerializeField, Min(0.01f)] private float _dropoutDuration = 0.14f;

        /// <summary>
        /// Базовая яркость. Отрицательное значение означает «взять интенсивность лампы на старте».
        /// </summary>
        [SerializeField] private float _baseIntensity = -1f;

        private Light _light;
        private float _phase;
        private float _timeSinceDropout;
        private float _dropoutTimer;

        /// <summary>Задаёт параметры из генератора уровня до первого кадра.</summary>
        public void Configure(float baseIntensity, float amount)
        {
            _baseIntensity = baseIntensity;
            _amount = Mathf.Clamp01(amount);
            CacheLight();
        }

        private void Awake()
        {
            CacheLight();
        }

        private void OnEnable()
        {
            CacheLight();

            if (_baseIntensity < 0f && _light != null) _baseIntensity = _light.intensity;
            _phase = Random.value * 100f;
            _timeSinceDropout = 0f;
            _dropoutTimer = 0f;
        }

        private void CacheLight()
        {
            if (_light == null) _light = GetComponent<Light>();
            if (_light == null) return;

            if (_baseIntensity < 0f) _baseIntensity = _light.intensity;
            _light.intensity = _baseIntensity;
        }

        private void Update()
        {
            if (_light == null) return;

            // Две несогласованные волны дают неровное, но не хаотичное «дыхание» старой лампы.
            float time = Time.time * _speed;
            float breathe = Mathf.PerlinNoise(time, _phase) * 0.6f
                            + Mathf.PerlinNoise(time * 2.3f, _phase + 17.3f) * 0.4f;

            float target = _baseIntensity * (1f - _amount * (1f - breathe));

            if (_dropoutTimer > 0f)
            {
                _dropoutTimer -= Time.deltaTime;
                target *= 0.15f;
            }
            else
            {
                _timeSinceDropout += Time.deltaTime;
                if (_timeSinceDropout >= _dropoutInterval)
                {
                    _timeSinceDropout = 0f;
                    _dropoutTimer = _dropoutDuration * Random.Range(0.6f, 1.6f);
                }
            }

            // Быстрое падение и более медленный возврат читаются как контакт, а не как плавное затемнение.
            float blend = target < _light.intensity ? 0.55f : 0.14f;
            _light.intensity = Mathf.Lerp(_light.intensity, target, blend);
        }
    }
}
