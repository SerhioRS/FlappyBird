namespace Game.Core.Combat
{
    /// <summary>Отдельный канал ближнего боя, не смешанный с автоматическим hitscan-оружием.</summary>
    public interface IMeleeInput
    {
        /// <summary>Передаёт удержание кнопки ближнего боя на физический шаг.</summary>
        void SetMeleeInput(bool held);

        /// <summary>Отменяет буфер и отложенный удар при смене управляемого бойца.</summary>
        void ReleaseMeleeControl();
    }
}
