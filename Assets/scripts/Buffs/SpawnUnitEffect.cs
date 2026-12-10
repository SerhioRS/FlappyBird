using System;
using Game.Units;
using UnityEngine;

namespace Game.Buffs
{
    /// <summary>
    /// Положительный бонус: добавить юнитов, не превышая лимит отряда.
    /// </summary>
    public sealed class SpawnUnitsEffect : IBuffEffect
    {
        private readonly IUnitService _units;

        public SpawnUnitsEffect(IUnitService units) =>
            _units = units ?? throw new ArgumentNullException(nameof(units));

        public void Apply(int score, Vector3 origin)
        {
            int count = Mathf.Min(score, _units.Max - _units.Count);

            for (int i = 0; i < count; i++)
            {
                _units.Spawn(origin);
            }
        }
    }
}
