namespace Game.Core.Motion
{
    /// <summary>
    /// Команды перемещения по вертикали, которые игрок передаёт текущему телу. Реализация принадлежит
    /// персонажу, поэтому PlayerMovement не знает о лестницах, анимации или пуле юнитов.
    /// </summary>
    public interface ICharacterTraversalInput
    {
        /// <summary>True, пока персонаж удерживается на лестнице и горизонтальный ввод не должен менять тело.</summary>
        bool IsClimbing { get; }

        /// <summary>Передаёт состояние кнопок и вертикальную ось на один физический шаг.</summary>
        /// <param name="jumpHeld">Удерживается ли кнопка прыжка.</param>
        /// <param name="interactHeld">Удерживается ли кнопка взаимодействия с лестницей.</param>
        /// <param name="climbAxis">Ось подъёма: +1 вверх, −1 вниз.</param>
        void SetTraversalInput(bool jumpHeld, bool interactHeld, float climbAxis);

        /// <summary>Снимает управление и безопасно отпускает лестницу при смене лидера.</summary>
        void ReleaseTraversalControl();
    }
}
