using Game.Core.Entities;
using Game.Core.Loop;
using Game.World;
using UnityEngine;

namespace Game.Units
{
    /// <summary>
    /// Единственная ответственность: наводить юнитов на ближайшего врага.
    /// Раньше это жило внутри <see cref="Unit"/> и каждый юнит сам искал цели физикой;
    /// теперь поиск идёт по реестру, а юнит лишь получает готовое направление.
    /// </summary>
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
            _loop.FixedUpdated += OnFixedTick;
        }

        private void OnFixedTick(float _)
        {
             if (_index == null) return;

            _searchTimer += Time.deltaTime;
            if (_searchTimer < SearchInterval) return;
            _searchTimer = 0f;

            var units = _index.Units.Items;
            var enemies = _index.Enemies.Items;

            if (units.Count == 0 || enemies.Count == 0) return;

            for (int i = 0; i < units.Count; i++)
            {
                Aim(units[i], enemies);
            }
        }

       private void Aim(Unit unit, System.Collections.Generic.IReadOnlyList<Game.Enemies.Enemy> enemies)
        {
            if (unit == null || !unit.IsAlive) return;

            float sqrRadius = unit.Config.FindEnemyRadius * unit.Config.FindEnemyRadius;
            Vector3 unitPos = unit.transform.position;
            
            Game.Enemies.Enemy nearestEnemy = null;
            float minSqrDistance = sqrRadius;

            for (int i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (enemy == null || !enemy.IsAlive) continue;

                // Считаем квадрат дистанции (без извлечения корня)
                float sqrDist = (enemy.transform.position - unitPos).sqrMagnitude;
                
                if (sqrDist < minSqrDistance)
                {
                    minSqrDistance = sqrDist;
                    nearestEnemy = enemy;
                }
            }

            if (nearestEnemy != null)
            {
                unit.FaceTowards(nearestEnemy.transform.position);
            }
            else
            {
                unit.ResetFacing();
            }
        }

        public void Dispose()
        {
            if (_loop != null) _loop.FixedUpdated -= OnFixedTick;

            _loop = null;
            _index = null;
        }

        private void OnDestroy() => Dispose();
    }
}
