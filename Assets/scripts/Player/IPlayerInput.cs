namespace Game.Player
{
    /// <summary>
    /// Абстракция ввода игрока: сервис движения читает её, а не клавиатуру напрямую.
    /// </summary>
    public interface IPlayerInput
    {
        float Horizontal { get; }
        float Vertical { get; }
    }
}
