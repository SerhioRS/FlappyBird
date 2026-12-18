using Game.Configs;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Events;
using Game.Core.Motion;
using Game.Core.Presentation;
using Game.Events;
using Game.UI.HealthBar;
using Game.Units;
using System;
using System.Collections;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Представление одного противника: здоровье, физическое тело, временное отбрасывание, периодическая
    /// атака и экранная полоска. За выбор курса отвечает <see cref="EnemyChaseBehaviour"/>, за срок жизни в
    /// мире — <see cref="EnemyService"/>.
    /// </summary>
    /// <remarks>
    /// Параметры сложности фиксируются при выдаче из пула. Корутина атаки и подписки действуют до отключения
    /// экземпляра, а модель здоровья используется повторно.
    /// </remarks>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Enemy : MonoBehaviour
    {
        /// <summary>Базовые HP, скорость, урон, радиус захвата и награды префаба.</summary>
        [Header("Настройки")]
        [SerializeField] private EnemyConfig _config;

        /// <summary>Тело, получающее команды движения и физический импульс при попадании.</summary>
        [SerializeField] private Rigidbody _body;

        /// <summary>Шаблон UI для отдельной полоски здоровья этого врага.</summary>
        [SerializeField] private GameObject _healthBarPrefab;

        /// <summary>Аниматор визуальной модели; отключается на время отбрасывания и процедурной смерти.</summary>
        [SerializeField] private Animator _animator;

        /// <summary>Общий адаптер локомоции и атаки; создаётся один раз для экземпляра из пула.</summary>
        private CharacterAnimation _animation;

        /// <summary>Максимальная дистанция атаки в единицах мира; также порог остановки преследования.</summary>
        [SerializeField, Min(0.1f)] private float _attackRange = 1.4f;

        /// <summary>Число игровых секунд между проверками атаки, в том числе до первой проверки.</summary>
        [SerializeField, Min(0.05f)] private float _attackInterval = 1f;

        /// <summary>Цвет короткой вспышки при обычном попадании.</summary>
        [Header("Вспышка попадания")]
        [SerializeField] private Color _hitFlashColor = new(1f, 0.28f, 0.22f, 1f);

        /// <summary>Цвет и длительность вспышки при критическом попадании.</summary>
        [SerializeField] private Color _criticalFlashColor = new(1f, 0.95f, 0.7f, 1f);

        /// <summary>Длительность обычной вспышки в секундах.</summary>
        [SerializeField, Min(0.01f)] private float _hitFlashDuration = 0.07f;

        /// <summary>Длительность усиленной вспышки для крита.</summary>
        [SerializeField, Min(0.01f)] private float _criticalFlashDuration = 0.12f;

        /// <summary>Длительность заваливания зомби на спину в секундах.</summary>
        [Header("Смерть")]
        [SerializeField, Min(0.1f)] private float _deathFallDuration = 0.65f;

        /// <summary>Сколько труп лежит на земле до проваливания.</summary>
        [SerializeField, Min(0f)] private float _deathLingerDuration = 0.5f;

        /// <summary>Глубина, на которую труп уходит под землю.</summary>
        [SerializeField, Min(0f)] private float _deathSinkDepth = 0.55f;

        /// <summary>Длительность проваливания трупа в секундах.</summary>
        [SerializeField, Min(0.1f)] private float _deathSinkDuration = 0.5f;

        /// <summary>Смещение корпуса вперёд за время падения.</summary>
        [SerializeField, Min(0f)] private float _deathSlideDistance = 0.12f;

        /// <summary>Модель, которая сохраняется между выдачами и восстанавливается в <see cref="Compose"/>.</summary>
        private readonly Health _health = new();
        /// <summary>Выполняет ограниченный поворот через <c>Rigidbody</c> по команде преследования.</summary>
        private Facing _facing;

        /// <summary>Шина для наблюдения за пополнением отряда и сообщения о собственной гибели.</summary>
        private IEventBus _events;
        /// <summary>Актуальный реестр бойцов, используемый при настройке столкновений и каждой атаке.</summary>
        private EntityRegistry<Unit> _units;
        /// <summary>Провайдер для проекции привязанной к врагу полоски HP.</summary>
        private ICameraProvider _cameras;
        
        /// <summary>Компонент, которому можно передать обновлённое состояние здоровья напрямую.</summary>
        private HealthBarView _healthBar;
        /// <summary>Отдельный объект полоски для проверки повторной привязки и уничтожения при возврате.</summary>
        private GameObject _healthBarInstance;

        /// <summary>Поправка к контактному урону уровня, с которым противник появился.</summary>
        private float _damageMultiplier = 1f;
        /// <summary>Множитель движения; темп локомоции вычисляется из фактической скорости тела.</summary>
        private float _speedMultiplier = 1f;
        /// <summary>Общий коэффициент награды за этого врага до бонусов игрока.</summary>
        private float _rewardMultiplier = 1f;
        /// <summary>Уровень, с которым противник появился; показывается над ним и входит в награды.</summary>
        private int _level = 1;
        /// <summary>Последний стрелявший боец для начисления личного опыта после гибели.</summary>
        private Unit _lastAttacker;

        /// <summary>
        /// Пока флаг поднят, команды движения заменяются затуханием импульса в <see cref="SetVelocity"/>.
        /// </summary>
        private bool _isStaggered = false;
        /// <summary>Остаток времени отбрасывания, уменьшаемый при вызовах <see cref="SetVelocity"/>.</summary>
        private float _staggerTimer = 0f;
        
        /// <summary>Длительность одного отбрасывания в секундах физического времени.</summary>
        private readonly float _staggerDuration = 0.35f; 

        /// <summary>Коллайдеры врага и активных дочерних объектов, сохранённые при первом запуске.</summary>
        private Collider[] _colliders;
        /// <summary>Ссылка для явной остановки периодических атак перед новой выдачей или отключением.</summary>
        private Coroutine _attackCoroutine;

        /// <summary>Цель текущей bite-атаки; урон применяется только её AnimationEvent.</summary>
        private Unit _pendingBiteTarget;
        private bool _bitePending;
        private float _biteAge;

        /// <summary>Рендереры модели, которым на время попадания подменяется базовый цвет.</summary>
        private Renderer[] _flashRenderers;
        /// <summary>Общий блок свойств: не создаёт копию материала на каждую вспышку.</summary>
        private MaterialPropertyBlock _flashBlock;
        /// <summary>Остаток текущей вспышки в секундах.</summary>
        private float _flashTimer;
        /// <summary>Полная длительность текущей вспышки для нормировки затухания.</summary>
        private float _flashDuration;
        /// <summary>Цвет текущей вспышки: обычный или критический.</summary>
        private Color _flashColor;
        /// <summary>Поднят, пока блок свойств содержит подменённый цвет.</summary>
        private bool _flashActive;

        /// <summary>Коррктина анимации гибели; пуста, пока враг жив.</summary>
        private Coroutine _deathRoutine;
        /// <summary>Защита от повторного запуска анимации гибели.</summary>
        private bool _deathStarted;
        /// <summary>Масштаб префаба, восстанавливаемый при выдаче из пула после смерти.</summary>
        private Vector3 _initialScale;
        /// <summary>Угол вокруг Y на момент смерти, к которому возвращается модель.</summary>
        private float _restoreYaw;
        /// <summary>Истина, пока трансформ изменён анимацией смерти и требует сброса.</summary>
        private bool _deathTransformDirty;

        /// <summary>Модель, в которую обработчик попадания передаёт рассчитанный урон.</summary>
        public Health Health => _health;

        /// <summary>Физическое тело текущего экземпляра противника.</summary>
        public Rigidbody Body => _body;

        /// <summary>Базовые настройки префаба, не изменённые множителями этой выдачи.</summary>
        public EnemyConfig Config => _config;

        /// <summary>Признак положительного остатка HP после инициализации модели.</summary>
        public bool IsAlive => _health.IsAlive;

        /// <summary>Уровень, зафиксированный при появлении этого противника.</summary>
        public int Level => _level;

        /// <summary>Идёт ли сейчас окно отбрасывания, в котором движение заменено затуханием импульса.</summary>
        public bool IsStaggered => _isStaggered;

        /// <summary>Включительная граница для выбора жертвы и остановки движения к цели.</summary>
        public float AttackRange => _attackRange;

        /// <summary>Запоминает бойца, чей выстрел попал последним, для начисления опыта при гибели.</summary>
        public void SetLastAttacker(Unit attacker) => _lastAttacker = attacker;

        /// <summary>Кэширует тело и коллайдеры и один раз связывает поворот с физикой этого экземпляра.</summary>
        private void Awake()
        {
            // Приоритет у ссылки с префаба. Поиск на текущем объекте нужен только для заполнения пропуска,
            // а не при каждом физическом шаге.
            if (_body == null) _body = GetComponent<Rigidbody>();
            _colliders = GetComponentsInChildren<Collider>();
            _flashRenderers = GetComponentsInChildren<Renderer>();
            _flashBlock = new MaterialPropertyBlock();
            _facing = new Facing(transform, body: _body);
            _animation = _animator != null ? new CharacterAnimation(_animator) : null;
            _initialScale = transform.localScale;
            ConfigureBody();
        }

        /// <summary>
        /// Готовит тело к новой жизни, отменяет остаточное отбрасывание и возвращает анимацию. Здоровье
        /// заполняется отдельно в <see cref="Compose"/>.
        /// </summary>
        private void OnEnable()
        {
            ConfigureBody();
            RestoreDeathTransform();
            ClearFlash();
            CancelBite();
            _animation?.SetEnabled(true);
            _isStaggered = false;
            _staggerTimer = 0f;

            if (_body == null) return;
            // Объект из пула мог быть выключен в момент отбрасывания. Без сброса он начал бы следующую
            // жизнь со старой скоростью.
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
        }

        /// <summary>
        /// Настраивает динамическое тело с гравитацией и непрерывным обнаружением столкновений. Оставляет
        /// свободной ось Y для поворота.
        /// </summary>
        private void ConfigureBody()
        {
            if (_body == null) return;

            _body.isKinematic = false;
            _body.useGravity = true;
            _body.constraints = RigidbodyConstraints.FreezeRotationX |
                                RigidbodyConstraints.FreezeRotationZ;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        /// <summary>
        /// Начинает новую игровую жизнь: запоминает коэффициенты, подключает реакции на состояние мира,
        /// запускает проверки атаки и восстанавливает HP.
        /// </summary>
        /// <param name="events">Шина для уведомлений о появлении бойцов и смерти противника.</param>
        /// <param name="cameras">Источник камеры для будущей привязки UI.</param>
        /// <param name="units">Реестр бойцов именно этой сцены.</param>
        /// <param name="hpMult">Множитель базового максимума здоровья.</param>
        /// <param name="dmgMult">Множитель урона за одну успешную атаку.</param>
        /// <param name="spdMult">Коэффициент движения; темп ходьбы следует за фактической скоростью тела.</param>
        /// <param name="rewardMult">Коэффициент монет и опыта при гибели.</param>
        /// <param name="level">Уровень противника, отображаемый над ним.</param>
        public void Compose(IEventBus events, ICameraProvider cameras, EntityRegistry<Unit> units, 
                            float hpMult, float dmgMult, float spdMult, float rewardMult, int level = 1)
        {
            // Модель здоровья не пересоздаётся вместе с жизнью врага. Её обработчики нужно снять перед
            // повторной подпиской; подписка на шину снимается в OnDisable.
            Unsubscribe();

            _events = events;
            _cameras = cameras;
            _units = units;

            // Эти значения не запрашиваются у EnemyService во время движения или расчёта награды. Они
            // сохраняются до следующей выдачи этого объекта.
            _damageMultiplier = dmgMult;
            _speedMultiplier = spdMult;
            _rewardMultiplier = rewardMult;
            _level = Mathf.Max(1, level);
            _lastAttacker = null;

            _health.Changed += OnHealthChanged;
            _health.Died += OnDied;
            _health.Damaged += OnDamaged;
            // Учитываем две группы: уже существующих бойцов найдём в реестре, все более поздние пополнения
            // сообщат о себе через UnitSpawnedEvent.
            _events?.Subscribe<UnitSpawnedEvent>(OnUnitSpawned);

            IgnoreCollisionsWithCurrentUnits();
            // У одного экземпляра должна быть только одна корутина атаки. Она сначала дожидается интервала,
            // поэтому ResetTo успевает установить здоровье до первой проверки.
            CancelBite();
            if (_attackCoroutine != null) StopCoroutine(_attackCoroutine);
            _attackCoroutine = StartCoroutine(AttackRoutine());

            _health.ResetTo(_config.HitPoints * hpMult);
        }

        /// <summary>
        /// Отключает физическое столкновение с только что появившимся бойцом, не ожидая его регистрации в
        /// списке.
        /// </summary>
        /// <param name="spawned">Сообщение с прямой ссылкой на бойца, подготовившего свои коллайдеры.</param>
        private void OnUnitSpawned(UnitSpawnedEvent spawned)
        {
            if (spawned.Unit != null) IgnoreCollisionsWith(spawned.Unit);
        }

        /// <summary>Перебирает уже зарегистрированный отряд один раз при настройке противника.</summary>
        private void IgnoreCollisionsWithCurrentUnits()
        {
            if (_units == null) return;
            var units = _units.Items;
            for (int i = 0; i < units.Count; i++)
            {
                if (units[i] != null) IgnoreCollisionsWith(units[i]);
            }
        }

        /// <summary>Исключает физические контакты для каждой пары коллайдеров врага и указанного бойца.</summary>
        /// <param name="unit">Боец с кэшированным набором собственных и дочерних коллайдеров.</param>
        private void IgnoreCollisionsWith(Unit unit)
        {
            Collider[] unitColliders = unit.Colliders;
            if (_colliders == null || unitColliders == null) return;

            // Отключаем именно конкретные пары, а не все столкновения слоя. Контакты с поверхностью
            // сохраняются, а выбор жертвы не требует OnCollisionEnter.
            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] == null) continue;
                for (int j = 0; j < unitColliders.Length; j++)
                {
                    if (unitColliders[j] != null)
                        Physics.IgnoreCollision(_colliders[i], unitColliders[j], true);
                }
            }
        }

        /// <summary>
        /// Через равные интервалы выбирает одного ближайшего живого бойца в пределах радиуса и запускает bite.
        /// Фактический урон позже применяет OnBiteImpact из импортированного клипа.
        /// </summary>
        /// <remarks>
        /// Проверка независима от цели преследования и отбрасывания. При отсутствии кандидатов интервал
        /// тратится, а не откладывается до входа в радиус. Повторный интервал не перезаписывает незавершённый удар.
        /// </remarks>
        /// <returns>Корутина Unity, ожидающая очередной интервал до отключения или явной остановки.</returns>
        private IEnumerator AttackRoutine()
        {
            // Один объект ожидания используется весь срок жизни корутины. Длительность фиксируется при
            // запуске и ограничена снизу 0,05 игровой секунды.
            var wait = new WaitForSeconds(Mathf.Max(0.05f, _attackInterval));
            while (true)
            {
                yield return wait;
                if (!IsAlive || _units == null) continue;

                // Берём актуальный состав после ожидания: прежний лидер мог погибнуть, а другой боец —
                // оказаться ближе. Сохранённую цель движения здесь не используем.
                var units = _units.Items;
                Unit target = null;
                float nearestDistanceSqr = _attackRange * _attackRange;
                for (int i = 0; i < units.Count; i++)
                {
                    Unit candidate = units[i];
                    if (candidate == null || !candidate.IsAlive) continue;

                    // Сравниваем квадраты расстояний с учётом высоты. Равенство проходит проверку, поэтому
                    // на границе допустима атака, а при ничьей выбирается последний боец.
                    float distanceSqr = (candidate.transform.position - transform.position).sqrMagnitude;
                    if (distanceSqr > nearestDistanceSqr) continue;

                    nearestDistanceSqr = distanceSqr;
                    target = candidate;
                }

                // Списание происходит только после завершения обхода. Гибель бойца может синхронно изменить
                // тот же реестр, из которого только что выбиралась цель. Анимация запускается при выборе цели,
                // а урон остаётся за impact event, чтобы не бить до контакта клипа.
                if (target != null && !_bitePending)
                {
                    _pendingBiteTarget = target;
                    _bitePending = true;
                    _biteAge = 0f;
                    _animation?.PlayAttack();
                }
            }
        }

        /// <summary>Принимает единственный удар из Zombie Biting и повторно проверяет цель и дистанцию.</summary>
        public void OnBiteImpact()
        {
            if (!_bitePending) return;
            Unit target = _pendingBiteTarget;
            CancelBite();
            if (!IsAlive || target == null || !target.IsAlive) return;

            float range = Mathf.Max(0.1f, _attackRange);
            if ((target.transform.position - transform.position).sqrMagnitude > range * range) return;
            target.TakeDamage(_config.ContactDamage * _damageMultiplier);
        }

        /// <summary>Сбрасывает незавершённый удар при выходе из state, смерти, stagger или возврате в пул.</summary>
        private void CancelBite()
        {
            _pendingBiteTarget = null;
            _bitePending = false;
            _biteAge = 0f;
        }

        private void TickBite()
        {
            if (!_bitePending) return;
            _biteAge += Time.deltaTime;
            if (_biteAge >= 0.1f && (_animation == null || !_animation.IsAttackPlaying)) CancelBite();
        }

        /// <summary>
        /// Временно заменяет обычное движение отбрасыванием. Повторный вызов в этот период не добавляет
        /// импульс и не продлевает таймер.
        /// </summary>
        /// <param name="hitDirection">Направление принятого игрового попадания в координатах мира.</param>
        /// <param name="force">Масштаб одноразового импульса физического тела.</param>
        public void ApplyStagger(Vector3 hitDirection, float force = 12f)
        {
            // Смертельный урон уже запустил анимацию гибели: отбрасывание и переключение аниматора трупу
            // больше не нужны.
            if (!IsAlive || _deathStarted) return;
            if (_isStaggered) return;

            CancelBite();
            _isStaggered = true;
            _staggerTimer = _staggerDuration;
            
            // Отключается только аниматор. Корутина проверки атак продолжает работать, а возврат к обычному
            // движению выполнит SetVelocity. Reset внутри адаптера снимает отложенную атаку.
            _animation?.SetEnabled(false);

            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;

            // Сначала нормируем исходное направление, затем убираем высоту. Для почти вертикального или
            // нулевого вектора используем направление, обратное взгляду модели.
            Vector3 knockbackDir = hitDirection.normalized;
            knockbackDir.y = 0f; 
            
            if (knockbackDir.sqrMagnitude < 0.01f) knockbackDir = -transform.forward;

            // Это разовое изменение движения. На последующих физических шагах импульс не повторяется, а
            // скорость постепенно затухает.
            _body.AddForce(knockbackDir * force, ForceMode.Impulse);
        }

        /// <summary>
        /// Подсвечивает модель на несколько кадров. Блок свойств не копирует материал и сбрасывается после
        /// затухания, поэтому пул не хранит изменённый цвет между жизнями.
        /// </summary>
        /// <param name="critical">Критическое попадание использует более яркий и длинный отклик.</param>
        public void FlashHit(bool critical)
        {
            if (_flashRenderers == null || _flashRenderers.Length == 0 || _flashBlock == null) return;

            _flashDuration = critical ? _criticalFlashDuration : _hitFlashDuration;
            _flashTimer = _flashDuration;
            _flashColor = critical ? _criticalFlashColor : _hitFlashColor;
            _flashActive = true;

            ApplyFlash(1f);
        }

        /// <summary>Уменьшает таймер вспышки и очищает блок свойств, когда она закончилась.</summary>
        private void Update()
        {
            TickBite();
            if (!_flashActive) return;

            _flashTimer -= Time.deltaTime;
            if (_flashTimer <= 0f)
            {
                ClearFlash();
                return;
            }

            ApplyFlash(_flashTimer / _flashDuration);
        }

        /// <summary>
        /// Передаёт в Animator фактическую скорость преследования. Благодаря этому темп ходьбы растёт вместе
        /// с уровнем врага, но глобальная скорость Animator не ускоряет отдельную анимацию атаки.
        /// </summary>
        private void LateUpdate()
        {
            if (_animation == null || _body == null || _config == null || !IsAlive || _isStaggered) return;

            Vector3 planarVelocity = _body.linearVelocity;
            planarVelocity.y = 0f;
            float speed = planarVelocity.magnitude;
            if (speed < 0.05f)
            {
                // Нулевой moveZ выбирает idle в Blend Tree; единичный темп не замораживает его на кадре.
                _animation.SetLocomotion(Vector2.zero);
                return;
            }

            Vector3 forward = transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            forward.Normalize();

            float reference = Mathf.Max(0.01f, _config.MoveSpeed * _speedMultiplier);
            float forwardSpeed = Vector3.Dot(planarVelocity, forward) / reference;
            float speedRatio = speed / reference;
            var move = new Vector2(0f, Mathf.Clamp(forwardSpeed, -1f, 1f));
            // До базовой скорости blend сам уменьшает долю walk. Выше базовой moveZ насыщается, а параметр
            // темпа ускоряет клип один раз. Отрицательный moveZ использует reverse-walk с timeScale = -1.
            float playbackSpeed = speedRatio > 1f ? Mathf.Clamp(speedRatio, 1f, 2f) : 1f;
            _animation.SetLocomotion(move, playbackSpeed);
        }

        /// <summary>Записывает цвет вспышки во все рендереры модели одним блоком свойств.</summary>
        /// <param name="strength">Единица в начале вспышки, ноль перед очисткой.</param>
        private void ApplyFlash(float strength)
        {
            Color color = Color.Lerp(Color.white, _flashColor, Mathf.Clamp01(strength));
            _flashBlock.SetColor("_BaseColor", color);

            for (int i = 0; i < _flashRenderers.Length; i++)
            {
                if (_flashRenderers[i] != null)
                    _flashRenderers[i].SetPropertyBlock(_flashBlock);
            }
        }

        /// <summary>Возвращает рендерерам исходные свойства материала.</summary>
        private void ClearFlash()
        {
            if (!_flashActive && _flashBlock == null) return;

            _flashActive = false;
            _flashTimer = 0f;
            if (_flashBlock == null) return;

            _flashBlock.Clear();
            if (_flashRenderers == null) return;

            for (int i = 0; i < _flashRenderers.Length; i++)
            {
                if (_flashRenderers[i] != null)
                    _flashRenderers[i].SetPropertyBlock(_flashBlock);
            }
        }

        /// <summary>Переносит врага в точку появления и гасит движение, оставшееся от предыдущей выдачи.</summary>
        /// <param name="position">Мировая позиция с уже применённым смещением спавнера.</param>
        public void MoveTo(Vector3 position)
        {
            if (_body != null)
            {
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
        /// Запускает процедурную анимацию гибели: зомби заваливается на спину, коротко лежит и уходит под
        /// землю. Вызывается после публикации <see cref="EnemyDiedEvent"/>, чтобы награды выдавались сразу,
        /// а объект вернулся в пул только после окончания анимации.
        /// </summary>
        /// <param name="onFinished">Действие, освобождающее экземпляр в пул по завершении анимации.</param>
        public void PlayDeathSequence(Action onFinished)
        {
            if (_deathStarted) return;
            _deathStarted = true;

            // Атака и полоска здоровья прекращаются сразу, независимо от длительности анимации.
            CancelBite();
            if (_attackCoroutine != null)
            {
                StopCoroutine(_attackCoroutine);
                _attackCoroutine = null;
            }
            DetachHealthBar();
            ClearFlash();

            _restoreYaw = transform.eulerAngles.y;
            _deathTransformDirty = true;
            _isStaggered = false;
            _staggerTimer = 0f;

            // Падение рисуется поворотом трансформа, поэтому физика больше не должна двигать тело.
            if (_body != null)
            {
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
                _body.isKinematic = true;
            }

            // Труп не блокирует бойцов и не попадает под лучи оружия.
            if (_colliders != null)
            {
                for (int i = 0; i < _colliders.Length; i++)
                {
                    if (_colliders[i] != null) _colliders[i].enabled = false;
                }
            }

            // Поза последнего шага фиксируется: Animator перестаёт обновлять скелет.
            _animation?.SetEnabled(false);

            _deathRoutine = StartCoroutine(DeathRoutine(onFinished));
        }

        /// <summary>
        /// Последовательно заваливает модель на спину с ускорением, слегка отыгрывает назад после удара
        /// о землю, выдерживает паузу и проваливает труп под землю.
        /// </summary>
        /// <param name="onFinished">Действие, освобождающее экземпляр в пул.</param>
        private IEnumerator DeathRoutine(Action onFinished)
        {
            const float FallAngle = 88f;
            const float SettleAngle = 84f;
            const float SettleDuration = 0.16f;

            // Зомби падает спиной в сторону, противоположную текущему взгляду.
            Vector3 fallDirection = -transform.forward;
            fallDirection.y = 0f;
            if (fallDirection.sqrMagnitude < 0.0001f) fallDirection = Vector3.forward;
            fallDirection.Normalize();

            // Ось «вправо» относительно направления падения: поворот вокруг неё опрокидывает модель.
            Vector3 fallAxis = Vector3.Cross(Vector3.up, fallDirection);
            Quaternion startRotation = transform.rotation;
            Vector3 startPosition = transform.position;

            float elapsed = 0f;
            while (elapsed < _deathFallDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / _deathFallDuration);
                // Квадратичное ускорение имитирует свободное падение без физического ragdoll.
                float fall = progress * progress;
                SetFallPose(startRotation, startPosition, fallDirection, fallAxis, FallAngle * fall, fall);
                yield return null;
            }

            // Небольшой отыгрыш назад после удара о землю.
            elapsed = 0f;
            while (elapsed < SettleDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / SettleDuration);
                float angle = Mathf.Lerp(FallAngle, SettleAngle, Mathf.SmoothStep(0f, 1f, progress));
                SetFallPose(startRotation, startPosition, fallDirection, fallAxis, angle, 1f);
                yield return null;
            }

            if (_deathLingerDuration > 0f)
                yield return new WaitForSeconds(_deathLingerDuration);

            Vector3 liePosition = transform.position;
            elapsed = 0f;
            while (elapsed < _deathSinkDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / _deathSinkDuration);
                transform.position = liePosition + Vector3.down * (_deathSinkDepth * progress);
                yield return null;
            }

            transform.position = liePosition + Vector3.down * _deathSinkDepth;

            // Ссылка очищается до вызова: освобождение в пул отключает объект и вызывает OnDisable,
            // который не должен пытаться остановить уже завершённую корутину.
            _deathRoutine = null;
            onFinished?.Invoke();
        }

        /// <summary>Ставит модель в точку падения с заданным углом наклона и сдвигом вперёд.</summary>
        /// <param name="startRotation">Поворот до начала падения.</param>
        /// <param name="startPosition">Позиция до начала падения.</param>
        /// <param name="direction">Направление падения по горизонтали.</param>
        /// <param name="axis">Мировая ось вращения.</param>
        /// <param name="angle">Текущий угол наклона в градусах.</param>
        /// <param name="slide">Доля пройденного смещения вперёд, 0…1.</param>
        private void SetFallPose(
            Quaternion startRotation,
            Vector3 startPosition,
            Vector3 direction,
            Vector3 axis,
            float angle,
            float slide)
        {
            transform.SetPositionAndRotation(
                startPosition + direction * (_deathSlideDistance * slide),
                Quaternion.AngleAxis(angle, axis) * startRotation);
        }

        /// <summary>
        /// Возвращает поворот, масштаб и коллайдеры, изменённые анимацией гибели, при повторной выдаче
        /// экземпляра из пула.
        /// </summary>
        private void RestoreDeathTransform()
        {
            _deathStarted = false;
            if (!_deathTransformDirty) return;
            _deathTransformDirty = false;

            transform.rotation = Quaternion.Euler(0f, _restoreYaw, 0f);
            transform.localScale = _initialScale;

            if (_colliders == null) return;
            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null) _colliders[i].enabled = true;
            }
        }

        /// <summary>Делает один ограниченный шаг поворота к цели преследования.</summary>
        /// <param name="worldPosition">Мировая позиция бойца; высоту отбрасывает <c>Facing</c>.</param>
        public void LookAt(Vector3 worldPosition) => _facing.RotateTowards(worldPosition);

        /// <summary>Поворачивает противника на один шаг к исходному курсу 90° вокруг Y.</summary>
        public void ResetFacing() => _facing.SetYaw(90f);

        /// <summary>
        /// Принимает команду преследования на каждом физическом шаге. В обычном состоянии меняет скорость по
        /// XZ, во время отбрасывания обрабатывает его таймер вместо команды.
        /// </summary>
        /// <param name="velocity">
        /// Желаемая скорость до учёта уровня противника. Компонента Y команды не применяется.
        /// </param>
        public void SetVelocity(Vector3 velocity)
        {
            if (_isStaggered)
            {
                // Таймер привязан к вызовам этого метода. Даже когда преследование запрашивает остановку,
                // продолжаем отсчитывать шаги и гасить горизонтальную скорость.
                _staggerTimer -= Time.fixedDeltaTime;
                
                // После каждого шага остаётся 88% горизонтальной составляющей. Вертикальную скорость
                // оставляем физическому движку.
                Vector3 staggerVelocity = _body.linearVelocity;
                staggerVelocity.x *= 0.88f;
                staggerVelocity.z *= 0.88f;
                _body.linearVelocity = staggerVelocity;

                // На последнем шаге выравниваем модель и возвращаем анимацию. Новая команда преследования
                // будет принята только при следующем вызове.
                if (_staggerTimer <= 0f)
                {
                    _isStaggered = false;
                    _animation?.SetEnabled(true);
                    
                    transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
                    _body.angularVelocity = Vector3.zero;
                }
                
                return;
            }

            // Масштабируем команду только один раз, уже после выбора направления. Скорость падения или
            // контакта с поверхностью не зависит от уровня врага.
            Vector3 currentVelocity = _body.linearVelocity;
            Vector3 planarVelocity = velocity * _speedMultiplier;
            _body.linearVelocity = new Vector3(planarVelocity.x, currentVelocity.y, planarVelocity.z);
        }

        /// <summary>
        /// Создаёт полоску на текущую жизнь противника, если она ещё не прикреплена и передана фабрика.
        /// </summary>
        /// <param name="factory">Фабрика, связывающая префаб UI, цель проекции, модель здоровья и камеру.</param>
        public void AttachHealthBar(IHealthBarFactory factory)
        {
            if (_healthBarInstance != null || factory == null) return;

            // Фабрика может отклонить некорректный префаб. Сохраняем объект лишь при успешной привязке,
            // чтобы повторная попытка оставалась возможной.
            _healthBar = factory.Create(_healthBarPrefab, transform, _health, _cameras, _level);
            _healthBarInstance = _healthBar != null ? _healthBar.gameObject : null;
        }

        /// <summary>
        /// Запрашивает уничтожение отдельного объекта UI и очищает обе ссылки. Повторный вызов не создаёт
        /// новых действий.
        /// </summary>
        public void DetachHealthBar()
        {
            if (_healthBarInstance != null) Destroy(_healthBarInstance);

            _healthBarInstance = null;
            _healthBar = null;
        }

        /// <summary>Обновляет уже привязанную полоску. Сама полоска также слушает изменения модели.</summary>
        /// <param name="health">Состояние после сброса или изменения здоровья.</param>
        private void OnHealthChanged(Health health) => _healthBar?.Refresh(health);

        /// <summary>
        /// Рассчитывает награды с коэффициентом этой выдачи и отправляет их вместе со ссылкой на погибшего
        /// противника.
        /// </summary>
        /// <param name="health">
        /// Модель с нулевым остатком HP; награды не зависят от величины последнего удара.
        /// </param>
        private void OnDied(Health health) 
        {
            int baseMoney = _config.BaseMoneyReward;
            float baseExp = _config.BaseExpReward; 

            // Обе величины округляются независимо. Опыт дальше передаётся как float, а к деньгам отдельный
            // сервис ещё применит множитель дохода игрока.
            int finalMoney = Mathf.RoundToInt(baseMoney * _rewardMultiplier);
            float finalExp = Mathf.RoundToInt(baseExp * _rewardMultiplier);
            
            // Передаём готовые числа и позицию, потому что один из слушателей прямо во время этой публикации
            // уберёт противника из реестра и вернёт его в пул.
            _events?.Publish(new EnemyDiedEvent(this, finalMoney, finalExp, transform.position, _lastAttacker)); 
        }

        /// <summary>
        /// Завершает атаку, освобождает UI и снимает подписки на шину и локальную модель перед повторным
        /// использованием.
        /// </summary>
        private void OnDisable()
        {
            CancelBite();
            if (_attackCoroutine != null)
            {
                StopCoroutine(_attackCoroutine);
                _attackCoroutine = null;
            }

            // Объект вернули в пул до конца анимации (например, при сбросе сцены): корутина не должна
            // продолжать двигать уже неактивный трансформ.
            if (_deathRoutine != null)
            {
                StopCoroutine(_deathRoutine);
                _deathRoutine = null;
            }

            ClearFlash();
            _animation?.SetEnabled(false);

            // Пул мог снять полоску ещё до SetActive(false). Повторный вызов безопасен и покрывает
            // отключение объекта не через пул.
            DetachHealthBar();
            _events?.Unsubscribe<UnitSpawnedEvent>(OnUnitSpawned);
            Unsubscribe();
        }

        /// <summary>
        /// Снимает только локальные делегаты модели здоровья. Подписка на новых бойцов снимается отдельно.
        /// </summary>
        private void Unsubscribe()
        {
            _health.Changed -= OnHealthChanged;
            _health.Died -= OnDied;
            _health.Damaged -= OnDamaged;
        }

        /// <summary>
        /// Получает фактическую потерю HP, но сам не создаёт число урона: этим занимается
        /// <c>UnitWeaponHitHandler</c> до вызова <c>TakeDamage</c>.
        /// </summary>
        /// <param name="health">Пострадавшая модель здоровья.</param>
        /// <param name="amount">Реально списанные HP, которые могут быть меньше рассчитанного урона.</param>
        private void OnDamaged(Health health, float amount)
        {
            // Ещё одна публикация здесь создала бы дублирующую надпись. Признак критического попадания
            // известен обработчику луча, а не модели Health.
        }
    }
}