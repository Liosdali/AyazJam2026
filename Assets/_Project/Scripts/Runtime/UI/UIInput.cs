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

        /// <summary>
        /// Hold-to-skip keys held: E, left mouse button or gamepad North (design/gdd/dynamic-flow.md §3.11, user decision).
        /// Not Space (jump in the hub) and not Enter.
        /// </summary>
        public static bool ConfirmHeld()
        {
            var k = Keyboard.current;
            if (k != null && k.eKey.isPressed) return true;
            var m = Mouse.current;
            if (m != null && m.leftButton.isPressed) return true;
            var g = Gamepad.current;
            return g != null && g.buttonNorth.isPressed;
        }

        /// <summary>One of the <see cref="ConfirmHeld"/> keys went down this frame.</summary>
        public static bool HoldKeyPressed()
        {
            var k = Keyboard.current;
            if (k != null && k.eKey.wasPressedThisFrame) return true;
            var m = Mouse.current;
            if (m != null && m.leftButton.wasPressedThisFrame) return true;
            var g = Gamepad.current;
            return g != null && g.buttonNorth.wasPressedThisFrame;
        }

        /// <summary>Confirm keys that never hold-to-skip, this frame: Enter, Space or gamepad South.</summary>
        public static bool AdvancePressed()
        {
            var k = Keyboard.current;
            if (k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) return true;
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

        /// <summary>Any keyboard key, mouse button or gamepad button this frame (used to skip the intro video).</summary>
        public static bool AnyPressed()
        {
            var k = Keyboard.current;
            if (k != null && k.anyKey.wasPressedThisFrame) return true;
            var m = Mouse.current;
            if (m != null && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame)) return true;
            var g = Gamepad.current;
            if (g == null) return false;
            foreach (var c in g.allControls)
                if (c is UnityEngine.InputSystem.Controls.ButtonControl b && b.wasPressedThisFrame) return true;
            return false;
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
