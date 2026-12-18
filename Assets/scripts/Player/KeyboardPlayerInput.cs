using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// Считывает клавиатуру и мышь через <c>Keyboard.current</c> и <c>Mouse.current</c> из Input System.
    /// Опрос идёт при чтении свойств, без подписки на карту действий и без кэширования устройства.
    /// </summary>
    public sealed class KeyboardPlayerInput : IPlayerInput
    {
        /// <summary>Возвращает −1 для A или стрелки влево, +1 для D или стрелки вправо и 0 без направления.</summary>
        public float Horizontal
        {
            get
            {
                var kb = Keyboard.current;
                if (kb == null) return 0f;

                float left = (kb.aKey.isPressed || kb.leftArrowKey.isPressed) ? -1f : 0f;
                float right = (kb.dKey.isPressed || kb.rightArrowKey.isPressed) ? 1f : 0f;
                return left + right;
            }
        }

        /// <summary>Возвращает +1 для W или стрелки вверх, −1 для S или стрелки вниз. Без клавиатуры ось нейтральна.</summary>
        public float Vertical
        {
            get
            {
                var kb = Keyboard.current;
                if (kb == null) return 0f;

                float up = (kb.wKey.isPressed || kb.upArrowKey.isPressed) ? 1f : 0f;
                float down = (kb.sKey.isPressed || kb.downArrowKey.isPressed) ? -1f : 0f;
                return up + down;
            }
        }

        /// <summary>Ускорение включается только при зажатом Shift и движении вперёд (W или стрелка вверх).</summary>
        public bool Sprint
        {
            get
            {
                var kb = Keyboard.current;
                if (kb == null) return false;
                return (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed) && Vertical > 0f;
            }
        }

        /// <summary>Прицеливание и вращение камеры выполняются при удержании правой кнопки мыши.</summary>
        public bool AimHeld
        {
            get
            {
                var mouse = Mouse.current;
                return mouse != null && mouse.rightButton.isPressed;
            }
        }

        /// <summary>Прокрутка колеса мыши в текущем кадре; без мыши равна нулю.</summary>
        public float ZoomDelta
        {
            get
            {
                var mouse = Mouse.current;
                return mouse != null ? mouse.scroll.ReadValue().y : 0f;
            }
        }

        /// <summary>Экранная позиция указателя; без мыши используется центр экрана.</summary>
        public Vector2 AimScreenPosition
        {
            get
            {
                var mouse = Mouse.current;
                return mouse != null
                    ? mouse.position.ReadValue()
                    : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            }
        }

        /// <summary>Смещение указателя за кадр; без мыши равно нулю.</summary>
        public Vector2 LookDelta
        {
            get
            {
                var mouse = Mouse.current;
                return mouse != null ? mouse.delta.ReadValue() : Vector2.zero;
            }
        }

        /// <summary>Огонь ведётся, пока зажата левая кнопка мыши.</summary>
        public bool FireHeld
        {
            get
            {
                var mouse = Mouse.current;
                return mouse != null && mouse.leftButton.isPressed;
            }
        }

        /// <summary>Прыжок назначается на Space, как и действие Jump в InputSystem_Actions.</summary>
        public bool JumpHeld
        {
            get
            {
                var kb = Keyboard.current;
                return kb != null && kb.spaceKey.isPressed;
            }
        }

        /// <summary>Взаимодействие с лестницей назначается на E, как действие Interact в input asset.</summary>
        public bool InteractHeld
        {
            get
            {
                var kb = Keyboard.current;
                return kb != null && kb.eKey.isPressed;
            }
        }

        /// <summary>Ближний бой разделён с огнём: Enter, а левая кнопка мыши остаётся за UnitWeapon.</summary>
        public bool MeleeHeld
        {
            get
            {
                var kb = Keyboard.current;
                return kb != null && kb.enterKey.isPressed;
            }
        }
    }
}
