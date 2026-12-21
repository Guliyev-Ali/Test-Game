using System.Collections;
using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// Code-driven motion for a placeholder enemy body until real animations exist: the arms twitch all the time,
    /// rise during a strike's wind-up and swing down when it lands; on death the body falls over.
    /// </summary>
    [RequireComponent(typeof(EnemyAI))]
    public sealed class EnemyBodyAnimator : MonoBehaviour
    {
        [Tooltip("Arm pivots at the shoulders. They rotate around their local X axis.")]
        [SerializeField] private Transform[] _arms = System.Array.Empty<Transform>();
        [Tooltip("Body pivot at the feet that tips over on death. Optional.")]
        [SerializeField] private Transform _body;

        [Header("Arms")]
        [SerializeField] private float _raiseAngle = 120f;
        [SerializeField, Min(0f)] private float _twitchAngle = 12f;
        [SerializeField, Min(0f)] private float _twitchSpeed = 3f;
        [Tooltip("How fast the arms drop after the hit, as a share of the full raise per second.")]
        [SerializeField, Min(0.1f)] private float _swingSpeed = 8f;

        [Header("Death")]
        [SerializeField] private float _deathTilt = -85f;
        [SerializeField, Min(0.01f)] private float _deathDuration = 0.9f;

        private EnemyAI _ai;
        private Quaternion[] _restRotations;
        private float _raise;
        private float _raiseTarget;
        private float _raiseSpeed = 1f;

        private void Awake()
        {
            _ai = GetComponent<EnemyAI>();
            _restRotations = new Quaternion[_arms.Length];
            for (int i = 0; i < _arms.Length; i++)
            {
                if (_arms[i] != null)
                    _restRotations[i] = _arms[i].localRotation;
            }
        }

        private void OnEnable()
        {
            _ai.AttackStarted += OnAttackStarted;
            _ai.AttackLanded += OnAttackLanded;
            _ai.Died += OnDied;
        }

        private void OnDisable()
        {
            _ai.AttackStarted -= OnAttackStarted;
            _ai.AttackLanded -= OnAttackLanded;
            _ai.Died -= OnDied;
        }

        private void LateUpdate()
        {
            _raise = Mathf.MoveTowards(_raise, _raiseTarget, _raiseSpeed * Time.deltaTime);
            bool alive = _ai.State != EnemyState.Dead;
            for (int i = 0; i < _arms.Length; i++)
            {
                if (_arms[i] == null)
                    continue;

                float twitch = alive ? Mathf.Sin(Time.time * _twitchSpeed + i * 1.7f) * _twitchAngle : 0f;
                _arms[i].localRotation = _restRotations[i] * Quaternion.Euler(-_raise * _raiseAngle + twitch, 0f, 0f);
            }
        }

        /// <summary>Raises the arms high and keeps them there (a boss phase), or lowers them again.</summary>
        public void SetArmsUp(bool up, float seconds = 0.5f)
        {
            _raiseTarget = up ? 1.25f : 0f;
            _raiseSpeed = 1.25f / Mathf.Max(seconds, 0.05f);
        }

        private void OnAttackStarted(EnemyAI ai)
        {
            _raiseTarget = 1f;
            _raiseSpeed = 1f / Mathf.Max(ai.Config.AttackWindup, 0.05f);
        }

        private void OnAttackLanded(EnemyAI ai, bool hit)
        {
            _raiseTarget = 0f;
            _raiseSpeed = _swingSpeed;
        }

        private void OnDied(EnemyAI ai)
        {
            _raiseTarget = 0f;
            _raiseSpeed = _swingSpeed;
            if (_body != null)
                StartCoroutine(Fall());
        }

        private IEnumerator Fall()
        {
            Quaternion from = _body.localRotation;
            Quaternion to = from * Quaternion.Euler(_deathTilt, 0f, 0f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / _deathDuration)
            {
                float eased = t * t;
                _body.localRotation = Quaternion.Slerp(from, to, eased);
                yield return null;
            }

            _body.localRotation = to;
        }
    }
}
