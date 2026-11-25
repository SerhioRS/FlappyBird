using System;
using UnityEngine;

public static class GameEvents
{
    public static event Action<int> ScoreChanged;
    public static event Action<Unit> UnitPickedUp;
    public static event Action<Unit> UnitDied;
    public static event Action<int> UnitsRemovalRequested;


    public static void ChangeScore(int delta) => ScoreChanged?.Invoke(delta);
    public static void RaiseUnitPickedUp(Unit unit) => UnitPickedUp?.Invoke(unit);
    public static void RaiseUnitDied(Unit unit) => UnitDied?.Invoke(unit);
    public static void RequestUnitsRemoval(int count) => UnitsRemovalRequested?.Invoke(count);

}
