using Game.Core;
using UnityEngine;

namespace Game.Buffs
{
    public sealed class SpawnUnitsEffect : IBuffEffect
    {
        private readonly IUnitService _unitService;

        public SpawnUnitsEffect(IUnitService unitService) => _unitService = unitService;

        public void Apply(int score, Vector3 origin)
        {
            int count = Mathf.Min(score, _unitService.Max - _unitService.Count);
            for (int i = 0; i < count; i++)
                _unitService.Spawn(origin);
        }
    }
}