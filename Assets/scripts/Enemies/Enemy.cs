using Game.Configs;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Events;
using Game.Core.Motion;
using Game.Events;
using Game.UI.HealthBar;
using Game.Units;
using System.Collections;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Представление врага: здоровье, визуал, поворот и физические эффекты (стаггер).
    /// Цели ищет поведение (EnemyChaseBehaviour), движение задаёт сервис.
    /// Смерть объявляется через события.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Enemy : MonoBehaviour
    {
        [Header("Настройки")]
        [SerializeField] private EnemyConfig _config;
        [SerializeField] private Rigidbody _body;
        [SerializeField] private GameObject _healthBarPrefab;
        [SerializeField] private Animator _animator;
        [SerializeField, Min(0.1f)] private float _attackRange = 1.4f;
        [SerializeField, Min(0.05f)] private float _attackInterval = 1f;

        // Чистая логика здоровья (без Unity)
        private readonly Health _health = new();
        
        // Вспомогательный класс для поворота
        private Facing _facing;

        // Внедряемые зависимости
        private IEventBus _events;
        private EntityRegistry<Unit> _units;
        private ICameraProvider _cameras;
        
        // Ссылки на UI полоски здоровья
        private HealthBarView _healthBar;
        private GameObject _healthBarInstance;

        // Множители, которые приходят из EnemyService в зависимости от уровня игрока
        private float _damageMultiplier = 1f;
        private float _speedMultiplier = 1f;
        private float _rewardMultiplier = 1f;

        // --- СОСТОЯНИЕ СТАГГЕРА (РЭГДОЛЛА) ---
        private bool _isStaggered = false;
        private float _staggerTimer = 0f;
        private readonly float _staggerDuration = 1f;
        private Collider[] _colliders;
        private Coroutine _attackCoroutine;

        public Health Health => _health;
        public Rigidbody Body => _body;
        public EnemyConfig Config => _config;
        public bool IsAlive => _health.IsAlive;
        public float AttackRange => _attackRange;

        private void Awake()
        {
            if (_body == null) _body = GetComponent<Rigidbody>();
            _colliders = GetComponentsInChildren<Collider>();
            _facing = new Facing(transform, body: _body);
            ConfigureBody();
        }

        private void OnEnable()
        {
            ConfigureBody();
            if (_body == null) return;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _isStaggered = false;
            _staggerTimer = 0f;
            if (_animator != null) _animator.enabled = true;
        }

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
        /// Инициализация врага при спавне из пула.
        /// Принимает множители сложности.
        /// </summary>
        public void Compose(IEventBus events, ICameraProvider cameras, EntityRegistry<Unit> units, 
                            float hpMult, float dmgMult, float spdMult, float rewardMult)
        {
            Unsubscribe(); // Защита от двойной подписки

            _events = events;
            _cameras = cameras;
            _units = units;

            // Сохраняем множители
            _damageMultiplier = dmgMult;
            _speedMultiplier = spdMult;
            _rewardMultiplier = rewardMult; 

            // Подписываемся на события здоровья
            _health.Changed += OnHealthChanged;
            _health.Died += OnDied;
            _health.Damaged += OnDamaged;
            _events?.Subscribe<UnitSpawnedEvent>(OnUnitSpawned);

            IgnoreCollisionsWithCurrentUnits();
            if (_attackCoroutine != null) StopCoroutine(_attackCoroutine);
            _attackCoroutine = StartCoroutine(AttackRoutine());

            // Сбрасываем здоровье с учетом уровня
            _health.ResetTo(_config.HitPoints * hpMult);

            // Ускоряем анимацию в зависимости от множителя скорости
            if (_animator != null)
            {
                _animator.speed = _speedMultiplier;
            }
        }

        private void OnUnitSpawned(UnitSpawnedEvent spawned)
        {
            if (spawned.Unit != null) IgnoreCollisionsWith(spawned.Unit);
        }

        private void IgnoreCollisionsWithCurrentUnits()
        {
            if (_units == null) return;
            var units = _units.Items;
            for (int i = 0; i < units.Count; i++)
            {
                if (units[i] != null) IgnoreCollisionsWith(units[i]);
            }
        }

        private void IgnoreCollisionsWith(Unit unit)
        {
            Collider[] unitColliders = unit.Colliders;
            if (_colliders == null || unitColliders == null) return;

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

        private IEnumerator AttackRoutine()
        {
            var wait = new WaitForSeconds(Mathf.Max(0.05f, _attackInterval));
            while (true)
            {
                yield return wait;
                if (!IsAlive || _units == null) continue;

                var units = _units.Items;
                Unit target = null;
                float nearestDistanceSqr = _attackRange * _attackRange;
                for (int i = 0; i < units.Count; i++)
                {
                    Unit candidate = units[i];
                    if (candidate == null || !candidate.IsAlive) continue;

                    float distanceSqr = (candidate.transform.position - transform.position).sqrMagnitude;
                    if (distanceSqr > nearestDistanceSqr) continue;

                    nearestDistanceSqr = distanceSqr;
                    target = candidate;
                }

                if (target != null)
                    target.TakeDamage(_config.ContactDamage * _damageMultiplier);
            }
        }

        /// <summary>
        /// Вызывается хит-хендлером при попадании пули.
        /// Откидывает врага назад и запускает анимацию пошатывания.
        /// </summary>
        public void ApplyStagger(float force = 8f)
        {
            if (_isStaggered) return; // Если уже в стане — игнорируем новый пинок

            _isStaggered = true;
            _staggerTimer = _staggerDuration;
            
            // Отключаем аниматор, чтобы он не боролся с физикой
            if (_animator != null) _animator.enabled = false;

            // Сбрасываем текущую скорость перед толчком
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;

            // 1. Направление строго назад по локальной оси Z (вперед - это +Z, значит назад - это -Z)
            Vector3 knockbackDir = -transform.forward;
            
            // 2. Обнуляем Y, чтобы врага не подкидывало вверх, а он скользил по полу
            knockbackDir.y = 0f; 
            knockbackDir.Normalize();

            // 3. Толкаем назад (ForceMode.Impulse дает мгновенный толчок)
            _body.AddForce(knockbackDir * force, ForceMode.Impulse);
            
            // Наклон корпуса заблокирован физическими ограничениями: сохраняем устойчивую стойку.
        }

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

        public void LookAt(Vector3 worldPosition) => _facing.RotateTowards(worldPosition);

        public void ResetFacing() => _facing.SetYaw(90f);

        /// <summary>
        /// Вызывается из EnemyChaseBehaviour каждый физический кадр, чтобы задать скорость.
        /// Если враг в стаггере — мы игнорируем приказ и управляем им сами.
        /// </summary>
        public void SetVelocity(Vector3 velocity)
        {
            if (_isStaggered)
            {
                _staggerTimer -= Time.fixedDeltaTime;
                
                // Сохраняем физическую устойчивость во время оглушения; скорость затухает естественно.
                Vector3 staggerVelocity = _body.linearVelocity;
                staggerVelocity.x *= 0.92f;
                staggerVelocity.z *= 0.92f;
                _body.linearVelocity = staggerVelocity;

                // Если время стана вышло — возвращаем контроль
                if (_staggerTimer <= 0f)
                {
                    _isStaggered = false;
                    
                    if (_animator != null) _animator.enabled = true;
                    
                    // Выравниваем врага строго вертикально, чтобы он снова стоял ровно
                    transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
                    _body.angularVelocity = Vector3.zero;
                }
                
                return; // Выходим, чтобы не дать EnemyChaseBehaviour двигать его
            }

            // Обычное движение, если он не в стане (умножаем на скорость от уровня)
            Vector3 currentVelocity = _body.linearVelocity;
            Vector3 planarVelocity = velocity * _speedMultiplier;
            _body.linearVelocity = new Vector3(planarVelocity.x, currentVelocity.y, planarVelocity.z);
        }

        /// <summary>
        /// Создаёт полоску здоровья через сервис UI — сам враг не ищет компоненты.
        /// </summary>
        public void AttachHealthBar(IHealthBarFactory factory)
        {
            if (_healthBarInstance != null || factory == null) return;

            _healthBar = factory.Create(_healthBarPrefab, transform, _health, _cameras);
            _healthBarInstance = _healthBar != null ? _healthBar.gameObject : null;
        }

        public void DetachHealthBar()
        {
            if (_healthBarInstance != null) Destroy(_healthBarInstance);

            _healthBarInstance = null;
            _healthBar = null;
        }

        private void OnHealthChanged(Health health) => _healthBar?.Refresh(health);

        /// <summary>
        /// Вызывается при смерти. Рассчитывает награду с учетом множителя сложности.
        /// </summary>
        private void OnDied(Health health) 
        {
            // Базовые значения (можно потом вынести в EnemyConfig)
            int baseMoney = 20;
            float baseExp = 60; 

            // Применяем множитель и округляем
            int finalMoney = Mathf.RoundToInt(baseMoney * _rewardMultiplier);
            float finalExp = Mathf.RoundToInt(baseExp * _rewardMultiplier);
            
            _events?.Publish(new EnemyDiedEvent(this, finalMoney, finalExp)); 
        }

        private void OnDisable()
        {
            if (_attackCoroutine != null)
            {
                StopCoroutine(_attackCoroutine);
                _attackCoroutine = null;
            }

            DetachHealthBar();
            _events?.Unsubscribe<UnitSpawnedEvent>(OnUnitSpawned);
            Unsubscribe();
        }

        private void Unsubscribe()
        {
            _health.Changed -= OnHealthChanged;
            _health.Died -= OnDied;
            _health.Damaged -= OnDamaged;
        }

        /// <summary>
        /// Вызывается при получении урона. Публикует событие для спавна чисел урона.
        /// </summary>
        private void OnDamaged(Health health, float amount)
        {
            _events?.Publish(new DamageNumberEvent(
                transform.position + Vector3.up * 1.2f, // Спавним число над головой
                amount,               
                isCritical: amount >= health.Max * 0.3f // Крит, если урон >= 30% от макс. ХП
            ));
        }
    }
}