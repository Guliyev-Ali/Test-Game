using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace TestGame.Gameplay
{
    /// <summary>
    /// One scripted scare. Fires when the player enters the trigger zone, or when another object calls
    /// <see cref="Fire"/> (a door, a pickup, a UnityEvent). Then it plays a sound, flickers lights, invokes configured
    /// reactions and shows, hides or pushes objects. Placement and content in levels are done by zone B.
    /// </summary>
    public sealed class ScareTrigger : MonoBehaviour
    {
        [Header("Start")]
        [Tooltip("Stable unique id, used later by saving (A-08) so a fired scare does not repeat after loading.")]
        [SerializeField] private string _scareId;
        [Tooltip("Fire when the player walks into this object's trigger collider.")]
        [SerializeField] private bool _fireOnPlayerEnter = true;
        [SerializeField] private string _playerTag = "Player";
        [Tooltip("Fire only once. Turn off for scares that may repeat.")]
        [SerializeField] private bool _fireOnce = true;
        [Tooltip("Seconds between the start and the effects.")]
        [SerializeField, Min(0f)] private float _delay;

        [Header("Lights")]
        [SerializeField] private Light[] _lights = Array.Empty<Light>();
        [Tooltip("Optional luminous meshes in the same order as Lights.")]
        [SerializeField] private Renderer[] _diffusers = Array.Empty<Renderer>();
        [Tooltip("Seconds of flickering. 0 skips the flicker and applies the end state at once.")]
        [SerializeField, Min(0f)] private float _flickerDuration = 1.5f;
        [Tooltip("Random time range, in seconds, between two light toggles.")]
        [SerializeField] private Vector2 _flickerInterval = new Vector2(0.22f, 0.38f);
        [SerializeField] private ScareLightEndState _lightsAfter = ScareLightEndState.Restore;

        [Header("Sound")]
        [Tooltip("Optional source, for 3D settings or a mixer group. Without it the clip plays at this object's position.")]
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip _clip;
        [SerializeField, Range(0f, 1f)] private float _volume = 1f;

        [Header("Objects")]
        [SerializeField] private GameObject[] _showObjects = Array.Empty<GameObject>();
        [SerializeField] private GameObject[] _hideObjects = Array.Empty<GameObject>();
        [Tooltip("Seconds after which the shown objects disappear again. 0 keeps them shown.")]
        [SerializeField, Min(0f)] private float _hideShownAfter;
        [SerializeField] private Rigidbody[] _pushBodies = Array.Empty<Rigidbody>();
        [Tooltip("Impulse in this object's local space (Z = forward of the trigger).")]
        [SerializeField] private Vector3 _localPushImpulse = new Vector3(0f, 1f, 3f);

        [Header("Hooks")]
        [Tooltip("Extra reactions set up in the Inspector (for example, a door slams).")]
        [SerializeField] private UnityEvent _onFired = new UnityEvent();

        private bool[] _lightStatesBefore = Array.Empty<bool>();
        private IEnumerator _routine;
        private bool _temporaryObjectsVisible;
        private int _revision;
        private bool _lightsChanged;

        /// <summary>Raised when the scare's effects start.</summary>
        public event Action<ScareTrigger> Fired;

        public string ScareId => _scareId;

        /// <summary>True after the scare has fired at least once (or was marked as fired by loading).</summary>
        public bool HasFired { get; private set; }

        /// <summary>True from the start until all timed effects have finished.</summary>
        public bool IsPlaying => _routine != null;

        /// <summary>Starts the scare. Ignored while it plays, or when it is one-shot and already fired.</summary>
        public void Fire()
        {
            if (!isActiveAndEnabled || IsPlaying || (_fireOnce && HasFired))
                return;

            HasFired = true;
            // Claim the run before callbacks can call Fire again.
            _routine = Play(++_revision);
            StartCoroutine(_routine);
        }

        /// <summary>Marks the scare as already seen without playing it. For loading a save.</summary>
        public void MarkAsFired() => HasFired = true;

        /// <summary>Arms the scare again so it can fire.</summary>
        public void ResetScare()
        {
            StopPlaying();
            HasFired = false;
        }

        private void Awake()
        {
            _lightStatesBefore = new bool[_lights.Length];
            if (_fireOnPlayerEnter && !HasTriggerCollider())
                Debug.LogWarning($"{nameof(ScareTrigger)} '{name}' fires on player enter but has no trigger collider.", this);
        }

        private void OnDisable() => StopPlaying();

        private void OnTriggerEnter(Collider other)
        {
            if (_fireOnPlayerEnter && IsPlayer(other))
                Fire();
        }

        private IEnumerator Play(int revision)
        {
            if (_delay > 0f)
                yield return new WaitForSeconds(_delay);

            PlaySound();
            Fired?.Invoke(this);
            if (revision != _revision) yield break;
            _onFired.Invoke();
            if (revision != _revision) yield break;

            _temporaryObjectsVisible = _hideShownAfter > 0f && _showObjects.Length > 0;
            SetActive(_showObjects, true);
            if (revision != _revision) yield break;
            SetActive(_hideObjects, false);
            if (revision != _revision) yield break;
            PushBodies();

            float hideAt = Time.time + _hideShownAfter;
            float endTime = Time.time + _flickerDuration;
            float nextToggle = Time.time;
            float min = Mathf.Max(0.2f, Mathf.Min(_flickerInterval.x, _flickerInterval.y));
            float max = Mathf.Max(min, Mathf.Max(_flickerInterval.x, _flickerInterval.y));
            if (_lights.Length > 0)
                RememberLights();

            // Both deadlines are independent, even when a flicker interval spans the hide time.
            while (_lightsChanged || _temporaryObjectsVisible)
            {
                if (_temporaryObjectsVisible && Time.time >= hideAt)
                {
                    HideTemporaryObjects();
                    if (revision != _revision) yield break;
                }

                if (_lightsChanged && Time.time >= endTime)
                    ApplyLightEndState();
                else if (_lightsChanged && Time.time >= nextToggle)
                {
                    for (int i = 0; i < _lights.Length; i++)
                    {
                        if (_lights[i] != null)
                            SetLight(i, !_lights[i].enabled);
                    }

                    nextToggle = Time.time + UnityEngine.Random.Range(min, max);
                }

                if (_lightsChanged || _temporaryObjectsVisible)
                    yield return null;
            }

            _routine = null;
        }

        private void HideTemporaryObjects()
        {
            if (!_temporaryObjectsVisible) return;

            _temporaryObjectsVisible = false;
            SetActive(_showObjects, false);
        }

        private void RememberLights()
        {
            for (int i = 0; i < _lights.Length; i++)
                _lightStatesBefore[i] = _lights[i] != null && _lights[i].enabled;

            _lightsChanged = true;
        }

        private void ApplyLightEndState()
        {
            if (!_lightsChanged)
                return;

            for (int i = 0; i < _lights.Length; i++)
            {
                if (_lights[i] == null)
                    continue;

                SetLight(i, _lightsAfter switch
                {
                    ScareLightEndState.Off => false,
                    ScareLightEndState.On => true,
                    _ => i < _lightStatesBefore.Length && _lightStatesBefore[i]
                });
            }

            _lightsChanged = false;
        }

        private void SetLight(int index, bool enabled)
        {
            _lights[index].enabled = enabled;
            if (index < _diffusers.Length && _diffusers[index] != null)
                _diffusers[index].enabled = enabled;
        }

        // Interrupted scares (object disabled, reset) must not leave lights stuck mid-flicker.
        private void StopPlaying()
        {
            _revision++;
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }

            ApplyLightEndState();
            HideTemporaryObjects();
        }

        private void PlaySound()
        {
            if (_clip == null)
                return;

            if (_audioSource != null)
                _audioSource.PlayOneShot(_clip, _volume);
            else
                AudioSource.PlayClipAtPoint(_clip, transform.position, _volume);
        }

        private void PushBodies()
        {
            Vector3 impulse = transform.TransformDirection(_localPushImpulse);
            foreach (Rigidbody body in _pushBodies)
            {
                if (body != null && !body.isKinematic)
                    body.AddForce(impulse, ForceMode.Impulse);
            }
        }

        private static void SetActive(GameObject[] objects, bool active)
        {
            foreach (GameObject target in objects)
            {
                if (target != null)
                    target.SetActive(active);
            }
        }

        private bool IsPlayer(Collider other) =>
            other.CompareTag(_playerTag) || other.transform.root.CompareTag(_playerTag);

        private bool HasTriggerCollider()
        {
            foreach (Collider collider in GetComponents<Collider>())
            {
                if (collider.isTrigger && collider.enabled)
                    return true;
            }

            return false;
        }
    }
}
