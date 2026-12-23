using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// Sounds of a door: a creak while it swings and a slam when it shuts. Sits next to its
    /// <see cref="InteractableDoor"/>. Doors put into place by a checkpoint stay silent. Empty clips are silent.
    /// </summary>
    [RequireComponent(typeof(InteractableDoor))]
    public sealed class DoorAudio : MonoBehaviour
    {
        [Tooltip("Played when the door starts to open or close.")]
        [SerializeField] private AudioClip _creak;
        [Tooltip("Played when the door has shut.")]
        [SerializeField] private AudioClip _slam;
        [SerializeField, Range(0f, 1f)] private float _creakVolume = 0.7f;
        [SerializeField, Range(0f, 1f)] private float _slamVolume = 0.8f;
        [Tooltip("Metres at which the door can no longer be heard.")]
        [SerializeField, Min(1f)] private float _hearingDistance = 18f;
        [Tooltip("Optional: made by itself when empty.")]
        [SerializeField] private AudioSource _source;

        private InteractableDoor _door;

        private void Awake()
        {
            _door = GetComponent<InteractableDoor>();
            if (_source != null)
                return;

            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 1f;
            _source.rolloffMode = AudioRolloffMode.Linear;
            _source.minDistance = 1.5f;
            _source.maxDistance = Mathf.Max(2f, _hearingDistance);
        }

        private void OnEnable()
        {
            _door.MoveStarted += OnMoveStarted;
            _door.MoveFinished += OnMoveFinished;
        }

        private void OnDisable()
        {
            _door.MoveStarted -= OnMoveStarted;
            _door.MoveFinished -= OnMoveFinished;
        }

        private void OnMoveStarted(InteractableDoor door) => Play(_creak, _creakVolume);

        private void OnMoveFinished(InteractableDoor door)
        {
            if (!door.IsOpen)
                Play(_slam, _slamVolume);
        }

        // A new sound replaces the last one: the slam ends the creak.
        private void Play(AudioClip clip, float volume)
        {
            if (clip == null)
                return;

            _source.clip = clip;
            _source.volume = volume;
            _source.Play();
        }
    }
}
