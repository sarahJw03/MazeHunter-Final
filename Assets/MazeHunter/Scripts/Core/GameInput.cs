using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MazeHunter
{
    /// <summary>
    /// One small wrapper around the keyboard, so every script asks the same
    /// place for input. It works with the new Input System package and falls
    /// back to the old Input Manager if the project uses that instead.
    /// </summary>
    public static class GameInput
    {
        /// <summary>WASD / arrow keys as a vector (x = left/right, y = forward/back).</summary>
        public static Vector2 Move
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard k = Keyboard.current;
                if (k == null) return Vector2.zero;
                float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f)
                        - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
                float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f)
                        - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
                return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
#else
                return Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
#endif
            }
        }

        public static bool PausePressed => Pressed(KeyName.Escape);
        public static bool ShopPressed => Pressed(KeyName.Shop);
        public static bool CheatMenuPressed => Pressed(KeyName.Cheat);

        /// <summary>Ability hotkeys 1, 2, 3, 4 (index 0..3).</summary>
        public static bool AbilityPressed(int index)
        {
            switch (index)
            {
                case 0: return Pressed(KeyName.One);
                case 1: return Pressed(KeyName.Two);
                case 2: return Pressed(KeyName.Three);
                case 3: return Pressed(KeyName.Four);
                default: return false;
            }
        }

        enum KeyName { Escape, Shop, Cheat, One, Two, Three, Four }

        static bool Pressed(KeyName key)
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;
            if (k == null) return false;
            switch (key)
            {
                case KeyName.Escape: return k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame;
                case KeyName.Shop: return k.bKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame;
                case KeyName.Cheat: return k.f1Key.wasPressedThisFrame;
                case KeyName.One: return k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame;
                case KeyName.Two: return k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame;
                case KeyName.Three: return k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame;
                case KeyName.Four: return k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame;
            }
            return false;
#else
            switch (key)
            {
                case KeyName.Escape: return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
                case KeyName.Shop: return Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.Tab);
                case KeyName.Cheat: return Input.GetKeyDown(KeyCode.F1);
                case KeyName.One: return Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1);
                case KeyName.Two: return Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2);
                case KeyName.Three: return Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3);
                case KeyName.Four: return Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4);
            }
            return false;
#endif
        }
    }
}
