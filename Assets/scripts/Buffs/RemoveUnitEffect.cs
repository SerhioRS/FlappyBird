using System;
using Game.Units;
using UnityEngine;

namespace Game.Buffs
{
    /// <summary>
    /// Отрицательный бонус: убрать юнитов из отряда.
    /// </summary>
    public sealed class RemoveUnitsEffect : IBuffEffect
    {
        private readonly IUnitService _units;

        public RemoveUnitsEffect(IUnitService units) =>
            _units = units ?? throw new ArgumentNullException(nameof(units));

        public void Apply(int score, Vector3 origin) => _units.RemoveRange(Mathf.Abs(score));
    }
}
