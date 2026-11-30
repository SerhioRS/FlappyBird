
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

        private bool IsFree(Vector3 position, float minDist)
        {
            float minSqr = minDist * minDist;
            
            for (int i = 0; i < _units.Count; i++)
            {
                Vector3 delta = _units[i].transform.position - position;
                delta.y = 0f;

                if (delta.sqrMagnitude < minSqr)
                {
                    return false;
                }
            }
            return true;
        } 

        private Vector3 FindFreePosition(Vector3 origin)
        {
            if(_units.Count == 0) return origin + _firstSpawnOffset;

            Vector3 lastUnitInListVector = _units[^1].transform.position;
            float mindDist = _unitConfig.UnitRadius * 2;

            for (int attempt = 0; attempt < _unitConfig.PlacementAttempts; attempt ++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2);
                float dist = Random.Range(mindDist, _unitConfig.SearchRadius);

                Vector3 candidate = lastUnitInListVector + new Vector3(
                    Mathf.Cos(angle) * dist,
                    0f,
                    Mathf.Sin(angle) * dist
                );

                candidate.x = Mathf.Clamp(candidate.x, 0.3f, _unitConfig.MaxSearchRadius);

                if (IsFree(candidate, mindDist)) return candidate;
            }

            Debug.LogWarning($"[${nameof(UnitService)}] not found free point of ${_unitConfig.PlacementAttempts} attempts.", this);

            return lastUnitInListVector + new Vector3(mindDist, 0f, 0f);    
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