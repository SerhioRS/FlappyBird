using Game.Core.Loop;
using UnityEngine;

namespace Game.Units
{
    /// <summary>
    /// Держит отряд в строю вокруг лидера (units[0]).
    /// Лидер управляется игроком, остальные тянутся к своим точкам.
    /// </summary>
    public sealed class UnitFollowService : MonoBehaviour
    {
        private IGameLoop _loop;
        private IUnitService _units;

        public void Compose(IGameLoop loop, IUnitService units)
        {
            Dispose();
            _loop = loop;
            _units = units;
            _loop.FixedUpdated += OnFixedTick;
        }

        private void OnFixedTick(float _)
        {
            if (_units == null || _units.Count < 2) return;

            Unit leader = _units.Units[0];
            if (leader == null || !leader.IsAlive) return;

            Vector3 leaderPos = leader.transform.position;

            for (int i = 1; i < _units.Units.Count; i++)
            {
                Unit unit = _units.Units[i];
                if (unit == null || !unit.IsAlive) continue;

                unit.MoveToward(leaderPos + unit.FormationOffset);
            }
        }

        public void Dispose()
        {
            if (_loop != null) _loop.FixedUpdated -= OnFixedTick;
            _loop = null;
            _units = null;
        }

        private void OnDestroy() => Dispose();
    }
}