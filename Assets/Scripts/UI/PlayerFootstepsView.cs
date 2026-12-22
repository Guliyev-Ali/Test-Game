using UnityEngine;

namespace TestGame.UI
{
    /// <summary>
    /// First-person footstep audio. Watches the player's grounded horizontal movement and plays a random
    /// step clip every stride. Presentation only: reads the player transform and controller, never changes
    /// gameplay state.
    /// </summary>
    public sealed class PlayerFootstepsView : MonoBehaviour
    {
        private const string PlayerTag = "Player";
        private const float MaxSoundSpeed = 12f;
        private const float SprintSpeedThreshold = 5.2f;
        private const float CrouchSpeedThreshold = 3f;

        [Header("References")]
        [SerializeField] private Transform _player;
        [SerializeField] private CharacterController _controller;
        [SerializeField] private AudioSource _source;
        [SerializeField] private AudioClip[] _clips;

        [Header("Stride (metres per step)")]
        [SerializeField, Min(0.1f)] private float _walkStride = 1.25f;
        [SerializeField, Min(0.1f)] private float _sprintStride = 1.7f;
        [SerializeField, Min(0.1f)] private float _crouchStride = 0.7f;

        [Header("Volume")]
        [SerializeField, Range(0f, 1f)] private float _walkVolume = 0.9f;
        [SerializeField, Range(0f, 1f)] private float _sprintVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float _crouchVolume = 0.6f;

        [Header("Timing")]
        [SerializeField, Min(0f)] private float _minSpeed = 0.8f;
        [SerializeField, Range(0f, 0.2f)] private float _maxFrameDeltaTime = 0.1f;
        [SerializeField, Range(0f, 0.2f)] private float _pitchJitter = 0.05f;

        private Vector3 _lastPosition;
        private float _strideProgress;
        private int _lastClip = -1;

        private void Awake()
        {
            if (_player == null)
            {
                GameObject playerObject = GameObject.FindWithTag(PlayerTag);
                if (playerObject != null)
                    _player = playerObject.transform;
            }

            if (_controller == null && _player != null)
                _controller = _player.GetComponent<CharacterController>();

            if (_source == null)
                _source = GetComponent<AudioSource>();

            if (_source == null)
            {
                _source = gameObject.AddComponent<AudioSource>();
                _source.playOnAwake = false;
                _source.spatialBlend = 0f;
            }
        }

        private void OnEnable()
        {
            _lastPosition = _player != null ? _player.position : Vector3.zero;
            _strideProgress = 0f;
        }

        private void Update()
        {
            if (_player == null || _source == null)
                return;

            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f || deltaTime > _maxFrameDeltaTime)
            {
                _lastPosition = _player.position;
                return;
            }

            Vector3 position = _player.position;
            Vector3 step = position - _lastPosition;
            _lastPosition = position;
            step.y = 0f;

            float speed = step.magnitude / deltaTime;
            bool grounded = _controller == null || _controller.isGrounded;
            if (!grounded || speed < _minSpeed || speed > MaxSoundSpeed)
            {
                _strideProgress = 0f;
                return;
            }

            float stride;
            float volume;
            if (speed < CrouchSpeedThreshold)
            {
                stride = _crouchStride;
                volume = _crouchVolume;
            }
            else if (speed >= SprintSpeedThreshold)
            {
                stride = _sprintStride;
                volume = _sprintVolume;
            }
            else
            {
                stride = _walkStride;
                volume = _walkVolume;
            }

            _strideProgress += step.magnitude;
            if (_strideProgress < stride)
                return;

            _strideProgress -= stride;
            PlayStep(volume);
        }

        private void PlayStep(float volume)
        {
            if (_clips == null || _clips.Length == 0)
                return;

            int index = Random.Range(0, _clips.Length);
            if (_clips.Length > 1 && index == _lastClip)
                index = (index + 1) % _clips.Length;

            AudioClip clip = _clips[index];
            if (clip == null)
                return;

            _lastClip = index;
            _source.pitch = 1f + Random.Range(-_pitchJitter, _pitchJitter);
            _source.PlayOneShot(clip, volume);
        }
    }
}
