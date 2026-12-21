using UnityEngine;
using UnityEngine.InputSystem;

namespace TestGame.Gameplay
{
    /// <summary>Reads the "Player" action map so other player components do not touch the Input System.</summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        private const string PlayerMapName = "Player";

        [SerializeField] private InputActionAsset _actions;

        private InputActionMap _map;
        private InputAction _move;
        private InputAction _look;
        private InputAction _sprint;
        private InputAction _crouch;
        private InputAction _jump;
        private InputAction _interact;
        private InputAction _flashlight;
        private InputAction _attack;
        private InputAction _reload;
        private InputAction _previous;
        private InputAction _next;

        public Vector2 Move => Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f);
        public Vector2 Look => _look.ReadValue<Vector2>();

        /// <summary>True when look comes from a mouse (a per-frame delta), false for a stick (a rate).</summary>
        public bool IsLookFromPointer => _look.activeControl?.device is Pointer;

        public bool IsSprintHeld => _sprint.IsPressed();
        public bool IsCrouchHeld => _crouch.IsPressed();
        public bool WasJumpPressed => _jump.WasPressedThisFrame();
        public bool WasInteractPressed => _interact.WasPressedThisFrame();
        public bool WasFlashlightPressed => _flashlight.WasPressedThisFrame();
        public bool WasAttackPressed => _attack.WasPressedThisFrame();
        public bool IsAttackHeld => _attack.IsPressed();

        /// <summary>
        /// Right mouse button or the gamepad's left trigger: aim down the sights. Read from the devices directly
        /// until the action map has an Aim action.
        /// </summary>
        public bool IsAimHeld =>
            _map.enabled
            && ((Mouse.current != null && Mouse.current.rightButton.isPressed)
                || (Gamepad.current != null && Gamepad.current.leftTrigger.isPressed));
        public bool WasReloadPressed => _reload.WasPressedThisFrame();

        /// <summary>
        /// Inventory slot 0-5 whose number key (1-6) was pressed this frame, or -1. Read from the keyboard directly
        /// until the action map has slot actions.
        /// </summary>
        public int SlotKeyPressed
        {
            get
            {
                Keyboard keyboard = Keyboard.current;
                if (keyboard == null || !_map.enabled)
                    return -1;

                for (int i = 0; i < SlotKeys.Length; i++)
                {
                    if (keyboard[SlotKeys[i]].wasPressedThisFrame)
                        return i;
                }

                return -1;
            }
        }

        /// <summary>I or Tab: open or close the inventory. Read from the keyboard until the action map has it.</summary>
        public bool WasInventoryPressed
        {
            get
            {
                Keyboard keyboard = Keyboard.current;
                return keyboard != null && (keyboard.iKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame);
            }
        }

        /// <summary>Esc: close an open window such as the inventory.</summary>
        public bool WasClosePressed => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

        // Previous / Next are bound to 1 / 2 on the keyboard as well; there the number keys pick slots instead.
        public bool WasPreviousSlotPressed => WasPressedOnGamepad(_previous);
        public bool WasNextSlotPressed => WasPressedOnGamepad(_next);

        private static readonly Key[] SlotKeys =
            { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6 };

        private static bool WasPressedOnGamepad(InputAction action) =>
            action.WasPressedThisFrame() && action.activeControl?.device is Gamepad;

        private void Awake()
        {
            _map = _actions.FindActionMap(PlayerMapName, throwIfNotFound: true);
            _move = _map.FindAction("Move", throwIfNotFound: true);
            _look = _map.FindAction("Look", throwIfNotFound: true);
            _sprint = _map.FindAction("Sprint", throwIfNotFound: true);
            _crouch = _map.FindAction("Crouch", throwIfNotFound: true);
            _jump = _map.FindAction("Jump", throwIfNotFound: true);
            _interact = _map.FindAction("Interact", throwIfNotFound: true);
            _flashlight = _map.FindAction("Flashlight", throwIfNotFound: true);
            _attack = _map.FindAction("Attack", throwIfNotFound: true);
            _reload = _map.FindAction("Reload", throwIfNotFound: true);
            _previous = _map.FindAction("Previous", throwIfNotFound: true);
            _next = _map.FindAction("Next", throwIfNotFound: true);
        }

        private void OnEnable() => _map.Enable();

        private void OnDisable() => _map.Disable();
    }
}
