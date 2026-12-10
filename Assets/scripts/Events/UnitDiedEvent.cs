using Game.Units;

namespace Game.Events
{
    /// <summary>
    /// Юнит погиб. Публикует юнит, слушает сервис отряда.
    /// </summary>
    public readonly struct UnitDiedEvent
    {
        public readonly Unit Unit;

        public UnitDiedEvent(Unit unit) => Unit = unit;
    }
}
