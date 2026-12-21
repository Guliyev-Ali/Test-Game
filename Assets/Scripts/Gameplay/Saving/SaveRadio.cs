using System.Collections;
using TestGame.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// An old radio on the wall: the save point. E plays this radio's voice fragment and saves the game through
    /// <see cref="Checkpoint"/>. It cannot be used while an enemy is hunting the player. The voice clip comes from
    /// zone B; until then a short burst of static plays.
    /// </summary>
    [NoAutoStaticsCleanup] // The cached placeholder clip is checked for null before use.
    public sealed class SaveRadio : MonoBehaviour, IInteractable, IInteractorPrompt
    {
        private const string UsePrompt = "Press E to use the radio";
        private const string DangerPrompt = "Not now, something is near";

        [Tooltip("Stable unique id of this radio. The final scene will count which fragments were heard.")]
        [SerializeField] private string _radioId = "radio_01";
        [SerializeField] private AudioSource _voice;
        [Tooltip("This radio's fragment of the voice. Empty: placeholder static.")]
        [SerializeField] private AudioClip _clip;
        [Tooltip("Small lamp that blinks while the radio plays. Optional.")]
        [SerializeField] private Light _lamp;
        [SerializeField, Min(0f)] private float _cooldown = 2f;

        private static AudioClip _static;
        private float _readyTime;
        private Coroutine _blink;

        public string InteractionPrompt => Time.time < _readyTime ? string.Empty : UsePrompt;

        public string RadioId => _radioId;

        string IInteractorPrompt.GetPromptFor(GameObject interactor) =>
            Time.time < _readyTime ? string.Empty
            : IsPlayerHunted() ? DangerPrompt
            : UsePrompt;

        private void Awake()
        {
            if (_lamp != null)
                _lamp.enabled = false;
        }

        public bool CanInteract(GameObject interactor) =>
            isActiveAndEnabled && Time.time >= _readyTime && !IsPlayerHunted();

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor))
                return;

            AudioClip clip = _clip != null ? _clip : StaticClip();
            _readyTime = Time.time + Mathf.Max(_cooldown, clip.length);
            if (_voice != null)
            {
                _voice.Stop();
                _voice.PlayOneShot(clip);
            }
            else
            {
                AudioSource.PlayClipAtPoint(clip, transform.position);
            }

            if (_lamp != null)
            {
                if (_blink != null)
                    StopCoroutine(_blink);
                _blink = StartCoroutine(Blink(clip.length));
            }

            Checkpoint.Save(interactor, _radioId);
        }

        private static bool IsPlayerHunted()
        {
            foreach (EnemyAI enemy in EnemyAI.Active)
            {
                if (enemy != null && enemy.IsHunting)
                    return true;
            }

            return false;
        }

        private IEnumerator Blink(float duration)
        {
            float end = Time.time + duration;
            while (Time.time < end)
            {
                _lamp.enabled = Mathf.PerlinNoise(Time.time * 12f, 0.5f) > 0.4f;
                yield return null;
            }

            _lamp.enabled = false;
            _blink = null;
        }

        // Placeholder: 1.5 s of crackling static that swells and fades.
        private static AudioClip StaticClip()
        {
            if (_static != null)
                return _static;

            const int rate = 22050;
            int samples = Mathf.RoundToInt(rate * 1.5f);
            var data = new float[samples];
            var random = new System.Random(217);
            float low = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float envelope = Mathf.Sin(t * Mathf.PI) * (0.6f + 0.4f * Mathf.Sin(t * 37f));
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                low += (noise - low) * 0.35f; // Soften the hiss a little.
                float crackle = random.NextDouble() < 0.002 ? (float)(random.NextDouble() - 0.5) * 1.6f : 0f;
                data[i] = Mathf.Clamp((low * 0.35f + crackle) * envelope, -1f, 1f);
            }

            _static = AudioClip.Create("RadioStatic", samples, 1, rate, false);
            _static.SetData(data, 0);
            return _static;
        }
    }
}
