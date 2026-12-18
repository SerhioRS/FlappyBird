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

        /// <summary>Размах бедра процедурной походки в градусах при полной скорости.</summary>
        [Header("Процедурная походка")]
        [SerializeField, Range(0f, 60f)] private float _walkLegSwing = 34f;

        /// <summary>Максимальный сгиб колена процедурной походки в градусах.</summary>
        [SerializeField, Range(0f, 90f)] private float _walkKneeBend = 52f;

        /// <summary>Необязательный компонент автоматической стрельбы, настраиваемый при выдаче.</summary>
        [SerializeField] private UnitWeapon _weapon;

        /// <summary>Поправка к направлению взгляда модели в градусах при повороте к цели.</summary>
        [SerializeField, Min(0f)] private float _modelYawOffset;

        /// <summary>Абсолютный угол вокруг Y, к которому боец возвращается при отсутствии цели.</summary>
        [SerializeField] private float _idleYaw = -53.464f;

        /// <summary>
        /// Кэш идентификатора поперечного движения в локальных осях модели. Положительное значение — шаг
        /// вправо, отрицательное — влево; Animator выбирает нужный стрейф.
        /// </summary>
        private static readonly int MoveXHash = Animator.StringToHash("moveX");

        /// <summary>
        /// Кэш идентификатора продольного движения в локальных осях модели. Используется походкой и оставлен
        /// для будущих клипов шага.
        /// </summary>
        private static readonly int MoveZHash = Animator.StringToHash("moveZ");

        /// <summary>Модель здоровья, общая для всех последовательных выдач этого экземпляра.</summary>
        private readonly Health _health = new();

        /// <summary>Личный уровень и опыт, сохраняемые между выдачами только до сброса в <see cref="Compose"/>.</summary>
        private readonly UnitProgression _progression = new();

        /// <summary>Конфиг роста характеристик от личного уровня, переданный сервисом отряда.</summary>
        private UnitUpgradeConfig _unitUpgradeConfig;

        /// <summary>Процедурная походка поверх клипов Animator; отсутствует для моделей без Humanoid-скелета.</summary>
        private UnitLocomotion _locomotion;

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

        /// <summary>Личный прогресс бойца с независимым уровнем.</summary>
        public UnitProgression Progression => _progression;

        /// <summary>Текущий личный уровень бойца.</summary>
        public int Level => _progression.Level;

        /// <summary>Номер выдачи из пула; позволяет сервисам отличать повторное использование того же компонента.</summary>
        public int SpawnSerial { get; private set; }

        /// <summary>Управляется ли боец игроком в данный момент.</summary>
        public bool IsPlayerControlled { get; private set; }

        /// <summary>Удерживает ли игрок кнопку огня для управляемого бойца.</summary>
        public bool FireRequested { get; set; }

        /// <summary>Мировая точка, в которую целится управляемый боец.</summary>
        public Vector3 AimPoint { get; private set; }

        /// <summary>
        /// Мировое направление луча прицела. Используется как запасное, если точка оказалась слишком близко
        /// к дулу; напрямую от модели оружия управляемый боец направление не берёт.
        /// </summary>
        public Vector3 AimDirection { get; private set; }

        /// <summary>Есть ли актуальная точка прицела для ручной стрельбы.</summary>
        public bool HasAimPoint { get; private set; }

        /// <summary>Текущий множитель урона с учётом личного уровня и покупок.</summary>
        public float DamageMultiplier => _upgrades != null ? _upgrades.GetDamageMultiplier(Level, _unitUpgradeConfig) : 1f;

        /// <summary>Текущий коэффициент скорострельности с учётом личного уровня и покупок.</summary>
        public float FireRateMultiplier => _upgrades != null ? _upgrades.GetFireRateMultiplier(Level, _unitUpgradeConfig) : 1f;

        /// <summary>Текущий шанс крита с учётом личного уровня и покупок.</summary>
        public float CritChance => _upgrades != null ? _upgrades.GetCritChance(Level, _unitUpgradeConfig) : 0f;

        /// <summary>Текущий критический множитель с учётом личного уровня и покупок.</summary>
        public float CritMultiplier => _upgrades != null ? _upgrades.GetCritMultiplier(Level, _unitUpgradeConfig) : 1.5f;

        /// <summary>Текущий множитель максимума здоровья.</summary>
        public float HealthMultiplier => _upgrades != null ? _upgrades.HealthMultiplier : 1f;

        /// <summary>Текущий множитель скорости ведомого от личного уровня.</summary>
        public float MoveSpeedMultiplier => _upgrades != null ? _upgrades.GetMoveSpeedMultiplier(Level, _unitUpgradeConfig) : 1f;

        /// <summary>Текущая скорость ведомого с учётом личного уровня.</summary>
        public float MoveSpeed => _currentMoveSpeed;

        /// <summary>Общие покупки и глобальный уровень, из которых читаются бонусы бойца.</summary>
        private PlayerUpgrades _upgrades;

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
            // Экземпляр из пула мог быть выключен посреди движения: сбрасываем параметры аниматора и
            // процедурную походку до первого кадра новой жизни.
            if (_animator != null)
            {
                _animator.SetFloat(MoveXHash, 0f);
                _animator.SetFloat(MoveZHash, 0f);
            }
            _locomotion?.Reset();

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
        /// <param name="upgrades">Актуальные покупки и глобальные коэффициенты.</param>
        /// <param name="upgradeConfig">Конфиг роста характеристик от личного уровня бойца.</param>
        public void Compose(
            IEventBus events,
            IWeaponHitHandler weaponHitHandler,
            PlayerUpgrades upgrades,
            UnitUpgradeConfig upgradeConfig)
        {
            // Модель Health остаётся той же после возврата в пул. Снимаем предыдущие делегаты до подписки,
            // иначе один удар мог бы вызвать несколько уведомлений.
            Unsubscribe();

            _events = events;
            _upgrades = upgrades;
            _unitUpgradeConfig = upgradeConfig;
            SpawnSerial++;

            // Каждая новая выдача начинает личный прогресс с первого уровня.
            _progression.Reset();
            IsPlayerControlled = false;
            FireRequested = false;
            HasAimPoint = false;
            AimPoint = Vector3.zero;
            AimDirection = Vector3.zero;
            HasTarget = false;

            // Подписка выполняется до ResetTo. Поэтому его Changed уже публикует UnitHealthChangedEvent с
            // полным запасом здоровья.
            _health.Changed += OnHealthChanged;
            _health.Died += OnDied;
            _health.Damaged += OnDamaged;
            _health.ResetTo(_config.HitPoints * HealthMultiplier);

            // Скорость ведомого пересчитывается из личного уровня и общей модели покупок.
            _currentMoveSpeed = _config.MoveSpeed * MoveSpeedMultiplier;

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

        /// <summary>Задаёт горизонтальную скорость тела, сохраняя вертикальную составляющую физики.</summary>
        /// <param name="worldVelocity">Желаемая скорость по XZ в единицах мира в секунду.</param>
        public void SetPlanarVelocity(Vector3 worldVelocity)
        {
            if (_body == null) return;

            Vector3 velocity = _body.linearVelocity;
            velocity.x = worldVelocity.x;
            velocity.z = worldVelocity.z;
            _body.linearVelocity = velocity;
        }

        /// <summary>Включает или выключает ручное управление бойцом со стороны игрока.</summary>
        public void SetPlayerControlled(bool controlled)
        {
            IsPlayerControlled = controlled;
            if (controlled)
            {
                // Управляемый боец не должен наследовать цель, выставленную автонаведением до назначения
                // лидером.
                HasTarget = false;
            }
            else
            {
                FireRequested = false;
                HasAimPoint = false;
                AimDirection = Vector3.zero;
            }
        }

        /// <summary>Задаёт мировую точку и направление прицела для ручной стрельбы.</summary>
        /// <param name="worldPoint">Точка под прицелом или на продолжении луча прицела.</param>
        /// <param name="worldDirection">Направление луча прицела для вырожденного случая у самого дула.</param>
        public void SetAimPoint(Vector3 worldPoint, Vector3 worldDirection)
        {
            AimPoint = worldPoint;
            AimDirection = worldDirection;
            HasAimPoint = true;
        }

        /// <summary>Совместимая перегрузка без отдельного направления луча.</summary>
        public void SetAimPoint(Vector3 worldPoint) => SetAimPoint(worldPoint, Vector3.zero);

        /// <summary>
        /// Начисляет личный опыт. При переходе уровня пересчитывает скорость и максимум HP и сообщает
        /// интерфейсу новый уровень.
        /// </summary>
        /// <param name="amount">Опыт, начисленный этому бойцу.</param>
        public void AddExp(float amount)
        {
            if (!IsAlive || amount <= 0f) return;

            int gained = _progression.AddExp(amount);
            if (gained <= 0) return;

            RefreshStats();
            _events?.Publish(new UnitLevelUpEvent(this, Level));
        }

        /// <summary>Пересчитывает зависящие от личного уровня скорость и максимум здоровья.</summary>
        private void RefreshStats()
        {
            if (!IsAlive) return;

            // SetMax не восполняет потерянные очки, а только увеличивает предел и добавляет разницу.
            _health.SetMax(_config.HitPoints * HealthMultiplier);
            _currentMoveSpeed = _config.MoveSpeed * MoveSpeedMultiplier;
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
        /// Раскладывает фактическую скорость тела на продольную и поперечную составляющие относительно
        /// взгляда модели. Animator получает поперечную для выбора стрейфа, походка — продольную для шага
        /// вперёд или назад. Визуал отражает движение и лидера, и ведомых независимо от источника команды.
        /// </summary>
        private void LateUpdate()
        {
            if (_animator == null || _body == null) return;

            // Кости Humanoid-аватара доступны только после инициализации Animator, поэтому походка
            // создаётся при первом кадре и переиспользуется до конца жизни экземпляра.
            _locomotion ??= new UnitLocomotion(_animator, _walkLegSwing, _walkKneeBend);

            Vector3 planarVelocity = _body.linearVelocity;
            planarVelocity.y = 0f;

            float speed = planarVelocity.magnitude;

            // Мелкие колебания физики в покое не должны переключать анимацию ходьбы. Обнуляется только
            // аргумент аниматора, реальная скорость тела не меняется.
            if (speed < 0.1f)
            {
                speed = 0f;
                planarVelocity = Vector3.zero;
            }

            // Направление берётся у самой модели: у префаба есть поправка _modelYawOffset, из-за которой
            // forward корня не совпадает со взглядом персонажа.
            Vector3 forward = _locomotion != null ? _locomotion.Forward : transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) forward = transform.forward;
            forward.Normalize();

            Vector3 right = Vector3.Cross(Vector3.up, forward);
            float reference = Mathf.Max(0.01f, _currentMoveSpeed);
            float forwardSpeed = Vector3.Dot(planarVelocity, forward) / reference;
            float sideSpeed = Vector3.Dot(planarVelocity, right) / reference;

            _animator.SetFloat(MoveXHash, Mathf.Clamp(sideSpeed, -1f, 1f));
            _animator.SetFloat(MoveZHash, Mathf.Clamp(forwardSpeed, -1f, 1f));

            // Запись костей идёт после вычисления Animator и перед отрисовкой кадра.
            _locomotion?.Tick(Time.deltaTime, forwardSpeed, sideSpeed);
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
