namespace Game.Core.Motion
{
    /// <summary>
    /// Источник скорости для визуала (анимация юнитов зависит от скорости отряда).
    /// Юнит не знает об игроке — только об этом интерфейсе.
    /// </summary>
    public interface IMovementSpeedProvider
    {
        float Speed { get; }
    }
}
