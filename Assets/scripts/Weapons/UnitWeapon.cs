using Game.Configs;
using Game.Core.Events;
using Game.Events;
using Game.Upgrades;
using Game.Units;
using UnityEngine;

namespace Game.Weapons
{
    /// <summary>
    /// Автоматический компонент бойца. При разрешении от системы наведения отсчитывает время, делает
    /// мгновенный запрос к физике и обходит его результаты до первого принятого пересечения.
    /// </summary>
    /// <remarks>
    /// Выбор цели не подменяет проверку попадания. Запрос идёт по фактическому направлению <c>_muzzle</c>, а
    /// тип объекта и последствия удара определяет <see cref="IWeaponHitHandler"/>. Визуальные эффекты и звук
    /// вынесены в <see cref="CombatFeedbackService"/>: оружие публикует только геометрию выстрела.
    /// </remarks>
    public sealed class UnitWeapon : MonoBehaviour
    {
        /// <summary>
        /// Ёмкость буфера одного запроса. При заполнении сортируется только попавшая в буфер часть
        /// пересечений.
        /// </summary>
        private const int MaxHitsPerShot = 32;

        /// <summary>Трансформ, чьи мировая позиция и <c>forward</c> задают начало и направление луча.</summary>
        [SerializeField] private Transform _muzzle;

        /// <summary>Базовый интервал, урон и длина запроса для этого префаба.</summary>
        [SerializeField] private WeaponConfig _config;

        /// <summary>Владелец, чей флаг <c>HasTarget</c> приостанавливает или разрешает таймер.</summary>
        private Unit _unit;

        /// <summary>
        /// Общий для последовательных запросов массив; действительны только первые <c>count</c> результатов.
        /// </summary>
        private readonly RaycastHit[] _hits = new RaycastHit[MaxHitsPerShot];

        /// <summary>Правила прохождения сквозь своих, изменения заряда бонуса и реакции на другие объекты.</summary>
        private IWeaponHitHandler _hitHandler;
        /// <summary>
        /// Актуальные коэффициенты отряда. Изменение скорострельности читается при каждом разрешённом
        /// обновлении.
        /// </summary>
        private PlayerUpgrades _upgrades;
        /// <summary>Шина, на которую публикуется геометрия выстрела для общего сервиса эффектов.</summary>
        private IEventBus _events;
        /// <summary>Игровые секунды, накопленные при наличии цели. При её потере значение не сбрасывается.</summary>
        private float _timer;

        /// <summary>Один раз находит владельца бойца. Эффекты и источник звука этому компоненту больше не нужны.</summary>
        private void Awake() => _unit = GetComponentInParent<Unit>();

        /// <summary>
        /// Назначает правила попаданий, источник улучшений и шину событий при выдаче бойца. Уже накопленное
        /// время не обнуляется.
        /// </summary>
        /// <param name="events">Шина для сообщения о выстреле и его конечной точке.</param>
        /// <param name="hitHandler">Обработчик, принимающий решение по каждому коллайдеру.</param>
        /// <param name="upgrades">Общая модель, из которой читается коэффициент скорострельности.</param>
        public void Compose(IEventBus events, IWeaponHitHandler hitHandler, PlayerUpgrades upgrades)
        {
            _events = events;
            _upgrades = upgrades;
            _hitHandler = hitHandler;
        }

        /// <summary>
        /// Пока разрешена стрельба, накапливает игровое время, пересчитывает фактическую задержку и выполняет
        /// не более одного выстрела за кадр.
        /// </summary>
        private void Update()
        {
            if (_hitHandler == null || _config == null || _muzzle == null) return;

            // Здесь коэффициент вычитается из интервала, а не делит его. Например, при Interval = 1,3 и
            // множителе 1 итоговая задержка равна 0,3 с. Оба ограничения снизу равны 0,01.
            float fireRateMultiplier = _unit != null
                ? _unit.FireRateMultiplier
                : (_upgrades != null ? _upgrades.FireRateMultiplier : 1f);
            float multiplier = Mathf.Max(fireRateMultiplier, 0.01f);
            float actualDelay = Mathf.Max(_config.Interval - multiplier, 0.01f);

            // Управляемый боец стреляет только по удержанию кнопки мыши в сторону курсора. Таймер при этом
            // копится до готовности, чтобы первое нажатие срабатывало без дополнительной задержки.
            if (_unit != null && _unit.IsPlayerControlled)
            {
                _timer = Mathf.Min(_timer + Time.deltaTime, actualDelay);
                if (!_unit.FireRequested) return;
                if (_timer < actualDelay) return;

                _timer = 0f;
                Fire();
                return;
            }

            // Ведомый стреляет автоматически, пока система наведения подтверждает наличие цели.
            if (_unit != null && !_unit.HasTarget) return;

            _timer += Time.deltaTime;
            if (_timer < actualDelay) return;

            // Обнуляем счётчик, а не вычитаем задержку. При длинном кадре пропущенные интервалы не
            // превращаются в несколько выстрелов подряд.
            _timer = 0f;
            Fire();
        }

        /// <summary>
        /// Запрашивает пересечения по направлению модели, передаёт их обработчику от ближнего к дальнему и
        /// публикует событие выстрела с найденной конечной точкой.
        /// </summary>
        /// <remarks>
        /// Промах не отменяет выстрел: трассер в этом случае доходит до конца дистанции оружия. Принятое
        /// пересечение завершает обход независимо от того, произошла потеря HP, зарядился бонус или встретилось
        /// препятствие.
        /// </remarks>
        private void Fire()
        {
            // HasTarget только разрешил выстрел: координаты выбранного врага сюда не передаются. Из-за
            // незавершённого поворота луч может пройти мимо него.
            Vector3 origin = _muzzle.position;
            Vector3 direction = _muzzle.forward;

            // Ручной прицел направляет луч из дула прямо в точку под курсором или перекрестием. Для
            // управляемого бойца направление модели оружия не используется даже как запасное: у скелетной
            // модели ствол может быть развёрнут вверх, и выстрел ушёл бы мимо прицела.
            if (_unit != null && _unit.IsPlayerControlled)
            {
                Vector3 toAim = _unit.AimPoint - origin;
                if (_unit.HasAimPoint && toAim.sqrMagnitude > 0.0001f)
                {
                    direction = toAim.normalized;
                }
                else if (_unit.AimDirection.sqrMagnitude > 0.0001f)
                {
                    direction = _unit.AimDirection.normalized;
                }
                else if (_unit.transform.forward.sqrMagnitude > 0.0001f)
                {
                    direction = _unit.transform.forward.normalized;
                }
            }

            // Если ни одно пересечение не будет принято, трассер визуально уходит на полную дистанцию.
            Vector3 endPoint = origin + direction * _config.Range;

            // В запрос включены триггеры, иначе предмет с триггерным коллайдером не получил бы попадание.
            // Буфер выделен заранее, и Unity не гарантирует порядок выдачи результатов.
            int count = Physics.RaycastNonAlloc(
                origin, direction, _hits, _config.Range,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);

            if (count > 0)
            {
                // Сортируем только заполненный префикс массива. За его пределами могут остаться данные от
                // более длинного предыдущего запроса.
                SortByDistance(count);

                for (int i = 0; i < count; i++)
                {
                    if (_hits[i].collider == null) continue;

                    var hit = new WeaponHit(_config.Damage, direction, in _hits[i], _unit);

                    // Отказ обработчика означает «идти дальше», например для своего бойца. Принятие уже
                    // включает все игровые последствия, а точка становится концом трассера.
                    if (!_hitHandler.TryConsume(in hit)) continue;

                    endPoint = _hits[i].point;
                    break;
                }
            }

            // Публикация после запроса: общий сервис получает готовую конечную точку и рисует трассер до
            // фактического препятствия, а не на фиксированную длину.
            _events?.Publish(new WeaponFiredEvent(origin, direction, endPoint));
        }

        /// <summary>
        /// Сортирует заполненную часть буфера по возрастанию дистанции методом вставок, без дополнительного
        /// списка.
        /// </summary>
        /// <param name="count">Число результатов текущего запроса, не полная длина массива.</param>
        private void SortByDistance(int count)
        {
            // Перед каждой итерацией диапазон слева уже упорядочен. Текущий элемент сохраняем отдельно,
            // чтобы можно было сдвинуть более далёкие результаты вправо.
            for (int i = 1; i < count; i++)
            {
                RaycastHit current = _hits[i];
                int j = i - 1;
                // Строгое сравнение не переставляет равные расстояния. Их исходный взаимный порядок
                // остаётся таким, каким его вернул физический движок.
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
