using System;
using System.Collections;
using TestGame.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// The end of the demo, on the old tape recorder: after the boss falls the player's controls stop, the recorder
    /// plays its tape, the screen fades to black and "To be continued" appears. The proper end screen is UI
    /// (zone B); until it exists this component draws a plain placeholder.
    /// </summary>
    [NoAutoStaticsCleanup] // ResetForPlayMode clears Reached when Play Mode starts.
    public sealed class DemoEnding : MonoBehaviour
    {
        [Tooltip("The ending starts when this boss fight is won. Optional: Begin can be called directly.")]
        [SerializeField] private BossEncounter _encounter;
        [SerializeField] private AudioSource _tape;
        [Tooltip("The recording. Empty: placeholder tape hiss for Fallback Tape Length.")]
        [SerializeField] private AudioClip _tapeClip;
        [SerializeField, Min(0f)] private float _delayBeforeTape = 2f;
        [SerializeField, Min(0f)] private float _fallbackTapeLength = 6f;
        [SerializeField, Min(0.1f)] private float _fadeDuration = 2.5f;
        [SerializeField] private string _message = "To be continued";
        [Tooltip("Draw a plain black screen with the message until zone B's end screen exists. " +
                 "It is skipped anyway when a root Canvas named \"HUD\" is in the scene.")]
        [SerializeField] private bool _drawPlaceholderScreen = true;
        [SerializeField] private string _playerTag = "Player";

        private float _fade;
        private GUIStyle _style;

        /// <summary>Raised when the tape starts.</summary>
        public event Action<DemoEnding> TapeStarted;

        /// <summary>Raised when the screen has gone black and the message shows.</summary>
        public event Action<DemoEnding> Finished;

        /// <summary>True once any demo ending has finished in this play session. For the UI.</summary>
        public static bool Reached { get; private set; }

        public bool HasStarted { get; private set; }

        public string Message => _message;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlayMode() => Reached = false;

        private void OnEnable()
        {
            if (_encounter != null)
                _encounter.Defeated += OnDefeated;
        }

        private void OnDisable()
        {
            if (_encounter != null)
                _encounter.Defeated -= OnDefeated;
        }

        // A save made after the boss fell has no fight left to win: go straight to the ending.
        private void Start()
        {
            if (_encounter != null && _encounter.IsDefeated)
                Begin();
        }

        private void OnDefeated(BossEncounter encounter) => Begin();

        /// <summary>Starts the ending once.</summary>
        public void Begin()
        {
            if (HasStarted || !isActiveAndEnabled)
                return;

            HasStarted = true;
            StartCoroutine(Play());
        }

        private IEnumerator Play()
        {
            if (_delayBeforeTape > 0f)
                yield return new WaitForSeconds(_delayBeforeTape);

            StopPlayer();
            AudioClip clip = _tapeClip != null ? _tapeClip : HissClip(_fallbackTapeLength);
            float length = clip != null ? clip.length : _fallbackTapeLength;
            if (_tape != null && clip != null)
            {
                _tape.clip = clip;
                _tape.Play();
            }

            TapeStarted?.Invoke(this);

            // The pause menu stops the game time but not the sound: hold the tape until the game goes on.
            bool held = false;
            for (float t = 0f; t < length; t += Time.deltaTime)
            {
                bool paused = Time.timeScale == 0f;
                if (_tape != null && paused != held)
                {
                    if (paused)
                        _tape.Pause();
                    else
                        _tape.UnPause();
                }

                held = paused;
                yield return null;
            }

            if (IsHudPresent())
                _drawPlaceholderScreen = false;
            GameEvents.RaiseDemoEnded();
            Checkpoint.Clear(); // Restart on the end screen begins a new game, not the last save.
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / _fadeDuration)
            {
                _fade = t;
                yield return null;
            }

            _fade = 1f;
            Reached = true;
            Finished?.Invoke(this);
        }

        // Placeholder: quiet tape hiss with a click at the start and the end.
        private static AudioClip HissClip(float seconds)
        {
            if (seconds <= 0f)
                return null;

            const int rate = 22050;
            int samples = Mathf.RoundToInt(rate * seconds);
            var data = new float[samples];
            var random = new System.Random(612);
            float low = 0f;
            int click = rate / 40;
            for (int i = 0; i < samples; i++)
            {
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                low += (noise - low) * 0.08f;
                float wow = 0.8f + 0.2f * Mathf.Sin(i * 6.2832f * 0.7f / rate);
                bool clicking = i < click || i > samples - click;
                data[i] = clicking ? noise * 0.5f : low * 0.25f * wow;
            }

            AudioClip hiss = AudioClip.Create("TapeHiss", samples, 1, rate, false);
            hiss.SetData(data, 0);
            return hiss;
        }

        // Controls stop so the player listens to the tape and cannot walk around a black screen.
        private void StopPlayer()
        {
            GameObject player = GameObject.FindWithTag(_playerTag);
            if (player == null)
                return;

            // Close the inventory first: closing turns the player's parts back on, and the guns go off below.
            if (player.TryGetComponent(out Inventory inventory))
                inventory.SetOpen(false);
            if (player.TryGetComponent(out PlayerInputReader input))
                input.enabled = false;
            foreach (Gun gun in player.GetComponentsInChildren<Gun>())
                gun.enabled = false;
        }

        // Same name convention as the health overlay: zone B's HUD canvas draws the real end screen.
        private static bool IsHudPresent()
        {
            foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
            {
                if (canvas.isRootCanvas && canvas.name.IndexOf("HUD", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }

            return false;
        }

        private void OnGUI()
        {
            if (!_drawPlaceholderScreen || _fade <= 0f)
                return;

            Color before = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, _fade);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = before;

            if (!Reached)
                return;

            _style ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Max(24, Screen.height / 18),
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.85f, 0.85f, 0.85f) }
            };
            GUI.Label(new Rect(0f, 0f, Screen.width, Screen.height), _message, _style);
        }
    }
}
