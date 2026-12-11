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
                if (_hitHandler.TryConsume(in hit)) break;
            }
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
