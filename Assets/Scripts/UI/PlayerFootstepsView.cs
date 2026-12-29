using UnityEngine;

namespace TestGame.UI
{
    /// <summary>
    /// One sound per foot plant, driven by the camera's gait rather than a second stride clock.
    /// </summary>
    public sealed class PlayerFootstepsView : MonoBehaviour
    {
        private const float SprintSpeedThreshold = 5.2f;
        private const float CrouchSpeedThreshold = 3f;

        [Header("References")]
        [SerializeField] private AudioSource _source;
        [SerializeField] private AudioClip[] _clips;

        [Header("Volume")]
        [SerializeField, Range(0f, 1f)] private float _walkVolume = 0.73f;
        [SerializeField, Range(0f, 1f)] private float _sprintVolume = 0.85f;
        [SerializeField, Range(0f, 1f)] private float _crouchVolume = 0.46f;

        [SerializeField, Range(0f, 0.2f)] private float _pitchJitter = 0.025f;

        private int _lastClip = -1;
        private float _nextAllowed;

        private void Awake()
        {
            if (_source == null)
                _source = GetComponent<AudioSource>();

            if (_source == null)
            {
                _source = gameObject.AddComponent<AudioSource>();
                _source.playOnAwake = false;
                _source.spatialBlend = 0f;
            }
        }

        public void PlayStep(float speed)
        {
            if (!isActiveAndEnabled || Time.time < _nextAllowed || _clips == null || _clips.Length == 0)
                return;

            int index = Random.Range(0, _clips.Length);
            if (_clips.Length > 1 && index == _lastClip)
                index = (index + 1) % _clips.Length;

            AudioClip clip = _clips[index];
            if (clip == null)
                return;

            _lastClip = index;
            _nextAllowed = Time.time + 0.34f;
            bool sprint = speed >= SprintSpeedThreshold;
            _source.volume = sprint ? _sprintVolume : speed < CrouchSpeedThreshold ? _crouchVolume : _walkVolume;
            _source.pitch = (sprint ? 1f : 0.96f) + Random.Range(-_pitchJitter, _pitchJitter);
            _source.clip = clip;
            _source.Play();
        }
    }
}
