using Game.Configs;
using Game.Core.Combat;
using Game.Core.Events;
using Game.Core.Motion;
using Game.Core.Presentation;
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
    [DefaultExecutionOrder(100)]
    public sealed class Unit : MonoBehaviour, ICharacterTraversalInput, IMeleeInput
    {
        /// <summary>
        /// Характеристики этого префаба: здоровье, скорость ведомого, радиусы построения и поиска цели.
        /// </summary>
        [SerializeField] private UnitConfig _config;

        /// <summary>Динамическое тело для управления лидером, следования и плавного поворота.</summary>
        [SerializeField] private Rigidbody _body;

        /// <summary>Аниматор визуальной модели; игровое движение по-прежнему выполняет Rigidbody.</summary>
        [SerializeField] private Animator _animator;

        /// <summary>Настройки прыжка, проверки земли и лазанья для этого префаба.</summary>
        [Header("Прыжок и лазанье")]
        [SerializeField] private CharacterTraversalSettings _traversalSettings = new();

        /// <summary>Отдельная ближняя атака; не связана с интервалом и лучом UnitWeapon.</summary>
        [Header("Ближний бой")]
        [SerializeField] private MeleeAttackSettings _meleeSettings = new();

        /// <summary>Необязательный компонент автоматической стрельбы, настраиваемый при выдаче.</summary>
        [SerializeField] private UnitWeapon _weapon;

        /// <summary>Поправка к направлению взгляда модели в градусах при повороте к цели.</summary>
        [SerializeField, Min(0f)] private float _modelYawOffset;

        /// <summary>Абсолютный угол вокруг Y, к которому боец возвращается при отсутствии цели.</summary>
        [SerializeField] private float _idleYaw = -53.464f;

        /// <summary>Модель здоровья, общая для всех последовательных выдач этого экземпляра.</summary>
        private readonly Health _health = new();

        /// <summary>Личный уровень и опыт, сохраняемые между выдачами только до сброса в <see cref="Compose"/>.</summary>
        private readonly UnitProgression _progression = new();

        /// <summary>Конфиг роста характеристик от личного уровня, переданный сервисом отряда.</summary>
        private UnitUpgradeConfig _unitUpgradeConfig;

        /// <summary>Общий адаптер параметров локомоции, атаки и вертикального состояния.</summary>
        private CharacterAnimation _animation;

        /// <summary>Физика прыжка и лазанья; горизонтальное движение остаётся у остальных сервисов.</summary>
        private CharacterTraversal _traversal;

        /// <summary>Отдельная механика ближнего боя с общим обработчиком попаданий.</summary>
        private UnitMeleeAttack _meleeAttack;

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
            _animation = _animator != null ? new CharacterAnimation(_animator) : null;
            // Ground probe должен исключать именно collider физического корня, а не произвольный дочерний
            // collider из порядка обхода иерархии.
            Collider mainCollider = GetComponent<Collider>();
            if (mainCollider == null && _colliders != null && _colliders.Length > 0)
                mainCollider = _colliders[0];
            _traversal = new CharacterTraversal(
                _body,
                mainCollider,
                target => _facing.RotateTowards(target, _modelYawOffset),
                _traversalSettings);
            _traversal.Jumped += OnTraversalJumped;
            _meleeAttack = new UnitMeleeAttack(this, _meleeSettings);
            ConfigureBody();
        }

        /// <summary>
        /// Восстанавливает режим тела и обнуляет линейную и угловую скорость до внешней настройки бойца.
        /// </summary>
        private void OnEnable()
        {
            ConfigureBody();
            _traversal?.Reset();
            _meleeAttack?.Reset();
            // Экземпляр из пула мог быть выключен посреди движения или атаки: до первого кадра новой жизни
            // убираем старые параметры и отложенный Trigger.
            _animation?.SetEnabled(true);
            UpdateTraversalAnimation();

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
            _traversal?.Reset();
            _meleeAttack?.Reset();
            _meleeAttack?.Compose(weaponHitHandler);
            _animation?.Reset();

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
            if (_body == null || IsClimbing) return;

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
            if (_body == null || IsClimbing) return;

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
                _traversal?.ReleaseTraversalControl();
                _meleeAttack?.ReleaseControl();
            }
        }

        /// <summary>Передаёт игроку состояние лазанья, чтобы горизонтальный ввод не боролся с kinematic-телом.</summary>
        public bool IsClimbing => _traversal != null && _traversal.IsClimbing;

        /// <summary>Есть ли подтверждённый физикой контакт с подходящей поверхностью.</summary>
        public bool IsGrounded => _traversal != null && _traversal.IsGrounded;

        /// <summary>Находится ли Animator в melee-состоянии или во входящем переходе к нему.</summary>
        public bool IsMeleeAnimationPlaying => _animation != null && _animation.IsMeleeAttackPlaying;

        /// <inheritdoc/>
        public void SetTraversalInput(bool jumpHeld, bool interactHeld, float climbAxis)
        {
            if (IsAlive) _traversal?.SetInput(jumpHeld, interactHeld, climbAxis);
        }

        /// <inheritdoc/>
        public void ReleaseTraversalControl() => _traversal?.ReleaseControl();

        /// <inheritdoc/>
        public void SetMeleeInput(bool held)
        {
            if (IsAlive) _meleeAttack?.SetInput(held);
        }

        /// <inheritdoc/>
        public void ReleaseMeleeControl() => _meleeAttack?.ReleaseControl();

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

        /// <summary>Направление видимой модели в плоскости XZ с учётом её сериализованной поправки yaw.</summary>
        public Vector3 ViewForward
        {
            get
            {
                // Управляемый лидер уже повернут к точке, разрешённой после обновления камеры. Берём ту же
                // горизонталь для melee и blend tree, а не независимую ось ствола скелетной модели.
                Vector3 forward = IsPlayerControlled && HasAimPoint
                    ? AimPoint - transform.position
                    : Quaternion.Euler(0f, -_modelYawOffset, 0f) * transform.forward;
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.0001f)
                {
                    forward = transform.forward;
                    forward.y = 0f;
                }
                return forward.normalized;
            }
        }

        /// <summary>Запускает отдельный melee-клип в начале ближней атаки, а не при hitscan-выстреле.</summary>
        public void NotifyMeleeAttack() => _animation?.PlayMeleeAttack();

        /// <summary>Вызывается AnimationEvent импортированного Standing Melee Attack Downward.</summary>
        public void OnMeleeImpact() => _meleeAttack?.Impact();

        /// <summary>Поворачивает бойца на один шаг к цели с поправкой на ориентацию модели.</summary>
        /// <param name="worldPosition">Мировые координаты противника, выбранного последним поиском.</param>
        public void FaceTowards(Vector3 worldPosition) => _facing.RotateTowards(worldPosition, _modelYawOffset);

        /// <summary>Начинает или продолжает поворот к углу покоя без поправки, используемой при наведении.</summary>
        public void ResetFacing() => _facing.SetYaw(_idleYaw);

        /// <summary>
        /// Выполняет вертикальную физику после команд GameLoop. Порядок 100 гарантирует, что PlayerMovement
        /// и следование уже записали горизонтальную скорость текущего шага.
        /// </summary>
        private void FixedUpdate()
        {
            if (!IsAlive) return;
            _traversal?.Tick(Time.fixedDeltaTime);
            UpdateTraversalAnimation();
            _meleeAttack?.Tick(Time.fixedDeltaTime);
        }

        /// <summary>Передаёт актуальное вертикальное состояние в Animator без управления им из физики.</summary>
        private void UpdateTraversalAnimation()
        {
            if (_animation == null || _traversal == null) return;
            _animation.SetTraversal(
                _traversal.IsGrounded,
                _traversal.IsClimbing,
                _traversal.ClimbAxis,
                _traversal.VerticalSpeed);
        }

        /// <summary>Запускает клип прыжка только после успешного импульса, а не по нажатию в воздухе.</summary>
        private void OnTraversalJumped() => _animation?.PlayJump();

        /// <summary>
        /// Раскладывает фактическую скорость тела по осям взгляда модели и передаёт их в Blend Tree.
        /// Направление определяет вес клипов, а отношение фактической скорости к базовой — их темп.
        /// </summary>
        private void LateUpdate()
        {
            if (_animation == null || _body == null) return;

            Vector3 planarVelocity = _body.linearVelocity;
            planarVelocity.y = 0f;
            float speed = planarVelocity.magnitude;

            // Мелкие колебания физики в покое не должны переключать анимацию. Меняется только аргумент
            // Animator, реальная скорость тела остаётся неприкосновенной.
            if (speed < 0.1f)
            {
                _animation.SetLocomotion(Vector2.zero);
                return;
            }

            // Facing поворачивает корень на _modelYawOffset относительно направления взгляда. Снимаем ту же
            // поправку, чтобы moveX/moveZ были выражены именно в осях видимой модели, а не её физического корня.
            Vector3 forward = ViewForward;

            Vector3 right = Vector3.Cross(Vector3.up, forward);
            float reference = Mathf.Max(0.01f, _currentMoveSpeed);
            var move = new Vector2(
                Vector3.Dot(planarVelocity, right) / reference,
                Vector3.Dot(planarVelocity, forward) / reference);

            // До базовой скорости magnitude задаёт долю walk в Blend Tree. Выше базовой вектор нормализуется,
            // а speedParameter ускоряет клип один раз; дополнительный timeScale в детях дерева не нужен.
            float speedRatio = move.magnitude;
            if (speedRatio > 1f) move /= speedRatio;
            float playbackSpeed = speedRatio > 1f ? Mathf.Clamp(speedRatio, 1f, 2f) : 1f;
            _animation.SetLocomotion(move, playbackSpeed);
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

        /// <summary>Отключает анимацию и реакции на собственную модель при возврате в пул.</summary>
        private void OnDisable()
        {
            _traversal?.Reset();
            _meleeAttack?.Reset();
            _animation?.SetEnabled(false);
            Unsubscribe();
        }

        /// <summary>Снимает единственную подписку на событие прыжка при уничтожении префаба.</summary>
        private void OnDestroy()
        {
            if (_traversal != null) _traversal.Jumped -= OnTraversalJumped;
        }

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
