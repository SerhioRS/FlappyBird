using System.Collections.Generic;
using Game.Configs;
using Game.Core;
using Game.Units;
using UnityEngine;

namespace Game.Player
{
    public sealed class UnitService : MonoBehaviour
    {
        [SerializeField] private Unit _unitPrefab;
        [SerializeField] private PlayerConfig _playerConfig;
        [SerializeField] private Transform _unitsParent;
        [SerializeField] private Vector3 _firstSpawnOffset = new(0.3f, 0f, 0.4f);
        [SerializeField] private UnitConfig _unitConfig;
        [SerializeField, Min(0)] private int _startingUnits = 6;

        private const float GoldenAngle = 2.39996323f;

        private readonly List<Unit> _units = new();
        private PrefabPool<Unit> _pool;
        private GameEvents _events;
        private Transform _anchor;
        private bool _subscribed;
        private bool _isResetting;

        public IReadOnlyList<Unit> Units => _units;
        public int Count => _units.Count;
        public int Max => _playerConfig.MaxUnits;

        private void Awake()
        {
            Transform parent = _unitsParent != null ? _unitsParent : transform;
            _pool = new PrefabPool<Unit>(_unitPrefab, parent);
        }

        public void Initialize(GameEvents events, Transform anchor)
        {
            Unsubscribe();
            _events = events;
            _anchor = anchor;
            Subscribe();
        }

        private void OnEnable() => Subscribe();

        private void OnDisable() => Unsubscribe();

        private void OnDestroy() => Unsubscribe();

        private void Subscribe()
        {
            if (_events == null || _subscribed) return;
            _subscribed = true;
            _events.GameStarted += OnGameStarted;
            _events.UnitDied += OnUnitDied;
            _events.ArmyChangeRequested += OnArmyChangeRequested;
        }

        private void Unsubscribe()
        {
            if (_events == null || !_subscribed) return;
            _subscribed = false;
            _events.GameStarted -= OnGameStarted;
            _events.UnitDied -= OnUnitDied;
            _events.ArmyChangeRequested -= OnArmyChangeRequested;
        }

        private void OnGameStarted() => ResetArmy();

        private void OnUnitDied(Unit unit) => Remove(unit);

        private void OnArmyChangeRequested(ArmyChangeRequest request)
        {
            if (request.Amount > 0)
            {
                int count = Mathf.Min(request.Amount, Max - Count);
                for (int i = 0; i < count; i++) Spawn();
                PublishArmyChanged();
                return;
            }

            if (request.Amount >= 0) return;

            int removeCount = Mathf.Min(Mathf.Abs(request.Amount), Count);
            for (int i = 0; i < removeCount; i++) Remove(_units[^1]);
            PublishArmyChanged();
        }

        private void ResetArmy()
        {
            _isResetting = true;
            for (int i = _units.Count - 1; i >= 0; i--) Remove(_units[i]);
            _isResetting = false;

            int count = Mathf.Clamp(_startingUnits, 0, Max);
            for (int i = 0; i < count; i++) Spawn();
            PublishArmyChanged();
        }

        private Unit Spawn()
        {
            if (_unitPrefab == null || Count >= Max) return null;

            Unit unit = _pool.Get();
            Vector3 offset = GetFormationOffset(Count);
            unit.transform.SetPositionAndRotation(
                _anchor.position + offset, Quaternion.Euler(0f, -90f, 0f));
            unit.Initialize(_events, _anchor, offset, _unitConfig);
            _units.Add(unit);
            return unit;
        }

        private void Remove(Unit unit)
        {
            if (unit == null || !_units.Remove(unit)) return;

            _pool.Release(unit);
            RefreshFormation();
            if (!_isResetting) PublishArmyChanged();
        }

        private void RefreshFormation()
        {
            for (int i = 0; i < _units.Count; i++)
                _units[i].SetFormationOffset(GetFormationOffset(i));
        }

        private Vector3 GetFormationOffset(int index)
        {
            if (index == 0) return _firstSpawnOffset;

            float radius = Mathf.Sqrt(index) * _unitConfig.UnitRadius * 2f;
            float angle = (index - 1) * GoldenAngle;
            return new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        }

        private void PublishArmyChanged() => _events?.PublishArmyChanged(Count);
    }
}
