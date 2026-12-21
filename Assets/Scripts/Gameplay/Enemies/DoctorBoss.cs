using System;
using System.Collections;
using TestGame.Core;
using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// What makes the Doctor a boss rather than a plain enemy (with a lot of health in its config, and a head that
    /// takes double damage through a <see cref="WeakSpot"/>): heavy fire in a short time staggers it for a moment,
    /// and below half health it gets angry, moving and striking faster.
    /// </summary>
    [RequireComponent(typeof(EnemyAI), typeof(Health))]
    public sealed class DoctorBoss : MonoBehaviour
    {
        [Header("Stagger")]
        [Tooltip("Damage within the stagger window that makes it stagger.")]
        [SerializeField, Min(1f)] private float _staggerDamage = 90f;
        [SerializeField, Min(0.1f)] private float _staggerWindow = 1.5f;
        [SerializeField, Min(0.1f)] private float _staggerDuration = 1.2f;
        [Tooltip("Seconds after a stagger before the next one can happen.")]
        [SerializeField, Min(0f)] private float _staggerCooldown = 6f;

        [Header("Rage")]
        [Tooltip("Below this share of health it gets angry.")]
        [SerializeField, Range(0f, 1f)] private float _rageHealthShare = 0.5f;
        [SerializeField, Min(1f)] private float _rageMoveSpeed = 1.35f;
        [SerializeField, Min(1f)] private float _rageAttackSpeed = 1.4f;

        private EnemyAI _ai;
        private Health _health;
        private EnemyBodyAnimator _body;
        private float _recentDamage;
        private float _windowStart = float.NegativeInfinity;
        private float _nextStaggerTime;
        private Coroutine _stagger;

        /// <summary>Raised when a stagger starts.</summary>
        public event Action<DoctorBoss> Staggered;

        /// <summary>Raised once when it gets angry.</summary>
        public event Action<DoctorBoss> Enraged;

        public bool IsStaggered => _stagger != null;
        public bool IsEnraged { get; private set; }

        private void Awake()
        {
            _ai = GetComponent<EnemyAI>();
            _health = GetComponent<Health>();
            _body = GetComponent<EnemyBodyAnimator>();
        }

        private void OnEnable()
        {
            _health.Damaged += OnDamaged;
            _ai.Died += OnDied;
        }

        private void OnDisable()
        {
            _health.Damaged -= OnDamaged;
            _ai.Died -= OnDied;
            StopStagger();
        }

        private void OnDamaged(DamageInfo damage)
        {
            if (!_health.IsAlive)
                return;

            if (Time.time > _windowStart + _staggerWindow)
            {
                _windowStart = Time.time;
                _recentDamage = 0f;
            }

            _recentDamage += damage.Amount;
            if (_recentDamage >= _staggerDamage && Time.time >= _nextStaggerTime && _stagger == null)
                _stagger = StartCoroutine(Stagger());

            if (!IsEnraged && _health.Current <= _health.Max * _rageHealthShare)
                Enrage();
        }

        private IEnumerator Stagger()
        {
            _recentDamage = 0f;
            _nextStaggerTime = Time.time + _staggerDuration + _staggerCooldown;
            _ai.SetHeld(true);
            if (_body != null)
                _body.Stagger(_staggerDuration);
            Staggered?.Invoke(this);

            yield return new WaitForSeconds(_staggerDuration);

            _stagger = null;
            _ai.SetHeld(false);
        }

        private void Enrage()
        {
            IsEnraged = true;
            _ai.SpeedMultiplier = _rageMoveSpeed;
            _ai.AttackSpeedMultiplier = _rageAttackSpeed;
            if (_body != null)
                _body.TwitchSpeedMultiplier = 2.5f;
            Enraged?.Invoke(this);
        }

        private void StopStagger()
        {
            if (_stagger == null)
                return;

            StopCoroutine(_stagger);
            _stagger = null;
            _ai.SetHeld(false);
        }

        private void OnDied(EnemyAI ai) => StopStagger();
    }
}
