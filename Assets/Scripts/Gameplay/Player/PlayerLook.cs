using UnityEngine;
using UnityEngine.InputSystem;

namespace TestGame.Gameplay
{
    /// <summary>First-person look: turns the body left/right and the camera pivot up/down.</summary>
    [DefaultExecutionOrder(-10)] // Turn before PlayerMotor so movement uses this frame's direction.
    [RequireComponent(typeof(PlayerInputReader))]
    public sealed class PlayerLook : MonoBehaviour
    {
        [SerializeField] private PlayerConfig _config;
        [SerializeField] private Transform _cameraPivot;

        private PlayerInputReader _input;
        private float _pitch;

        /// <summary>Multiplies the look speed, for example while aiming. 1 is normal.</summary>
        public float SensitivityScale { get; set; } = 1f;

        private void Awake() => _input = GetComponent<PlayerInputReader>();

        private void OnEnable() => SetCursorLocked(true);

        private void OnDisable() => SetCursorLocked(false);

        private void Update()
        {
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                // Esc frees the cursor in the Editor; a click on the game takes it back. A click in the pause menu
                // or on the end screen (the controls are off there) must not.
                if (Time.timeScale > 0f && _input.isActiveAndEnabled && Mouse.current != null
                    && Mouse.current.leftButton.wasPressedThisFrame)
                {
                    SetCursorLocked(true);
                }

                return;
            }

            // Mouse delta is already per frame, so only the stick is scaled by time.
            float scale = _input.IsLookFromPointer
                ? _config.MouseSensitivity
                : _config.StickSensitivity * Time.deltaTime;
            Vector2 look = _input.Look * (scale * SensitivityScale);

            transform.Rotate(0f, look.x, 0f, Space.Self);
            _pitch = Mathf.Clamp(_pitch - look.y, -_config.MaxPitch, _config.MaxPitch);
            _cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        /// <summary>Up/down angle of the view, for saving and loading.</summary>
        internal float Pitch
        {
            get => _pitch;
            set
            {
                _pitch = Mathf.Clamp(value, -_config.MaxPitch, _config.MaxPitch);
                _cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
