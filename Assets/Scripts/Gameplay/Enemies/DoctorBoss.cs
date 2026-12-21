using System;
using System.Collections;
using TestGame.Core;
using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// The Doctor's boss fight. Its many arms shield it, so shots from the front do less damage. Every few
    /// seconds of the hunt it stops and reaches up to the operating lamp with all its arms: for that moment its body
    /// glows red, is open, and every shot does full damage. Shots in the back always do full damage.
    /// </summary>
    [RequireComponent(typeof(EnemyAI), typeof(Health))]
    public sealed class DoctorBoss : MonoBehaviour
    {
        [Header("Shield")]
        [Tooltip("Damage share that gets through the arms from the front.")]
        [SerializeField, Range(0f, 1f)] private float _guardedDamageShare = 0.4f;
        [Tooltip("A hit counts as from behind when it comes from more than this angle off the Doctor's face.")]
        [SerializeField, Range(90f, 180f)] private float _behindAngle = 110f;

        [Header("Reaching for the lamp")]
        [Tooltip("Seconds of hunting between two reaches, picked at random in this range.")]
        [SerializeField] private Vector2 _reachInterval = new Vector2(4f, 6f);
        [SerializeField, Min(0.5f)] private float _reachDuration = 3f;
        [Tooltip("Colour the body glows while it is open to full damage.")]
        [SerializeField] private Color _openColor = new Color(0.85f, 0.12f, 0.08f);
        [Tooltip("The lamp it reaches for. It flickers during the reach. Optional.")]
        [SerializeField] private Light _lamp;

        private EnemyAI _ai;
        private Health _health;
        private EnemyBodyAnimator _body;
        private float _huntTime;
        private float _nextReach;
        private Coroutine _reach;
        private float _lampIntensity;
        private Renderer[] _renderers = Array.Empty<Renderer>();
        private MaterialPropertyBlock _glow;

        /// <summary>Raised when a reach starts (true) and ends (false).</summary>
        public event Action<DoctorBoss, bool> ReachChanged;

        /// <summary>Raised when a shot hits the shield and does reduced damage.</summary>
        public event Action<DoctorBoss> Blocked;

        public bool IsReaching { get; private set; }

        private void Awake()
        {
            _ai = GetComponent<EnemyAI>();
            _health = GetComponent<Health>();
            _body = GetComponent<EnemyBodyAnimator>();
            _nextReach = NextInterval();
            _renderers = GetComponentsInChildren<Renderer>();
            _glow = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            _health.DamageScaler = ScaleDamage;
            _ai.Died += OnDied;
        }

        private void OnDisable()
        {
            if (_health.DamageScaler == ScaleDamage)
                _health.DamageScaler = null;
            _ai.Died -= OnDied;
            EndReach();
        }

        private void Update()
        {
            if (IsReaching)
            {
                SetGlow(0.55f + 0.45f * Mathf.Sin(Time.time * 10f));
                return;
            }

            if (!_ai.IsHunting)
                return;

            // Time keeps counting during strikes; the reach waits only until the strike is over.
            _huntTime += Time.deltaTime;
            if (_huntTime >= _nextReach && _ai.State != EnemyState.Attack)
                _reach = StartCoroutine(Reach());
        }

        private float ScaleDamage(DamageInfo damage)
        {
            if (IsReaching || !_health.IsAlive)
                return 1f;

            if (damage.Source != null)
            {
                Vector3 toSource = damage.Source.transform.position - transform.position;
                toSource.y = 0f;
                if (toSource.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, toSource) > _behindAngle)
                    return 1f;
            }

            Blocked?.Invoke(this);
            return _guardedDamageShare;
        }

        private IEnumerator Reach()
        {
            _lampIntensity = _lamp != null ? _lamp.intensity : 0f;
            IsReaching = true;
            _ai.SetHeld(true);
            if (_body != null)
                _body.SetArmsUp(true, 0.6f);
            ReachChanged?.Invoke(this, true);

            float end = Time.time + _reachDuration;
            while (IsReaching && Time.time < end)
            {
                if (_lamp != null)
                    _lamp.intensity = _lampIntensity * (Mathf.PerlinNoise(Time.time * 9f, 0.3f) > 0.45f ? 1f : 0.3f);
                yield return null;
            }

            _reach = null;
            EndReach();
        }

        private void EndReach()
        {
            if (_reach != null)
            {
                StopCoroutine(_reach);
                _reach = null;
            }

            if (!IsReaching)
                return;

            IsReaching = false;
            if (_lamp != null)
                _lamp.intensity = _lampIntensity;
            _huntTime = 0f;
            _nextReach = NextInterval();
            if (_body != null)
                _body.SetArmsUp(false, 0.3f);
            SetGlow(0f);
            _ai.SetHeld(false);
            ReachChanged?.Invoke(this, false);
        }

        private void OnDied(EnemyAI ai) => EndReach();

        private void SetGlow(float amount)
        {
            foreach (Renderer part in _renderers)
            {
                if (part == null)
                    continue;

                if (amount <= 0f)
                {
                    part.SetPropertyBlock(null);
                    continue;
                }

                part.GetPropertyBlock(_glow);
                Color baseColor = part.sharedMaterial != null && part.sharedMaterial.HasProperty("_BaseColor")
                    ? part.sharedMaterial.GetColor("_BaseColor")
                    : Color.white;
                _glow.SetColor("_BaseColor", Color.Lerp(baseColor, _openColor, amount));
                part.SetPropertyBlock(_glow);
            }
        }

        private float NextInterval() =>
            UnityEngine.Random.Range(Mathf.Min(_reachInterval.x, _reachInterval.y), Mathf.Max(_reachInterval.x, _reachInterval.y));
    }
}
