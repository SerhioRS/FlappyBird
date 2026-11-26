using System;
using System.Collections.Generic;
using Game.Configs;
using Game.Core;
using Game.Units;
using UnityEngine;

namespace Game.Player
{
    public sealed class UnitService : MonoBehaviour, IUnitService
    {
        [SerializeField] private Unit _unitPrefab;
        [SerializeField] private PlayerConfig _playerConfig;
        [SerializeField] private Transform _unitsParent;
        [SerializeField] private Vector3 _spawnerOffset;

        private readonly List<Unit> _units = new();
        private PrefabPool<Unit> _pool;

        public IReadOnlyList<Unit> Units => _units;
        public int Count => _units.Count;
        public int Max => _playerConfig.MaxUnits;

        private void Awake()
        {
            var parent = _unitsParent != null ? _unitsParent : transform;
            _pool = new PrefabPool<Unit>(_unitPrefab, parent);
        }

        public Unit Spawn(Vector3 position)
        {
            if(Count >= Max) return null;

            _spawnerOffset.z = UnityEngine.Random.Range(-_spawnerOffset.z, _spawnerOffset.z);
            _spawnerOffset.x = UnityEngine.Random.Range(-_spawnerOffset.x, _spawnerOffset.x);

            Vector3 pos = position;

            pos.z = _spawnerOffset.z;
            pos.x = _spawnerOffset.x;

            Unit unit = _pool.Get();
            unit.transform.position = pos;
            unit.Died += OnUnitDied;
            _units.Add(unit);
            return unit;
        }

        public void Remove(Unit unit)
        {
            if (unit == null) return;

            if (!_units.Remove(unit)) return;

            unit.Died -= OnUnitDied;
            _pool.Release(unit);
        }

        public void RemoveRange(int count)
        {
            for(int i = 0; i < count && _units.Count > 0; i++)
            {
                Remove(_units[^1]);
            }
        }

        private void OnUnitDied(Unit unit) => Remove(unit);
    }
}