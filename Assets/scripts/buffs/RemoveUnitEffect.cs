using Game.Core;
using UnityEngine;

namespace Game.Buffs
{
    public sealed class RemoveUnitsEffect : IBuffEffect
    {
        private readonly IUnitService _unitService;

        public RemoveUnitsEffect(IUnitService unitService) => _unitService = unitService;

        public void Apply(int score, Vector3 origin) => _unitService.RemoveRange(Mathf.Abs(score));
    }
}