using Game.Units;

namespace Game.Events
{
    public readonly struct UnitSpawnedEvent
    {
        public readonly Units.Unit Unit;
        public UnitSpawnedEvent(Unit unit) => Unit = unit;
    }

    public readonly struct UnitHealthChangedEvent
    {
        public readonly Units.Unit Unit;
        public readonly float Current;
        public readonly float Max;

        public UnitHealthChangedEvent(Units.Unit unit, float current, float max)
        {
            Unit = unit;
            Current = current;
            Max = max;
        }
    }
}