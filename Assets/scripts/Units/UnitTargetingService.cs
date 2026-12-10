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

            var units = _index.Units.Items;
            for (int i = 0; i < units.Count; i++)
            {
                Aim(units[i]);
            }
        }

        private void Aim(Unit unit)
        {
            if (unit == null || !unit.IsAlive) return;

            var enemy = _index.Enemies.FindNearest(
                unit.transform.position,
                unit.Config.FindEnemyRadius,
                candidate => candidate.IsAlive);

            if (enemy == null)
            {
                unit.ResetFacing();
                return;
            }

            unit.FaceTowards(enemy.transform.position);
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
