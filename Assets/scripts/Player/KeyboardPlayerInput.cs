using UnityEngine.InputSystem;

namespace Game.Player
{
    public sealed class KeyboardPlayerInput : IPlayerInput
    {
        public float Horizontal
        {
            get
            {
                var kb = Keyboard.current;
                if (kb == null) return 0f;

                float left  = (kb.aKey.isPressed || kb.leftArrowKey.isPressed)  ? -1f : 0f;
                float right = (kb.dKey.isPressed || kb.rightArrowKey.isPressed) ?  1f : 0f;
                return left + right;
            }
        }

        public float Vertical
        {
            get
            {
                var kb = Keyboard.current;
                if (kb == null) return 0f;

                float down = (kb.sKey.isPressed || kb.downArrowKey.isPressed) ? 1f : 0f;
                float up   = (kb.wKey.isPressed || kb.upArrowKey.isPressed)   ?  -1f : 0f;
                return down + up;
            }
        }
    }
}