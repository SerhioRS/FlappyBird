using Game.Units;

namespace Game.Events
{
    /// <summary>
    /// Сигнал о повышении личного уровня конкретного бойца. Используется интерфейсом для обновления
    /// подписи уровня над бойцом.
    /// </summary>
    public readonly struct UnitLevelUpEvent
    {
        /// <summary>Боец, чей личный уровень изменился.</summary>
        public readonly Unit Unit;

        /// <summary>Новый абсолютный уровень бойца.</summary>
        public readonly int NewLevel;

        /// <summary>Связывает событие с бойцом и его новым уровнем.</summary>
        public UnitLevelUpEvent(Unit unit, int newLevel)
        {
            Unit = unit;
            NewLevel = newLevel;
        }
    }
}
