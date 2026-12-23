using System;
using TestGame.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// The heartbeat the player hears when health is low (in the red). The lower the health, the faster and louder
    /// it beats; an enemy close by pushes it further. The beat sound comes from zone B; until then a soft generated
    /// "lub-dub" plays. Other systems can read <see cref="Fear"/> (0 calm, 1 terrified) at any health.
    /// </summary>
    [NoAutoStaticsCleanup] // The cached placeholder clip is checked for null before use.
    public sealed class Heartbeat : MonoBehaviour
    {
        [SerializeField] private Health _health;
        [Tooltip("2D source for the beat.")]
        [SerializeField] private AudioSource _source;
        [Tooltip("One heartbeat. Empty: a generated placeholder.")]
        [SerializeField] private AudioClip _beat;

        [Header("Fear")]
        [Tooltip("An awake enemy starts to frighten from this distance, in metres.")]
        [SerializeField, Min(1f)] private float _enemyRange = 15f;
        [Tooltip("Share of the fear an enemy causes when it is not hunting the player.")]
        [SerializeField, Range(0f, 1f)] private float _unawareEnemyShare = 0.45f;
        [Tooltip("The heartbeat is heard only below this health share (the red zone).")]
        [SerializeField, Range(0f, 1f)] private float _lowHealthShare = 0.3f;
        [Tooltip("How fast fear rises and falls, per second.")]
        [SerializeField, Min(0.01f)] private float _riseSpeed = 1.2f;
        [SerializeField, Min(0.01f)] private float _fallSpeed = 0.2f;

        [Header("Beat")]
        [Tooltip("Beats per minute just below the red line.")]
        [SerializeField, Min(20f)] private float _calmRate = 85f;
        [Tooltip("Beats per minute near death.")]
        [SerializeField, Min(20f)] private float _panicRate = 160f;
        [SerializeField, Range(0f, 1f)] private float _calmVolume = 0.35f;
        [SerializeField, Range(0f, 1f)] private float _panicVolume = 0.85f;

        private static AudioClip _placeholder;
        private float _nextBeat;

        /// <summary>0 calm, 1 terrified.</summary>
        public float Fear { get; private set; }

        /// <summary>Raised on every beat, with the current fear.</summary>
        public event Action<float> Beat;

        public float BeatsPerMinute => Mathf.Lerp(_calmRate, _panicRate, Fear);

        private void OnEnable() => GameEvents.DemoEnded += OnDemoEnded;

        private void OnDisable() => GameEvents.DemoEnded -= OnDemoEnded;

        // The end screen is silent; a restart loads the level with a new heartbeat.
        private void OnDemoEnded()
        {
            Fear = 0f;
            if (_source != null)
                _source.Stop();
            enabled = false;
        }

        private void Update()
        {
            if (_health != null && !_health.IsAlive)
                return;

            float target = Mathf.Max(EnemyFear(), HealthFear());
            float speed = target > Fear ? _riseSpeed : _fallSpeed;
            Fear = Mathf.MoveTowards(Fear, target, speed * Time.deltaTime);

            // Silent while health is above the red line.
            if (HealthFear() <= 0f || Time.time < _nextBeat)
                return;

            _nextBeat = Time.time + 60f / BeatsPerMinute;
            AudioClip clip = _beat != null ? _beat : Placeholder();
            if (_source != null)
                _source.PlayOneShot(clip, Mathf.Lerp(_calmVolume, _panicVolume, Fear));
            Beat?.Invoke(Fear);
        }

        private float EnemyFear()
        {
            float fear = 0f;
            Vector3 here = transform.position;
            foreach (EnemyAI enemy in EnemyAI.Active)
            {
                if (enemy == null || enemy.IsDormant || enemy.State == EnemyState.Dead)
                    continue;

                float distance = Vector3.Distance(here, enemy.transform.position);
                float closeness = 1f - Mathf.Clamp01(distance / _enemyRange);
                fear = Mathf.Max(fear, closeness * (enemy.IsHunting ? 1f : _unawareEnemyShare));
            }

            return fear;
        }

        private float HealthFear()
        {
            if (_health == null || _lowHealthShare <= 0f)
                return 0f;

            float share = _health.Current / _health.Max;
            return share >= _lowHealthShare ? 0f : 1f - share / _lowHealthShare;
        }

        // Placeholder beat: two soft low thumps ("lub-dub").
        private static AudioClip Placeholder()
        {
            if (_placeholder != null)
                return _placeholder;

            const int rate = 22050;
            int samples = Mathf.RoundToInt(rate * 0.45f);
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / rate;
                data[i] = Thump(t, 0f, 1f) + Thump(t, 0.17f, 0.7f);
            }

            _placeholder = AudioClip.Create("HeartbeatPlaceholder", samples, 1, rate, false);
            _placeholder.SetData(data, 0);
            return _placeholder;
        }

        private static float Thump(float t, float start, float strength)
        {
            float local = t - start;
            if (local < 0f)
                return 0f;

            float envelope = Mathf.Exp(-local * 28f) * Mathf.Clamp01(local * 400f);
            return Mathf.Sin(2f * Mathf.PI * 52f * local) * envelope * strength;
        }
    }
}
