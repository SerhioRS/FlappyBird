namespace Game.Core.Motion
{
    /// <summary>
    /// Минимальный контракт для чтения скорости без доступа к вводу и физическому телу. Реализация
    /// <c>PlayerMovement</c> исключает вертикальное движение.
    /// </summary>
    public interface IMovementSpeedProvider
    {
        /// <summary>Текущая величина скорости в единицах мира в секунду, без знака направления.</summary>
        float Speed { get; }
    }
}
