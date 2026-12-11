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
    /// Представление юнита. Отвечает только за себя: здоровье, анимацию, поворот и оружие.
    /// О смерти сообщает событием, не зная о пуле и сервисах.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Unit : MonoBehaviour
    {
        [SerializeField] private UnitConfig _config;
        [SerializeField] private Rigidbody _body;
        [SerializeField] private Animator _animator;
        [SerializeField] private UnitWeapon _weapon;
        [SerializeField, Min(0f)] private float _modelYawOffset;
        [SerializeField] private float _idleYaw = -53.464f;

        private static readonly int HorizontalMoveHash = Animator.StringToHash("horisontalMove");

        private readonly Health _health = new();

        private Facing _facing;
        private Collider[] _colliders;
        private IEventBus _events;

        public Health Health => _health;
        public Rigidbody Body => _body;
        public Collider[] Colliders => _colliders;
        public UnitConfig Config => _config;
        public bool IsAlive => _health.IsAlive;
        public Vector3 FormationOffset { get; set; }
        public bool HasTarget { get; set; }

        private float _currentMoveSpeed;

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
        /// Внедрение зависимостей от сервиса, который владеет юнитом.
        /// </summary>
        public void Compose(IEventBus events, IWeaponHitHandler weaponHitHandler, PlayerUpgrades upgrades)
        {
            Unsubscribe();

            _events = events;

            _health.Changed += OnHealthChanged;
            _health.Died += OnDied;
            _health.Damaged += OnDamaged;
             float maxHp = _config.HitPoints * upgrades.HealthMultiplier;
            _health.ResetTo(maxHp);

            _currentMoveSpeed = _config.MoveSpeed * upgrades.MoveSpeedMultiplier;

            _weapon?.Compose(weaponHitHandler, upgrades);

            _events.Publish(new UnitSpawnedEvent(this));

            _events.Publish(new UnitHealthChangedEvent(this, _health.Current, _health.Max));
        }

        public void MoveToward(Vector3 worldTarget)
        {
            if (_body == null) return;

            Vector3 toTarget = worldTarget - _body.position;
            toTarget.y = 0f;

            float stopDist = _config.UnitRadius; 
            Vector3 velocity = _body.linearVelocity;

            if (toTarget.sqrMagnitude <= stopDist * stopDist)
            {
                velocity.x = 0f;
                velocity.z = 0f;
                _body.linearVelocity = velocity;
                return;
            }

            Vector3 dir = toTarget.normalized;
            
            velocity.x = dir.x * _currentMoveSpeed;
            velocity.z = dir.z * _currentMoveSpeed;
            _body.linearVelocity = velocity;
        }

        public void UpdateStats(PlayerUpgrades upgrades)
        {
            if (!IsAlive) return;
            
            float newMaxHp = _config.HitPoints * upgrades.HealthMultiplier;
            _health.SetMax(newMaxHp);

            _currentMoveSpeed = _config.MoveSpeed * upgrades.MoveSpeedMultiplier;
        
        }

        private void OnDamaged(Health health, float amount)
        {
            bool isCritical = amount >= Mathf.CeilToInt(_health.Max * 0.3f);   // крит = ≥30% HP
            _events?.Publish(new DamageNumberEvent(
                transform.position + Vector3.up * 1.2f,
                amount,
                isCritical));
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

        /// <summary>
        /// Получить урон. Владелец юнита (сервис/поведение) решает, кто и за что бьёт.
        /// </summary>
        public void TakeDamage(float amount) => _health.TakeDamage(amount);

        public void FaceTowards(Vector3 worldPosition) => _facing.RotateTowards(worldPosition, _modelYawOffset);

        public void ResetFacing() => _facing.SetYaw(_idleYaw);

        private void Update()
        {
            if (_animator == null || _body == null) return;

            Vector3 planarVelocity = _body.linearVelocity;
            planarVelocity.y = 0f;

            float speed = planarVelocity.magnitude;

            // Если скорость очень маленькая, принудительно обнуляем её для аниматора
            // 0.1f — это примерный порог. Если анимация всё равно дергается, увеличь до 0.15f или 0.2f
            if (speed < 0.1f)
            {
                speed = 0f;
            }

            _animator.SetFloat(HorizontalMoveHash, speed);
        }

        private void OnHealthChanged(Health health)
        {
            _events.Publish(new UnitHealthChangedEvent(this, health.Current, health.Max));
        }

        private void OnDied(Health health) => _events?.Publish(new UnitDiedEvent(this));

        private void OnDisable() => Unsubscribe();

        private void Unsubscribe()
        {
            _health.Changed -= OnHealthChanged;
            _health.Died -= OnDied;
            _health.Damaged -= OnDamaged;
        }
    }
}
