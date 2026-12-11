using System;
using System.Collections.Generic;
using Game.Configs;
using Game.Core.Entities;
using Game.Core.Events;
using Game.Core.Motion;
using Game.Core.Pooling;
using Game.Events;
using Game.UI.HealthBar;
using Game.Upgrades;
using Game.Weapons;
using UnityEngine;

namespace Game.Units
{
    /// <summary>
    /// Сервис отряда: владеет пулом и списком юнитов, ведёт их реестр.
    /// Реагирует на <see cref="UnitDiedEvent"/> и сообщает об изменении состава.
    /// Не знает о вводе, врагах и бонусах.
    /// </summary>
    public sealed class UnitService : MonoBehaviour, IUnitService
    {
        [SerializeField] private Unit _unitPrefab;
        [SerializeField] private UnitConfig _unitConfig;
        [SerializeField] private PlayerConfig _playerConfig;
        [SerializeField] private Transform _unitsParent;
        [SerializeField] private Vector3 _firstSpawnOffset = new(0.3f, 0f, 0.4f);

        private readonly List<Unit> _units = new();

        private EntityRegistry<Unit> _registry;
        private PrefabPool<Unit> _pool;
        private UnitPlacement _placement;
        private IEventBus _events;
        private IWeaponHitHandler _weaponHitHandler;
        private Vector3 _lastLeaderDirection = Vector3.right;

        public IReadOnlyList<Unit> Units => _units;
        public Unit MainUnit => _units.Count > 0 ? _units[0] : null;
        public int Count => _units.Count;
        public int Max => _playerConfig.MaxUnits;
        public bool HasFreeSlot => Count < Max;

        public event Action Changed;
        private PlayerUpgrades _upgrades;

       [SerializeField] private GameObject _healthBarPrefab;
        private ICameraProvider _cameras;
        private IHealthBarFactory _healthBarFactory;
        private readonly Dictionary<Unit, HealthBarView> _healthBars = new();

        public void Compose(
            IEventBus events,
            EntityRegistry<Unit> registry,
            IWeaponHitHandler weaponHitHandler,
            PlayerUpgrades upgrades,
            IHealthBarFactory healthBarFactory,
            ICameraProvider cameras)
        {
            Dispose();

            _events = events;
            _registry = registry;
            _weaponHitHandler = weaponHitHandler;
             _cameras = cameras;
            _healthBarFactory = healthBarFactory;
            _upgrades = upgrades;
            _placement = new UnitPlacement(_unitConfig, _firstSpawnOffset);
           
            Transform parent = _unitsParent != null ? _unitsParent : transform;
            _pool = new PrefabPool<Unit>(_unitPrefab, parent);

            _events.Subscribe<UnitDiedEvent>(OnUnitDied);
            _events.Subscribe<LevelUpEvent>(OnLevelUp);
        }

        private void FixedUpdate()
        {
            if (_units.Count < 2) return;

            Unit leader = _units[0];
            if (leader == null || leader.Body == null) return;

            Vector3 leaderVelocity = leader.Body.linearVelocity;
            leaderVelocity.y = 0f;
            if (leaderVelocity.sqrMagnitude > 0.01f)
                _lastLeaderDirection = leaderVelocity.normalized;

            float spacing = Mathf.Max(1.2f, _unitConfig.UnitRadius * 2f + 0.25f);
            float followSpeed = Mathf.Max(0.1f, _playerConfig.MoveSpeed);
            const float arrivalDistance = 0.08f;

            for (int i = 1; i < _units.Count; i++)
            {
                Unit follower = _units[i];
                if (follower == null || follower.Body == null || !follower.IsAlive) continue;

                Vector3 targetPosition = leader.transform.position - _lastLeaderDirection * (spacing * i);
                Vector3 offset = targetPosition - follower.transform.position;
                offset.y = 0f;

                Vector3 velocity = follower.Body.linearVelocity;
                if (offset.sqrMagnitude <= arrivalDistance * arrivalDistance)
                {
                    velocity.x = 0f;
                    velocity.z = 0f;
                }
                else
                {
                    Vector3 followVelocity = offset.normalized * followSpeed;
                    velocity.x = followVelocity.x;
                    velocity.z = followVelocity.z;
                }

                follower.Body.linearVelocity = velocity;
            }
        }

        private void OnLevelUp(LevelUpEvent e)
        {
            _upgrades.ApplyLevel(e.NewLevel);
            
            for (int i = 0; i < _units.Count; i++)
            {
                _units[i].UpdateStats(_upgrades);
            }
        }

        public Unit Spawn(Vector3 origin)
        {
            if (!HasFreeSlot)
            {
                Debug.LogWarning($"[{nameof(UnitService)}] Достигнут лимит отряда ({Max})");
                return null;
            }

            if (_pool == null || _unitPrefab == null)
            {
                Debug.LogWarning($"[{nameof(UnitService)}] Пул юнитов не инициализирован");
                return null;
            }

            Unit unit = _pool.Get();
            unit.MoveTo(_placement.FindFreePosition(_units, origin));
            unit.Compose(_events, _weaponHitHandler, _upgrades);

            _units.Add(unit);
            _registry.Add(unit);

            if(_healthBarFactory != null || _healthBarPrefab != null)
            {
                HealthBarView bar = _healthBarFactory.Create(_healthBarPrefab, unit.transform, unit.Health, _cameras);
            }

            Changed?.Invoke();

            return unit;
        }

        public void Remove(Unit unit)
        {
            if (unit == null) return;
            if (!_units.Remove(unit)) return;
            
            if (_healthBars.TryGetValue(unit, out HealthBarView bar))
            {
                if (bar != null) Destroy(bar.gameObject);
                _healthBars.Remove(unit);
            }

            _registry.Remove(unit);
            _pool.Release(unit);
            Changed?.Invoke();

             if (_units.Count == 0 && _events != null)
            {
                _events.Publish(new GameOverEvent());
            }
        }

        public void RemoveRange(int count)
        {
            for (int i = 0; i < count && _units.Count > 0; i++)
            {
                Remove(_units[^1]);
            }
        }

        private void OnUnitDied(UnitDiedEvent died) => Remove(died.Unit);

        public void Dispose()
        {
            _events?.Unsubscribe<UnitDiedEvent>(OnUnitDied);
            _events?.Unsubscribe<LevelUpEvent>(OnLevelUp);

            foreach (var bar in _healthBars.Values)
                if (bar != null) Destroy(bar.gameObject);
            _healthBars.Clear();

            if(_pool != null)
            {
                 for (int i = _units.Count - 1; i >= 0; i--)
                 {
                     _pool.Release(_units[i]);
                 }
            }

            _units.Clear();
            _registry?.Clear();
            _events = null;
        }

        private void OnDestroy() => Dispose();
    }
}
