using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Units
{
    /// <summary>
    /// Сервис отряда: единственная точка изменения состава.
    /// </summary>
    public interface IUnitService
    {
        IReadOnlyList<Unit> Units { get; }
        int Count { get; }
        int Max { get; }
        bool HasFreeSlot { get; }

        event Action Changed;

        Unit Spawn(Vector3 origin);
        void Remove(Unit unit);
        void RemoveRange(int count);
    }
}
