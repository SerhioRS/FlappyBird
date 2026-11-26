using System.Collections.Generic;
using Game.Units;
using UnityEngine;

namespace Game.Core
{
    public interface IUnitService
    {
        IReadOnlyList<Unit> Units {get;}
        int Count {get;}
        int Max {get;}

        Unit Spawn(Vector3 position);
        void Remove(Unit unit);
        void RemoveRange(int Count);
    }
}