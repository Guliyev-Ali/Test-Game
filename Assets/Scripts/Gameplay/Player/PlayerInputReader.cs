using UnityEngine;
using UnityEngine.InputSystem;

namespace TestGame.Gameplay
{
    /// <summary>Reads the "Player" action map so other player components do not touch the Input System.</summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        private const string PlayerMapName = "Player";

        [SerializeField] private InputActionAsset _actions;

        private InputActionAsset _ownActions;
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
        private InputAction _inventory;
        private InputAction _aim;
        private InputAction _close;
        private bool _ignoreCrouch;
        private readonly InputAction[] _slots = new InputAction[SlotCount];

        public Vector2 Move => Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f);
        public Vector2 Look => _look.ReadValue<Vector2>();

        /// <summary>True when look comes from a mouse (a per-frame delta), false for a stick (a rate).</summary>
        public bool IsLookFromPointer => _look.activeControl?.device is Pointer;

        public bool IsSprintHeld => _sprint.IsPressed();
        public bool IsCrouchHeld => _crouch.IsPressed() && !_ignoreCrouch;
        public bool WasJumpPressed => _jump.WasPressedThisFrame();
        public bool WasInteractPressed => _interact.WasPressedThisFrame();
        public bool WasFlashlightPressed => _flashlight.WasPressedThisFrame();
        public bool WasAttackPressed => _attack.WasPressedThisFrame();
        public bool IsAttackHeld => _attack.IsPressed();

        /// <summary>Aim action (right mouse button or the gamepad's left trigger): aim down the sights.</summary>
        public bool IsAimHeld => _aim.IsPressed();
        public bool WasReloadPressed => _reload.WasPressedThisFrame();

        /// <summary>Inventory slot 0-5 whose Slot1-Slot6 action (keys 1-6) was pressed this frame, or -1.</summary>
        public int SlotKeyPressed
        {
            get
            {
                for (int i = 0; i < _slots.Length; i++)
                {
                    if (_slots[i].WasPressedThisFrame())
                        return i;
                }

                return -1;
            }
        }

        /// <summary>Inventory action (I or Tab): open or close the inventory.</summary>
        public bool WasInventoryPressed => _inventory.WasPressedThisFrame();

        /// <summary>Close action (Esc or the gamepad's B): close an open window such as the inventory.</summary>
        public bool WasClosePressed => _close.WasPressedThisFrame();

        /// <summary>
        /// The gamepad's B both closes a window and crouches. Call this after closing one, so the same press does
        /// not make the player duck; crouching works again once the button is released.
        /// </summary>
        public void IgnoreCrouchUntilReleased() =>
            _ignoreCrouch = _crouch.IsPressed() && _crouch.activeControl?.device is Gamepad;

        // Previous / Next are bound to 1 / 2 on the keyboard as well; there the number keys pick slots instead.
        public bool WasPreviousSlotPressed => WasPressedOnGamepad(_previous);
        public bool WasNextSlotPressed => WasPressedOnGamepad(_next);

        private const int SlotCount = 6;

        private static bool WasPressedOnGamepad(InputAction action) =>
            action.WasPressedThisFrame() && action.activeControl?.device is Gamepad;

        private void Awake()
        {
            // An own copy: without a domain reload the shared asset keeps action state from the last Play session.
            _ownActions = Instantiate(_actions);
            _map = _ownActions.FindActionMap(PlayerMapName, throwIfNotFound: true);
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
            _inventory = _map.FindAction("Inventory", throwIfNotFound: true);
            _aim = _map.FindAction("Aim", throwIfNotFound: true);
            _close = _map.FindAction("Close", throwIfNotFound: true);
            for (int i = 0; i < _slots.Length; i++)
                _slots[i] = _map.FindAction("Slot" + (i + 1), throwIfNotFound: true);
        }

        private void Update()
        {
            if (_ignoreCrouch && !_crouch.IsPressed())
                _ignoreCrouch = false;
        }

        private void OnEnable() => _map.Enable();

        private void OnDisable() => _map.Disable();

        private void OnDestroy() => Destroy(_ownActions);
    }
}
