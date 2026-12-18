namespace Game.Player
{
    /// <summary>
    /// Поставщик текущего горизонтального угла камеры. Движение использует его, чтобы переводить W/A/S/D
    /// в направление взгляда, а не в фиксированные мировые оси.
    /// </summary>
    public interface ICameraYawProvider
    {
        /// <summary>Угол поворота камеры вокруг оси Y в градусах.</summary>
        float Yaw { get; }
    }
}
