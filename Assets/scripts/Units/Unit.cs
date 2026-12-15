using Game.Configs;
using Game.Core.Combat;
using Game.Core.Events;
using Game.Core.Motion;
using Game.Events;
using Game.Upgrades;
using Game.Weapons;
using UnityEngine;

namespace Game.Units
{
    /// <summary>
    /// Представляет одного бойца отряда. Хранит здоровье, управляет своим телом, ориентацией, анимацией и
    /// локальным компонентом стрельбы. Состав отряда изменяет <see cref="UnitService"/>.
    /// </summary>
    /// <remarks>
    /// <c>Awake</c> подготавливает постоянные ссылки, <c>OnEnable</c> сбрасывает физику, а <c>Compose</c>
    /// начинает новую игровую жизнь. При повторном использовании из пула эти этапы не равнозначны.
    /// </remarks>
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Unit : MonoBehaviour
    {
        /// <summary>
        /// Характеристики этого префаба: здоровье, скорость ведомого, радиусы построения и поиска цели.
        /// </summary>
        [SerializeField] private UnitConfig _config;

        /// <summary>Динамическое тело для управления лидером, следования и плавного поворота.</summary>
        [SerializeField] private Rigidbody _body;

        /// <summary>Получает горизонтальную скорость, когда визуальная модель поддерживает анимацию.</summary>
        [SerializeField] private Animator _animator;

        /// <summary>Необязательный компонент автоматической стрельбы, настраиваемый при выдаче.</summary>
        [SerializeField] private UnitWeapon _weapon;

        /// <summary>Поправка к направлению взгляда модели в градусах при повороте к цели.</summary>
        [SerializeField, Min(0f)] private float _modelYawOffset;

        /// <summary>Абсолютный угол вокруг Y, к которому боец возвращается при отсутствии цели.</summary>
        [SerializeField] private float _idleYaw = -53.464f;

        /// <summary>
        /// Кэш идентификатора параметра аниматора. Написание <c>horisontalMove</c> соответствует имени
        /// параметра.
        /// </summary>
        private static readonly int HorizontalMoveHash = Animator.StringToHash("horisontalMove");

        /// <summary>Модель здоровья, общая для всех последовательных выдач этого экземпляра.</summary>
        private readonly Health _health = new();

        /// <summary>Адаптер ограниченного поворота трансформа через физическое тело.</summary>
        private Facing _facing;

        /// <summary>Снимок коллайдеров объекта и активных дочерних объектов на момент <see cref="Awake"/>.</summary>
        private Collider[] _colliders;
        /// <summary>Шина мира, в которую переводятся локальные сигналы модели здоровья.</summary>
        private IEventBus _events;

        /// <summary>Модель с текущим и максимальным HP, доступная наблюдателям.</summary>
        public Health Health => _health;

        /// <summary>Тело, на которое <c>Player</c> переключает управление после назначения лидером.</summary>
        public Rigidbody Body => _body;

        /// <summary>Коллайдеры для попарного отключения физических столкновений с противниками.</summary>
        public Collider[] Colliders => _colliders;

        /// <summary>Настройки конкретного бойца, в том числе радиус, который читает система наведения.</summary>
        public UnitConfig Config => _config;

        /// <summary>Состояние модели здоровья. Само по себе не показывает, входит ли боец в отряд.</summary>
        public bool IsAlive => _health.IsAlive;

        /// <summary>
        /// Смещение от лидера в мировых осях, сохранённое при размещении. Не поворачивается вместе с моделью.
        /// </summary>
        public Vector3 FormationOffset { get; set; }

        /// <summary>
        /// Результат последнего поиска цели. Разрешает отсчёт времени до выстрела, не гарантируя попадания.
        /// </summary>
        public bool HasTarget { get; set; }

        /// <summary>Скорость следования с учётом уровня. Для лидера скорость задаёт движение игрока.</summary>
        private float _currentMoveSpeed;

        /// <summary>
        /// Один раз получает недостающую ссылку на тело и коллайдеры, подготавливает поворот и физические
        /// ограничения.
        /// </summary>
        private void Awake()
        {
            // Эти ссылки принадлежат самому префабу и не меняются между выдачами. Враги получают готовый
            // массив коллайдеров, не обходя иерархию каждый физический шаг.
            if (_body == null) _body = GetComponent<Rigidbody>();
            _colliders = GetComponentsInChildren<Collider>();
            _facing = new Facing(transform, body: _body);
            ConfigureBody();
        }

        /// <summary>
        /// Восстанавливает режим тела и обнуляет линейную и угловую скорость до внешней настройки бойца.
        /// </summary>
        private void OnEnable()
        {
            ConfigureBody();
            if (_body == null) return;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
        }

        /// <summary>
        /// Включает динамическую физику, гравитацию, интерполяцию и непрерывное обнаружение столкновений;
        /// блокирует опрокидывание.
        /// </summary>
        private void ConfigureBody()
        {
            if (_body == null) return;

            _body.isKinematic = false;
            _body.useGravity = true;
            // Запрещаем крен и наклон, но оставляем свободным поворот по Y: его задаёт Facing при наведении
            // на противника.
            _body.constraints = RigidbodyConstraints.FreezeRotationX |
                                RigidbodyConstraints.FreezeRotationZ;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        /// <summary>
        /// Начинает жизнь бойца: восстанавливает здоровье, вычисляет скорость, подключает стрельбу и сообщает
        /// миру о появлении.
        /// </summary>
        /// <param name="events">Шина событий сессии.</param>
        /// <param name="weaponHitHandler">Общий для отряда обработчик попаданий.</param>
        /// <param name="upgrades">Актуальные коэффициенты, в том числе уже купленные улучшения.</param>
        public void Compose(IEventBus events, IWeaponHitHandler weaponHitHandler, PlayerUpgrades upgrades)
        {
            // Модель Health остаётся той же после возврата в пул. Снимаем предыдущие делегаты до подписки,
            // иначе один удар мог бы вызвать несколько уведомлений.
            Unsubscribe();

            _events = events;

            // Подписка выполняется до ResetTo. Поэтому его Changed уже публикует UnitHealthChangedEvent с
            // полным запасом здоровья.
            _health.Changed += OnHealthChanged;
            _health.Died += OnDied;
            _health.Damaged += OnDamaged;
             float maxHp = _config.HitPoints * upgrades.HealthMultiplier;
            _health.ResetTo(maxHp);

            // Скорость ведомого фиксируется при выдаче. Для урона и задержки стрельбы передаётся сам объект
            // улучшений, чтобы покупки учитывались без повторной сборки.
            _currentMoveSpeed = _config.MoveSpeed * upgrades.MoveSpeedMultiplier;

            _weapon?.Compose(_events, weaponHitHandler, upgrades);

            // Противники получают ссылку на нового бойца и могут исключить пары коллайдеров ещё до
            // добавления бойца в EntityRegistry.
            _events.Publish(new UnitSpawnedEvent(this));

            // После сообщения о появлении состояние HP публикуется ещё раз явно. Это второе уведомление об
            // исходном здоровье, а не дополнительное лечение.
            _events.Publish(new UnitHealthChangedEvent(this, _health.Current, _health.Max));
        }

        /// <summary>
        /// Направляет ведомого к его позиции в строю и останавливает в пределах одного радиуса, оставляя
        /// вертикальную скорость физике.
        /// </summary>
        /// <param name="worldTarget">Мировая точка, вычисленная из позиции лидера и личного смещения.</param>
        public void MoveToward(Vector3 worldTarget)
        {
            if (_body == null) return;

            // Здесь важна только ошибка по горизонтали: перепад высот между бойцом и лидером не должен
            // заставлять его постоянно двигаться.
            Vector3 toTarget = worldTarget - _body.position;
            toTarget.y = 0f;

            float stopDist = _config.UnitRadius; 
            Vector3 velocity = _body.linearVelocity;

            // В зоне допуска снимаем обе горизонтальные компоненты. Без этого тело двигалось бы по инерции,
            // проскакивало точку и разворачивалось на следующем шаге.
            if (toTarget.sqrMagnitude <= stopDist * stopDist)
            {
                velocity.x = 0f;
                velocity.z = 0f;
                _body.linearVelocity = velocity;
                return;
            }

            // За пределами зоны скорость не зависит от оставшегося расстояния: нормированное направление
            // задаёт движение с рассчитанной скоростью ведомого.
            Vector3 dir = toTarget.normalized;
            
            velocity.x = dir.x * _currentMoveSpeed;
            velocity.z = dir.z * _currentMoveSpeed;
            _body.linearVelocity = velocity;
        }

        /// <summary>
        /// Обновляет живого бойца после изменения уровня без повторного спавна и сброса полученного урона.
        /// </summary>
        /// <param name="upgrades">Уже пересчитанные общие коэффициенты отряда.</param>
        public void UpdateStats(PlayerUpgrades upgrades)
        {
            if (!IsAlive) return;
            
            // SetMax в отличие от ResetTo не восполняет все потерянные очки. В текущем наборе улучшений
            // множитель здоровья остаётся единичным.
            float newMaxHp = _config.HitPoints * upgrades.HealthMultiplier;
            _health.SetMax(newMaxHp);

            _currentMoveSpeed = _config.MoveSpeed * upgrades.MoveSpeedMultiplier;
        
        }

        /// <summary>Показывает над бойцом число фактически потерянных HP, выделяя особенно большой урон.</summary>
        /// <param name="health">Модель-источник уведомления; порог берётся из собственной модели бойца.</param>
        /// <param name="amount">Фактическая потеря здоровья после ограничения нулём.</param>
        private void OnDamaged(Health health, float amount)
        {
            // Это визуальная пометка, не случайный крит из расчёта урона врагу. Сравниваем с округлёнными
            // вверх 30% максимума; сама величина потери не меняется.
            bool isCritical = amount >= Mathf.CeilToInt(_health.Max * 0.3f);
            _events?.Publish(new DamageNumberEvent(
                transform.position + Vector3.up * 1.2f,
                amount,
                isCritical));
        }

        /// <summary>Переносит бойца в точку выдачи без промежуточного движения.</summary>
        /// <param name="position">Абсолютная позиция в координатах мира.</param>
        public void MoveTo(Vector3 position)
        {
            if (_body != null)
            {
                // Для физического объекта переносим именно Rigidbody и сбрасываем оба вида скорости. Если
                // тела нет, доступен только перенос трансформа.
                _body.position = position;
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
            }
            else
            {
                transform.position = position;
            }
        }

        /// <summary>
        /// Передаёт входящий урон модели здоровья. При исчерпании HP уведомление о гибели последует
        /// синхронно.
        /// </summary>
        /// <param name="amount">Запрошенная потеря HP до ограничения остатком здоровья.</param>
        public void TakeDamage(float amount) => _health.TakeDamage(amount);

        /// <summary>Поворачивает бойца на один шаг к цели с поправкой на ориентацию модели.</summary>
        /// <param name="worldPosition">Мировые координаты противника, выбранного последним поиском.</param>
        public void FaceTowards(Vector3 worldPosition) => _facing.RotateTowards(worldPosition, _modelYawOffset);

        /// <summary>Начинает или продолжает поворот к углу покоя без поправки, используемой при наведении.</summary>
        public void ResetFacing() => _facing.SetYaw(_idleYaw);

        /// <summary>
        /// Передаёт аниматору модуль фактической скорости по XZ. Визуал отражает движение и лидера, и ведомых
        /// независимо от источника команды.
        /// </summary>
        private void Update()
        {
            if (_animator == null || _body == null) return;

            Vector3 planarVelocity = _body.linearVelocity;
            planarVelocity.y = 0f;

            float speed = planarVelocity.magnitude;

            // Мелкие колебания физики в покое не должны переключать анимацию ходьбы. Обнуляется только
            // аргумент аниматора, реальная скорость тела не меняется.
            if (speed < 0.1f)
            {
                speed = 0f;
            }

            _animator.SetFloat(HorizontalMoveHash, speed);
        }

        /// <summary>Передаёт на шину снимок абсолютных значений HP после изменения модели.</summary>
        /// <param name="health">Обновлённая модель, значения которой копируются в событие.</param>
        private void OnHealthChanged(Health health)
        {
            _events.Publish(new UnitHealthChangedEvent(this, health.Current, health.Max));
        }

        /// <summary>
        /// Сообщает сервису отряда о гибели; само представление не решает, как и когда вернуть объект в пул.
        /// </summary>
        /// <param name="health">Модель с исчерпанным запасом HP, вызвавшая уведомление.</param>
        private void OnDied(Health health) => _events?.Publish(new UnitDiedEvent(this));

        /// <summary>Отключает реакции на собственную модель при возврате в пул или выключении объекта.</summary>
        private void OnDisable() => Unsubscribe();

        /// <summary>
        /// Снимает три локальные подписки, не изменяя здоровье и не публикуя события жизненного цикла.
        /// </summary>
        private void Unsubscribe()
        {
            _health.Changed -= OnHealthChanged;
            _health.Died -= OnDied;
            _health.Damaged -= OnDamaged;
        }
    }
}
