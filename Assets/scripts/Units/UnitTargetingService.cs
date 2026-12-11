using Game.Core.Loop;
using Game.World;
using UnityEngine;
using System.Collections.Generic;
using Game.Enemies;

namespace Game.Units
{
    public sealed class UnitTargetingService : MonoBehaviour
    {
        private EntityIndex _index;
        private IGameLoop _loop;
        
        private float _searchTimer;
        private const float SearchInterval = 0.1f;

        public void Compose(IGameLoop loop, EntityIndex index)
        {
            Dispose();
            _loop = loop;
            _index = index;
            _loop.FixedUpdated += OnTick; 
        }

        private void OnTick(float deltaTime)
        {
            if (_index == null) return;

            _searchTimer += deltaTime;
            if (_searchTimer < SearchInterval) return;
            _searchTimer = 0f;

            var units = _index.Units.Items;
            var enemies = _index.Enemies.Items;

            if (units.Count == 0) return;

            for (int i = 0; i < units.Count; i++)
            {
                Aim(units[i], enemies);
            }
        }

        private void Aim(Unit unit, IReadOnlyList<Enemy> enemies)
        {
            if (unit == null || !unit.IsAlive) return;

            float sqrRadius = unit.Config.FindEnemyRadius * unit.Config.FindEnemyRadius;
            Vector3 unitPos = unit.transform.position;
            
            Enemy nearestEnemy = null;
            float minSqrDistance = sqrRadius;

            for (int i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (enemy == null || !enemy.IsAlive) continue;

                float sqrDist = (enemy.transform.position - unitPos).sqrMagnitude;
                
                if (sqrDist < minSqrDistance)
                {
                    minSqrDistance = sqrDist;
                    nearestEnemy = enemy;
                }
            }

            if (nearestEnemy != null)
            {
                unit.HasTarget = true; // <--- ГОВОРИМ ЮНИТУ, ЧТО ЦЕЛЬ ЕСТЬ
                unit.FaceTowards(nearestEnemy.transform.position);
            }
            else
            {
                unit.HasTarget = false; // <--- ЦЕЛИ НЕТ, СТРЕЛЯТЬ НЕЛЬЗЯ
                unit.ResetFacing();
            }
        }

        public void Dispose()
        {
            if (_loop != null) _loop.FixedUpdated -= OnTick;
            _loop = null;
            _index = null;
        }

        private void OnDestroy() => Dispose();
    }
}