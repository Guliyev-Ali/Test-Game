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
        public bool WasReloadPressed => _reload.WasPressedThisFrame();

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
        }

        private void OnEnable() => _map.Enable();

        private void OnDisable() => _map.Disable();
    }
}
