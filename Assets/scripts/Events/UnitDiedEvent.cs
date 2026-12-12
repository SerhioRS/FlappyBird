using Game.Units;

namespace Game.Events
{
    /// <summary>
    /// Сигнал о потере последнего HP бойцом. Сервис отряда решает, кого удалить и осталось ли кем управлять.
    /// Прямое удаление бонусом не требует этого события.
    /// </summary>
    public readonly struct UnitDiedEvent
    {
        /// <summary>Экземпляр бойца, модель здоровья которого опубликовала локальное событие смерти.</summary>
        public readonly Unit Unit;

        /// <summary>Указывает выбывшего участника без привязки к возможной смене его индекса в отряде.</summary>
        /// <param name="unit">Боец, которого предстоит снять с учёта.</param>
        public UnitDiedEvent(Unit unit) => Unit = unit;
    }
}
