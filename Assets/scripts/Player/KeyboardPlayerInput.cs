using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// Считывает удерживаемые клавиши через <c>Keyboard.current</c> из Input System. Опрос идёт при чтении
    /// свойств, без подписки на карту действий и без кэширования устройства.
    /// </summary>
    public sealed class KeyboardPlayerInput : IPlayerInput
    {
        /// <summary>
        /// Возвращает −1 для A или стрелки влево, +1 для D или стрелки вправо и 0 в отсутствие направления.
        /// </summary>
        public float Horizontal
        {
            get
            {
                var kb = Keyboard.current;
                if (kb == null) return 0f;

                // Два варианта одной команды объединены через ИЛИ, поэтому A вместе со стрелкой влево не
                // удваивает скорость. Противоположные команды при сложении гасят друг друга.
                float left  = (kb.aKey.isPressed || kb.leftArrowKey.isPressed)  ? -1f : 0f;
                float right = (kb.dKey.isPressed || kb.rightArrowKey.isPressed) ?  1f : 0f;
                return left + right;
            }
        }

        /// <summary>
        /// Возвращает −1 для W или стрелки вверх, +1 для S или стрелки вниз. Без клавиатуры ось нейтральна.
        /// </summary>
        public float Vertical
        {
            get
            {
                var kb = Keyboard.current;
                if (kb == null) return 0f;

                // Знаки соответствуют ориентации камеры в сцене: нажатие вверх ведёт к уменьшению мировой
                // X, а не к увеличению высоты Y.
                float down = (kb.sKey.isPressed || kb.downArrowKey.isPressed) ? 1f : 0f;
                float up   = (kb.wKey.isPressed || kb.upArrowKey.isPressed)   ?  -1f : 0f;
                return down + up;
            }
        }
    }
}