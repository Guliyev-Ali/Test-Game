using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>Walks, sprints, crouches, jumps and falls using a CharacterController.</summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInputReader))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        // Small constant push that keeps the controller touching the floor.
        private const float GroundedFallSpeed = 2f;

        // The headroom probe is slightly thinner than the body so it does not catch on walls.
        private const float ProbeRadiusScale = 0.9f;

        [SerializeField] private PlayerConfig _config;
        [SerializeField] private Transform _cameraPivot;
        [Tooltip("Sprinting and jumping use it. Optional: without it sprinting is unlimited.")]
        [SerializeField] private Stamina _stamina;

        private CharacterController _controller;
        private PlayerInputReader _input;
        private Vector3 _horizontalVelocity;
        private float _verticalSpeed;
        private float _lastGroundedTime = float.NegativeInfinity;
        private float _lastJumpPressTime = float.NegativeInfinity;

        public bool IsGrounded => _controller.isGrounded;
        public bool IsCrouching { get; private set; }
        public bool IsSprinting { get; private set; }

        /// <summary>Multiplies the walking speed, for example while aiming. 1 is normal.</summary>
        public float SpeedScale { get; set; } = 1f;

        /// <summary>True while something (aiming) does not allow sprinting.</summary>
        public bool SprintBlocked { get; set; }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _input = GetComponent<PlayerInputReader>();
            ApplyHeight(_config.StandingHeight);
        }

        private void Update()
        {
            // In the pause menu a jump press would otherwise cost stamina and start when the game resumes.
            if (Time.timeScale == 0f)
                return;

            UpdateCrouch();
            UpdateMovement();
        }

        private void UpdateCrouch()
        {
            IsCrouching = _input.IsCrouchHeld || (IsCrouching && !HasRoomToStand());

            float target = IsCrouching ? _config.CrouchingHeight : _config.StandingHeight;
            if (!Mathf.Approximately(_controller.height, target))
            {
                ApplyHeight(Mathf.MoveTowards(
                    _controller.height, target, _config.CrouchTransitionSpeed * Time.deltaTime));
            }
        }

        private void UpdateMovement()
        {
            Vector2 move = _input.Move;
            bool hasStamina = _stamina == null || _stamina.CanSprint;
            IsSprinting = _input.IsSprintHeld && !IsCrouching && move.y > 0.1f && hasStamina && !SprintBlocked;
            if (_stamina != null)
            {
                _stamina.SetMoving(move.sqrMagnitude > 0.01f);
                if (IsSprinting && _controller.isGrounded)
                    _stamina.Drain(SprintCost);
            }

            float speed = IsCrouching ? _config.CrouchSpeed
                : IsSprinting ? _config.SprintSpeed
                : _config.WalkSpeed;
            speed *= SpeedScale;
            Vector3 targetVelocity = transform.TransformDirection(new Vector3(move.x, 0f, move.y)) * speed;

            bool wasGrounded = _controller.isGrounded;
            float acceleration = wasGrounded ? _config.GroundAcceleration : _config.AirAcceleration;
            _horizontalVelocity = Vector3.MoveTowards(
                _horizontalVelocity, targetVelocity, acceleration * Time.deltaTime);

            bool jumped = TryStartJump(wasGrounded);
            if (!jumped)
            {
                _verticalSpeed = wasGrounded
                    ? -GroundedFallSpeed
                    : _verticalSpeed - _config.Gravity * Time.deltaTime;
            }

            CollisionFlags hits = _controller.Move(
                (_horizontalVelocity + Vector3.up * _verticalSpeed) * Time.deltaTime);

            if ((hits & CollisionFlags.Above) != 0 && _verticalSpeed > 0f)
            {
                _verticalSpeed = 0f; // Bumped the ceiling: fall instead of sticking to it.
            }

            if (wasGrounded && !jumped && !_controller.isGrounded && !TrySnapToGround())
            {
                _verticalSpeed = 0f; // Walked off a ledge: start the fall from rest.
            }
        }

        /// <summary>Starts a jump if one was pressed recently and the feet were on the ground recently.</summary>
        private bool TryStartJump(bool isGrounded)
        {
            if (isGrounded)
            {
                _lastGroundedTime = Time.time;
            }

            if (_input.WasJumpPressed)
            {
                _lastJumpPressTime = Time.time;
            }

            if (IsCrouching
                || Time.time - _lastJumpPressTime > _config.JumpBufferTime
                || Time.time - _lastGroundedTime > _config.CoyoteTime)
            {
                return false;
            }

            // Forget both times so one press gives exactly one jump.
            _lastJumpPressTime = float.NegativeInfinity;
            _lastGroundedTime = float.NegativeInfinity;
            _verticalSpeed = Mathf.Sqrt(2f * _config.Gravity * _config.JumpHeight);
            if (_stamina != null)
                _stamina.TrySpend(_stamina.JumpCost); // The jump itself always works.
            return true;
        }

        /// <summary>Keeps the feet on stairs and slopes when walking down.</summary>
        private bool TrySnapToGround()
        {
            // A ray under the body's centre sees the next stair, not the edge of the one being left.
            Vector3 origin = transform.position + Vector3.up * _controller.radius;
            float distance = _controller.radius + _controller.skinWidth + _controller.stepOffset;

            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, distance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || Vector3.Angle(hit.normal, Vector3.up) > _controller.slopeLimit)
            {
                return false;
            }

            _controller.Move(Vector3.down * _controller.stepOffset); // Stops at the first contact.
            return true;
        }

        private float SprintCost => _stamina.SprintCostPerSecond;

        private bool HasRoomToStand()
        {
            float radius = _controller.radius * ProbeRadiusScale;
            Vector3 origin = transform.position + Vector3.up * (_controller.height - _controller.radius);
            float distance = _config.StandingHeight - _controller.height
                + _controller.radius - radius + _controller.skinWidth;

            return !Physics.SphereCast(origin, radius, Vector3.up, out _, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void ApplyHeight(float height)
        {
            // The pivot of the player is at the feet, so the body shrinks from the top.
            _controller.height = height;
            _controller.center = Vector3.up * (height * 0.5f);
            _cameraPivot.localPosition = Vector3.up * (height - _config.EyeOffsetFromTop);
        }
    }
}
