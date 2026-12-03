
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
        [SerializeField] private Vector3 _firstSpawnOffset = new(0.3f, 0, 0.4f);
        [SerializeField] private UnitConfig _unitConfig;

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

        private bool IsFree(Vector3 candidatePos, float minDistSqr)
        {
            foreach (var unit in _units)
            {
                if ((unit.transform.position - candidatePos).sqrMagnitude < minDistSqr)
                {
                    return false;
                }
            }
            return true;
        }

        private Vector3 FindFreePosition(Vector3 origin)
        {

            if (_units.Count == 0) return origin + _firstSpawnOffset;

            float minDist = _unitConfig.UnitRadius * 2f;
            float minDistSqr = minDist * minDist;

            for (int i = 0; i < _unitConfig.PlacementAttempts; i++)
            {
                Transform randomUnit = _units[Random.Range(0, _units.Count)].transform;
                
                float angle = Random.Range(0f, Mathf.PI * 2f);

                Vector3 candidate = randomUnit.position + new Vector3(
                    Mathf.Cos(angle) * minDist,
                    0f,
                    Mathf.Sin(angle) * minDist
                );

                if (IsFree(candidate, minDistSqr))
                {
                    return candidate;
                }
            }

            Debug.LogWarning("Not found free position for spawn new unit !");
            return origin + _firstSpawnOffset; 
        }

        public Unit Spawn(Vector3 position)
        {
            if(Count >= Max) return null;
            if (_unitPrefab == null)
            {
                Debug.Log($"[${nameof(UnitService)}] Unit prefab not init");
                return null;
            }

            Vector3 pos = FindFreePosition(position);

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