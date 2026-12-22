using System;
using TestGame.Core;
using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// Aiming down the sights with the right mouse button: the drawn gun moves to the middle of the view, the view
    /// zooms in a little, shots spread less, and the player looks and walks slower and cannot sprint.
    /// No aiming while reloading.
    /// </summary>
    public sealed class WeaponAim : MonoBehaviour
    {
        [SerializeField] private WeaponHolder _holder;
        [SerializeField] private PlayerInputReader _input;
        [Tooltip("The player camera, for the zoom.")]
        [SerializeField] private Camera _camera;
        [SerializeField] private PlayerLook _look;
        [SerializeField] private PlayerMotor _motor;

        [SerializeField, Range(10f, 120f)] private float _aimFieldOfView = 48f;
        [Tooltip("How fast the gun comes up, as a share of the full move per second.")]
        [SerializeField, Min(0.1f)] private float _aimSpeed = 7f;
        [SerializeField, Range(0.1f, 1f)] private float _aimLookSensitivity = 0.6f;
        [SerializeField, Range(0.1f, 1f)] private float _aimMoveSpeed = 0.55f;

        private float _baseFieldOfView = 60f;
        private float _amount;
        private bool _wasAiming;

        /// <summary>Raised when aiming starts (true) and ends (false).</summary>
        public event Action<bool> AimingChanged;

        /// <summary>0 hip, 1 fully aimed.</summary>
        public float Amount => _amount;

        public bool IsAiming => _amount > 0.5f;

        private void Awake()
        {
            if (_camera != null)
                _baseFieldOfView = _camera.fieldOfView;
        }

        private void OnDisable()
        {
            _amount = 0f;
            Apply(null);
        }

        private void Update()
        {
            Gun gun = _holder != null ? _holder.Equipped : null;
            bool want = _input != null && _input.IsAimHeld
                && gun != null && gun.enabled && !gun.IsReloading
                && Cursor.lockState == CursorLockMode.Locked;

            _amount = Mathf.MoveTowards(_amount, want ? 1f : 0f, _aimSpeed * Time.deltaTime);
            Apply(gun);
        }

        private void Apply(Gun drawn)
        {
            if (_holder != null)
            {
                foreach (Gun gun in _holder.Guns)
                {
                    if (gun != null)
                        gun.AimAmount = gun == drawn ? _amount : 0f;
                }
            }

            float eased = Mathf.SmoothStep(0f, 1f, _amount);
            if (_camera != null)
                _camera.fieldOfView = Mathf.Lerp(_baseFieldOfView, _aimFieldOfView, eased);
            if (_look != null)
                _look.SensitivityScale = Mathf.Lerp(1f, _aimLookSensitivity, eased);
            if (_motor != null)
            {
                _motor.SpeedScale = Mathf.Lerp(1f, _aimMoveSpeed, eased);
                _motor.SprintBlocked = _amount > 0.01f;
            }

            if (IsAiming != _wasAiming)
            {
                _wasAiming = IsAiming;
                AimingChanged?.Invoke(_wasAiming);
                GameEvents.RaiseAimingChanged(_wasAiming);
            }
        }
    }
}
