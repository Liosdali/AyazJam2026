using UnityEngine;
using UnityEngine.InputSystem;

namespace IstenmeyenMiras.Gameplay
{
    /// <summary>
    /// Code-built Input System actions (design §3 controls). Keyboard+mouse primary, gamepad secondary.
    /// Rebinding later: these are plain InputActions, so ApplyBindingOverride works on them.
    /// </summary>
    public sealed class GameInput
    {
        public readonly InputAction Move, Jump, Melee, Bolt, Flame, Interact, AimStick;
        /// <summary>Sıyrılma (design/gdd/dynamic-flow.md §3.2): Left Shift, gamepad East. Rebindable like the others.</summary>
        public readonly InputAction Roll;

        public GameInput()
        {
            Move = new InputAction("Move", InputActionType.Value, expectedControlType: "Axis");
            Move.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/a").With("Positive", "<Keyboard>/d");
            Move.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/leftArrow").With("Positive", "<Keyboard>/rightArrow");
            Move.AddBinding("<Gamepad>/leftStick/x");

            Jump = new InputAction("Jump", InputActionType.Button);
            Jump.AddBinding("<Keyboard>/w"); Jump.AddBinding("<Keyboard>/space"); Jump.AddBinding("<Gamepad>/buttonSouth");

            Melee = new InputAction("Melee", InputActionType.Button);
            Melee.AddBinding("<Mouse>/leftButton"); Melee.AddBinding("<Gamepad>/buttonWest");

            Bolt = new InputAction("Bolt", InputActionType.Button);
            Bolt.AddBinding("<Mouse>/rightButton"); Bolt.AddBinding("<Gamepad>/rightTrigger");

            Flame = new InputAction("Flame", InputActionType.Button);
            Flame.AddBinding("<Keyboard>/q"); Flame.AddBinding("<Gamepad>/rightShoulder");

            Interact = new InputAction("Interact", InputActionType.Button);
            Interact.AddBinding("<Keyboard>/e"); Interact.AddBinding("<Gamepad>/buttonNorth");

            Roll = new InputAction("Roll", InputActionType.Button);
            Roll.AddBinding("<Keyboard>/leftShift"); Roll.AddBinding("<Gamepad>/buttonEast");

            AimStick = new InputAction("AimStick", InputActionType.Value, expectedControlType: "Vector2");
            AimStick.AddBinding("<Gamepad>/rightStick");
        }

        public void Enable() { Move.Enable(); Jump.Enable(); Melee.Enable(); Bolt.Enable(); Flame.Enable(); Interact.Enable(); Roll.Enable(); AimStick.Enable(); }
        public void Disable() { Move.Disable(); Jump.Disable(); Melee.Disable(); Bolt.Disable(); Flame.Disable(); Interact.Disable(); Roll.Disable(); AimStick.Disable(); }
        public void Dispose() { Disable(); Move.Dispose(); Jump.Dispose(); Melee.Dispose(); Bolt.Dispose(); Flame.Dispose(); Interact.Dispose(); Roll.Dispose(); AimStick.Dispose(); }

        /// <summary>Horizontal input in -1..1 with a small dead zone.</summary>
        public float Horizontal { get { float v = Move.ReadValue<float>(); return Mathf.Abs(v) < 0.2f ? 0f : Mathf.Sign(v); } }

        /// <summary>Aim direction from <paramref name="originPx"/>: right stick if pushed, else the mouse, else facing.</summary>
        public Vector2 Aim(Camera cam, Vector2 originPx, float facing)
        {
            var stick = AimStick.ReadValue<Vector2>();
            if (stick.sqrMagnitude > 0.09f) return stick.normalized;
            var mouse = Mouse.current;
            if (mouse != null && cam != null)
            {
                Vector3 w = cam.ScreenToWorldPoint(mouse.position.ReadValue());
                var d = new Vector2(w.x * TileWorld.Tile, w.y * TileWorld.Tile) - originPx;
                if (d.sqrMagnitude > 1f) return d.normalized;
            }
            return new Vector2(facing, 0f);
        }
    }
}
