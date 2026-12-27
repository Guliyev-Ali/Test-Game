using UnityEngine;

namespace TestGame.Levels
{
    /// <summary>
    /// Two-floor hospital elevator. The car rides between floors, the doors play their
    /// legacy animation clips, and the floor indicator shows the current floor.
    /// </summary>
    public sealed class Elevator : MonoBehaviour
    {
        public enum State
        {
            Idle,
            Opening,
            Open,
            Closing,
            Moving,
        }

        [System.Serializable]
        public sealed class Frame
        {
            [Tooltip("Legacy Animation on the outer frame of this floor.")]
            public Animation animation;
            [Tooltip("Blocks the shaft opening while the car is not serving this floor.")]
            public BoxCollider blocker;
            [Tooltip("Indicator digit \"1\" of this floor.")]
            public Transform digit1;
            [Tooltip("Indicator digit \"2\" of this floor.")]
            public Transform digit2;
        }

        private const string DoorsOpenClip = "Elevator_DoorsOpen";
        private const string DoorsCloseClip = "Elevator_DoorsClose";
        private const float InactiveDigitScale = 0f;
        private const float ActiveDigitScale = 1f;

        [Header("Car")]
        [SerializeField] private Transform _carPivot;
        [SerializeField] private Animation _carAnimation;
        [SerializeField] private BoxCollider _carBlocker;
        [Tooltip("Indicator digit \"1\" on the car display.")]
        [SerializeField] private Transform _carDigit1;
        [Tooltip("Indicator digit \"2\" on the car display.")]
        [SerializeField] private Transform _carDigit2;

        [Header("Floors")]
        [SerializeField] private Frame[] _frames;
        [SerializeField] private float _floorHeight = 3.55f;
        [Tooltip("Seconds the car takes to travel between two neighbouring floors.")]
        [SerializeField, Min(0.1f)] private float _rideDuration = 4.5f;
        [Tooltip("Peak offset of the car rumble while it is moving, in metres.")]
        [SerializeField, Min(0f)] private float _shakeAmplitude = 0.012f;
        [Tooltip("Rumble speed while the car is moving.")]
        [SerializeField, Min(0f)] private float _shakeFrequency = 16f;
        [SerializeField, Min(0.1f)] private float _doorOpenTime = 2.5f;
        [SerializeField, Min(0.1f)] private float _doorCloseTime = 2.55f;
        [SerializeField, Min(0f)] private float _autoCloseDelay = 6f;

        [Header("Cabin audio")]
        [SerializeField] private AudioSource _speaker;
        [SerializeField] private AudioClip _drive;
        [SerializeField] private AudioClip _slide;
        private bool _audioPaused;

        private State _state = State.Idle;
        private int _currentFloor;
        private int _targetFloor;
        private int _pendingFloor = -1;
        private float _stateTime;
        private float _openTimer;
        private float _moveFromY;
        private float _moveToY;
        private float _moveBaseX;
        private float _moveBaseZ;
        private float _moveDuration;
        private float _moveElapsed;
        private Vector3 _lastCarPos;
        private CharacterController _player;

        public State CurrentState => _state;
        public int CurrentFloor => _currentFloor;
        public bool IsMoving => _state == State.Moving;
        public bool IsOpen => _state == State.Open;
        public bool IsBusy => _state != State.Idle && _state != State.Open;

        private void Awake()
        {
            if (_carPivot == null) return;

            _currentFloor = Mathf.Clamp(Mathf.RoundToInt(_carPivot.localPosition.y / _floorHeight),
                0, Mathf.Max(0, _frames.Length - 1));
            _targetFloor = _currentFloor;
            Vector3 local = _carPivot.localPosition;
            _carPivot.localPosition = new Vector3(local.x, _currentFloor * _floorHeight, local.z);
            _lastCarPos = _carPivot.position;
            UpdateBlockers();
            UpdateIndicators();
        }

        private void Update()
        {
            if (_carPivot == null) return;

            bool paused = Time.timeScale == 0f;
            if (_speaker != null && paused != _audioPaused)
            {
                if (paused) _speaker.Pause();
                else _speaker.UnPause();
                _audioPaused = paused;
            }

            _stateTime += Time.deltaTime;

            switch (_state)
            {
                case State.Opening:
                    if (_stateTime >= _doorOpenTime)
                    {
                        _state = State.Open;
                        _stateTime = 0f;
                        _openTimer = _pendingFloor >= 0 ? 0.4f : _autoCloseDelay;
                    }
                    break;

                case State.Open:
                    if (IsPlayerInDoorZone())
                        _openTimer = Mathf.Max(_openTimer, 0.75f);
                    else
                        _openTimer -= Time.deltaTime;
                    if (_openTimer <= 0f)
                        StartClosing();
                    break;

                case State.Closing:
                    if (_stateTime >= _doorCloseTime)
                    {
                        _state = State.Idle;
                        _stateTime = 0f;
                        int next = _pendingFloor;
                        _pendingFloor = -1;
                        if (next >= 0 && next != _currentFloor)
                            StartMoving(next);
                    }
                    break;

                case State.Moving:
                    UpdateMove();
                    break;
            }

            UpdateBlockers();
            UpdateIndicators();
        }

        private void LateUpdate()
        {
            if (_carPivot == null) return;

            Vector3 carPos = _carPivot.position;
            float delta = carPos.y - _lastCarPos.y;
            _lastCarPos = carPos;
            if (Mathf.Abs(delta) < 1e-6f) return;

            if (_player == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) _player = player.GetComponent<CharacterController>();
            }
            if (_player == null || !_player.enabled) return;

            // Ride along only while standing inside the car.
            Vector3 local = _carPivot.InverseTransformPoint(_player.transform.position);
            if (Mathf.Abs(local.x) <= 1.1f && Mathf.Abs(local.z) <= 1.1f
                && local.y > -0.3f && local.y < 3f)
            {
                _player.Move(Vector3.up * delta);
            }
        }

        /// <summary>Called by the buttons inside the car and by the call button on a floor.</summary>
        public void RequestFloor(int floor, bool fromCallButton)
        {
            if (_carPivot == null || _frames == null || floor < 0 || floor >= _frames.Length) return;
            if (_state == State.Moving) return;

            if (floor == _currentFloor)
            {
                switch (_state)
                {
                    case State.Idle:
                        StartOpening();
                        break;
                    case State.Open:
                        if (!fromCallButton && !IsPlayerInDoorZone())
                            StartClosing();
                        break;
                    case State.Closing:
                        if (!fromCallButton)
                            _pendingFloor = -1;
                        break;
                }
                return;
            }

            switch (_state)
            {
                case State.Idle:
                    StartMoving(floor);
                    break;
                case State.Open:
                    _pendingFloor = floor;
                    if (!IsPlayerInDoorZone())
                        StartClosing();
                    else
                        _openTimer = 0.5f;
                    break;
                case State.Opening:
                case State.Closing:
                    _pendingFloor = floor;
                    break;
            }
        }

        private void StartOpening()
        {
            PlaySound(_slide, _doorOpenTime, 0.72f);
            _state = State.Opening;
            _stateTime = 0f;
            PlayDoors(DoorsOpenClip);
        }

        private void StartClosing()
        {
            PlaySound(_slide, _doorCloseTime, 0.48f);
            _state = State.Closing;
            _stateTime = 0f;
            PlayDoors(DoorsCloseClip);
        }

        private void StartMoving(int floor)
        {
            _targetFloor = floor;
            _state = State.Moving;
            _stateTime = 0f;
            Vector3 local = _carPivot.localPosition;
            _moveFromY = local.y;
            _moveToY = floor * _floorHeight;
            _moveBaseX = local.x;
            _moveBaseZ = local.z;
            _moveDuration = _rideDuration * Mathf.Max(1, Mathf.Abs(floor - _currentFloor));
            PlaySound(_drive, _moveDuration, 0.66f);
            _moveElapsed = 0f;
        }

        private void PlaySound(AudioClip clip, float duration, float volume)
        {
            if (_speaker == null || clip == null) return;
            _speaker.clip = clip;
            _speaker.pitch = clip.length / Mathf.Max(0.01f, duration);
            _speaker.volume = volume;
            _speaker.Play();
        }

        private void UpdateMove()
        {
            _moveElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_moveElapsed / Mathf.Max(0.01f, _moveDuration));
            float smooth = t * t * (3f - 2f * t);
            float y = Mathf.Lerp(_moveFromY, _moveToY, smooth);

            // Small mechanical rumble while the car travels; it fades in and out at the ends.
            float shakeX = 0f;
            float shakeY = 0f;
            float shakeZ = 0f;
            if (_shakeAmplitude > 0f && _shakeFrequency > 0f)
            {
                float envelope = Mathf.Clamp01(Mathf.Min(t, 1f - t) * 8f);
                float time = Time.time * _shakeFrequency;
                shakeX = (Mathf.PerlinNoise(time, 0.37f) * 2f - 1f) * _shakeAmplitude * envelope;
                shakeZ = (Mathf.PerlinNoise(0.71f, time) * 2f - 1f) * _shakeAmplitude * envelope;
                shakeY = (Mathf.PerlinNoise(time, time + 5.3f) * 2f - 1f) * _shakeAmplitude * 0.5f * envelope;
            }

            if (t >= 1f)
            {
                _carPivot.localPosition = new Vector3(_moveBaseX, _moveToY, _moveBaseZ);
                _currentFloor = _targetFloor;
                _state = State.Idle;
                _stateTime = 0f;
                StartOpening();
                return;
            }

            _carPivot.localPosition = new Vector3(_moveBaseX + shakeX, y + shakeY, _moveBaseZ + shakeZ);
        }

        private void PlayDoors(string clipName)
        {
            PlayClip(_carAnimation, clipName);
            if (_frames != null && _currentFloor >= 0 && _currentFloor < _frames.Length)
                PlayClip(_frames[_currentFloor].animation, clipName);
        }

        private static void PlayClip(Animation animation, string clipName)
        {
            if (animation == null || animation.GetClip(clipName) == null) return;
            animation.Stop();
            animation.Play(clipName);
        }

        private void UpdateIndicators()
        {
            if (_frames == null) return;
            int shown = _state == State.Moving ? _targetFloor : _currentFloor;
            // The floor digit is a steady 7-segment display: the active digit stays at full
            // size, the other one is hidden. No scaling pulse or zoom when the floor changes.
            float scale1 = shown == 0 ? ActiveDigitScale : InactiveDigitScale;
            float scale2 = shown == 1 ? ActiveDigitScale : InactiveDigitScale;
            if (_carDigit1 != null) _carDigit1.localScale = new Vector3(scale1, scale1, scale1);
            if (_carDigit2 != null) _carDigit2.localScale = new Vector3(scale2, scale2, scale2);
            for (int i = 0; i < _frames.Length; i++)
            {
                Frame frame = _frames[i];
                if (frame == null) continue;
                if (frame.digit1 != null) frame.digit1.localScale = new Vector3(scale1, scale1, scale1);
                if (frame.digit2 != null) frame.digit2.localScale = new Vector3(scale2, scale2, scale2);
            }
        }

        private void UpdateBlockers()
        {
            bool doorsOpen = _state == State.Open;
            SetBlocker(_carBlocker, !doorsOpen);
            if (_frames == null) return;
            for (int i = 0; i < _frames.Length; i++)
            {
                Frame frame = _frames[i];
                if (frame == null) continue;
                SetBlocker(frame.blocker, !(doorsOpen && i == _currentFloor));
            }
        }

        private void SetBlocker(BoxCollider blocker, bool wanted)
        {
            if (blocker == null) return;
            if (!wanted)
            {
                if (blocker.enabled) blocker.enabled = false;
                return;
            }
            if (blocker.enabled) return;
            // Never switch a blocker on while the player stands inside it.
            if (_player != null && _player.enabled && blocker.bounds.Intersects(_player.bounds))
                return;
            blocker.enabled = true;
        }

        private bool IsPlayerInDoorZone()
        {
            if (_carPivot == null) return false;
            if (_player == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) _player = player.GetComponent<CharacterController>();
            }
            if (_player == null || !_player.enabled) return false;

            // The doorway strip: from just outside the car to the door plane (the car wall is at x = -1.08,
            // the player capsule radius is 0.35, so a centre at x < -0.85 means the body touches the doors).
            Vector3 local = _carPivot.InverseTransformPoint(_player.transform.position);
            return local.x > -1.75f && local.x < -0.85f
                && Mathf.Abs(local.z) < 1.05f
                && local.y > -0.3f && local.y < 2.4f;
        }
    }
}
