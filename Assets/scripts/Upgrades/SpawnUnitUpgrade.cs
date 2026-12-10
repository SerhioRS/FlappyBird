using Game.Units;
using UnityEngine;

namespace Game.Upgrades
{
    public sealed class SpawnUnitUpgrade : IUpgrageEffect
    {
        private readonly UnitService _units;
        private readonly Transform _spawnpoint;

        public SpawnUnitUpgrade(UnitService units, Transform spawnPoint)
        {
            _units = units;
            _spawnpoint = spawnPoint;
        }

        public void Apply() => _units.Spawn(_spawnpoint.position);
    }
}