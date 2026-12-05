using UnityEngine.InputSystem;

namespace IstenmeyenMiras.UI
{
    /// <summary>Confirm / skip / inventory input for screens: keyboard, mouse and gamepad (Input System only project).</summary>
    public static class UIInput
    {
        /// <summary>E, Enter, Space or gamepad South this frame.</summary>
        public static bool ConfirmPressed()
        {
            var k = Keyboard.current;
            if (k != null && (k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) return true;
            var g = Gamepad.current;
            return g != null && g.buttonSouth.wasPressedThisFrame;
        }

        /// <summary>Left mouse button this frame.</summary>
        public static bool ClickPressed()
        {
            var m = Mouse.current;
            return m != null && m.leftButton.wasPressedThisFrame;
        }

        /// <summary>Esc or gamepad Start this frame.</summary>
        public static bool SkipPressed()
        {
            var k = Keyboard.current;
            if (k != null && k.escapeKey.wasPressedThisFrame) return true;
            var g = Gamepad.current;
            return g != null && g.startButton.wasPressedThisFrame;
        }

        /// <summary>Tab or gamepad Select held.</summary>
        public static bool InventoryHeld()
        {
            var k = Keyboard.current;
            if (k != null && k.tabKey.isPressed) return true;
            var g = Gamepad.current;
            return g != null && g.selectButton.isPressed;
        }
    }
}
