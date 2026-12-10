using Game.Configs;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Events;
using Game.Core.Motion;
using Game.Events;
using Game.UI.HealthBar;
using Game.Units;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Представление врага: здоровье, визуал и поворот.
    /// Цели ищет поведение, движение задаёт сервис, смерть объявляется событием.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Enemy : MonoBehaviour
    {
        [SerializeField] private EnemyConfig _config;
        [SerializeField] private Rigidbody _body;
        [SerializeField] private GameObject _healthBarPrefab;

        [SerializeField] private Animator _animator;

        private readonly Health _health = new();

        private Facing _facing;
        private IEventBus _events;
        private EntityRegistry<Unit> _units;
        private ICameraProvider _cameras;
        private HealthBarView _healthBar;
        private GameObject _healthBarInstance;

        public Health Health => _health;
        public Rigidbody Body => _body;
        public EnemyConfig Config => _config;
        public bool IsAlive => _health.IsAlive;

        private float _damageMultiplier = 1f;
        private float _speedMultiplier = 1f;

        private float _rewardMultiplier = 1f;

        private void Awake() => _facing = new Facing(transform);

        public void Compose(IEventBus events, ICameraProvider cameras, EntityRegistry<Unit> units, float hpMult, float dmgMult, float spdMult, float rewardMult)
        {
            Unsubscribe();

            _events = events;
            _cameras = cameras;
            _units = units;

            _damageMultiplier = dmgMult;
            _speedMultiplier = spdMult;
            _rewardMultiplier = rewardMult; 

            _health.Changed += OnHealthChanged;
            _health.Died += OnDied;
            _health.Damaged += OnDamaged;

            _health.ResetTo(_config.HitPoints * hpMult);

             if (_animator != null)
            {
                _animator.speed = _speedMultiplier;
            }
        }

        public void MoveTo(Vector3 position) => transform.position = position;

        public void LookAt(Vector3 worldPosition) => _facing.RotateTowards(worldPosition);

        public void ResetFacing() => _facing.SetYaw(90f);

        public void SetVelocity(Vector3 velocity) => _body.linearVelocity = velocity * _speedMultiplier;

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

        private void OnCollisionEnter(Collision other)
        {
            if (_units == null) return;
            if (!_units.TryGetOwner(other.gameObject, out Unit unit)) return;

            float actualDamage = _config.ContactDamage * _damageMultiplier;
            unit.TakeDamage(actualDamage);
        }

        private void OnHealthChanged(Health health) => _healthBar?.Refresh(health);

        private void OnDied(Health health) {
            int baseMoney = 20;
            float baseExp = 60; 

            int finalMoney = Mathf.RoundToInt(baseMoney * _rewardMultiplier);
            float finalExp = Mathf.RoundToInt(baseExp * _rewardMultiplier);
            _events?.Publish(new EnemyDiedEvent(this, finalMoney, finalExp)); 
        }

        private void OnDisable()
        {
            DetachHealthBar();
            Unsubscribe();
        }

        private void Unsubscribe()
        {
            _health.Changed -= OnHealthChanged;
            _health.Died -= OnDied;
            _health.Damaged -= OnDamaged;
        }

        private void OnDamaged(Health health, float amount)
        {
            _events?.Publish(new DamageNumberEvent(
                transform.position + Vector3.up * 1.2f, 
                amount,               
                isCritical: amount >= health.Max * 0.3f
            ));
        }
    }
}
