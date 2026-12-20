using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>Tunable numbers for the player's movement and first-person look.</summary>
    [CreateAssetMenu(fileName = "PlayerConfig", menuName = "Test Game/Gameplay/Player Config")]
    public sealed class PlayerConfig : ScriptableObject
    {
        [Header("Speed (m/s)")]
        [SerializeField, Min(0f)] private float _walkSpeed = 4f;
        [SerializeField, Min(0f)] private float _sprintSpeed = 6.5f;
        [SerializeField, Min(0f)] private float _crouchSpeed = 2f;

        [Header("Acceleration (m/s^2)")]
        [SerializeField, Min(0f)] private float _groundAcceleration = 45f;
        [SerializeField, Min(0f)] private float _airAcceleration = 10f;
        [SerializeField, Min(0f)] private float _gravity = 20f;

        [Header("Jump")]
        [Tooltip("How high the feet rise, in metres.")]
        [SerializeField, Min(0f)] private float _jumpHeight = 1f;
        [Tooltip("Seconds after leaving a ledge when a jump still works.")]
        [SerializeField, Min(0f)] private float _coyoteTime = 0.1f;
        [Tooltip("Seconds a jump press is remembered before landing.")]
        [SerializeField, Min(0f)] private float _jumpBufferTime = 0.1f;

        [Header("Body (m)")]
        [SerializeField, Min(0.1f)] private float _standingHeight = 1.8f;
        [SerializeField, Min(0.1f)] private float _crouchingHeight = 1.1f;
        [Tooltip("Distance from the top of the body down to the camera.")]
        [SerializeField, Min(0f)] private float _eyeOffsetFromTop = 0.15f;
        [Tooltip("How fast the body height changes when crouching, in m/s.")]
        [SerializeField, Min(0.1f)] private float _crouchTransitionSpeed = 5f;

        [Header("Look")]
        [Tooltip("Degrees per mouse count.")]
        [SerializeField, Min(0f)] private float _mouseSensitivity = 0.1f;
        [Tooltip("Degrees per second at full stick tilt.")]
        [SerializeField, Min(0f)] private float _stickSensitivity = 160f;
        [SerializeField, Range(0f, 89f)] private float _maxPitch = 85f;

        public float WalkSpeed => _walkSpeed;
        public float SprintSpeed => _sprintSpeed;
        public float CrouchSpeed => _crouchSpeed;
        public float GroundAcceleration => _groundAcceleration;
        public float AirAcceleration => _airAcceleration;
        public float Gravity => _gravity;
        public float JumpHeight => _jumpHeight;
        public float CoyoteTime => _coyoteTime;
        public float JumpBufferTime => _jumpBufferTime;
        public float StandingHeight => _standingHeight;
        public float CrouchingHeight => _crouchingHeight;
        public float EyeOffsetFromTop => _eyeOffsetFromTop;
        public float CrouchTransitionSpeed => _crouchTransitionSpeed;
        public float MouseSensitivity => _mouseSensitivity;
        public float StickSensitivity => _stickSensitivity;
        public float MaxPitch => _maxPitch;
    }
}
