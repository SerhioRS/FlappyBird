using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Источник команд игрока: движение, бег, огонь и обзор камеры. Поставщик решает, откуда взять значения,
    /// а движение и камера отвечают за их применение.
    /// </summary>
    public interface IPlayerInput
    {
        /// <summary>
        /// Поперечный ввод: −1 влево, +1 вправо. Переводится в локальную правую ось камеры.
        /// </summary>
        float Horizontal { get; }

        /// <summary>
        /// Продольный ввод: +1 вперёд (W), −1 назад (S). Переводится в локальную переднюю ось камеры.
        /// </summary>
        float Vertical { get; }

        /// <summary>Запрос ускорения: Shift вместе с движением вперёд.</summary>
        bool Sprint { get; }

        /// <summary>
        /// Удерживается ли правая кнопка мыши: вход в прицел, вращение камеры мышью и стрельба по
        /// центральному прицелу.
        /// </summary>
        bool AimHeld { get; }

        /// <summary>Смещение колеса мыши за текущий кадр для изменения дистанции камеры.</summary>
        float ZoomDelta { get; }

        /// <summary>Позиция прицела в пикселях экрана.</summary>
        Vector2 AimScreenPosition { get; }

        /// <summary>Смещение мыши за кадр в пикселях для вращения камеры.</summary>
        Vector2 LookDelta { get; }

        /// <summary>Удерживается ли кнопка огня (левая кнопка мыши).</summary>
        bool FireHeld { get; }

        /// <summary>Удерживается ли Space; передний фронт обрабатывает CharacterTraversal.</summary>
        bool JumpHeld { get; }

        /// <summary>Удерживается ли E для захвата или освобождения ближайшей лестницы.</summary>
        bool InteractHeld { get; }

        /// <summary>Удерживается ли Enter для отдельной ближней атаки, не для hitscan-оружия.</summary>
        bool MeleeHeld { get; }
    }
}
