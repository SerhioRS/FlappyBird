using System.Collections.Generic;
using Game.Configs;
using UnityEngine;

namespace Game.Units
{
    /// <summary>
    /// Единственная ответственность: найти свободную точку рядом с отрядом.
    /// Не создаёт юнитов и не трогает пул.
    /// </summary>
    public sealed class UnitPlacement
    {
        private readonly UnitConfig _config;
        private readonly Vector3 _firstSpawnOffset;

        public UnitPlacement(UnitConfig config, Vector3 firstSpawnOffset)
        {
            _config = config;
            _firstSpawnOffset = firstSpawnOffset;
        }

        public Vector3 FindFreePosition(IReadOnlyList<Unit> units, Vector3 origin)
        {
            if (units == null || units.Count == 0) return origin + _firstSpawnOffset;

            Vector3 anchor = units[0].transform.position; // лидер = первый юнит (ты)
            float minDistance = _config.UnitRadius * 2f;
            float minDistanceSqr = minDistance * minDistance;

            for (int attempt = 0; attempt < _config.PlacementAttempts; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);

                // С каждыми 4 попытками чуть расширяем кольцо — не застреваем, если рядом тесно
                float ring = minDistance * (1f + attempt / 4);

                Vector3 candidate = anchor + new Vector3(
                    Mathf.Cos(angle) * ring,
                    0f,
                    Mathf.Sin(angle) * ring);

                if (IsFree(units, candidate, minDistanceSqr)) return candidate;
            }

            return anchor + _firstSpawnOffset;
        }

        private static bool IsFree(IReadOnlyList<Unit> units, Vector3 candidate, float minDistanceSqr)
        {
            for (int i = 0; i < units.Count; i++)
            {
                if ((units[i].transform.position - candidate).sqrMagnitude < minDistanceSqr) return false;
            }

            return true;
        }
    }
}
