using System.Collections;
using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// What happens when the player dies: controls stop, the view drops to the floor and the level restarts
    /// after a delay. The death screen itself is UI (zone B), driven by HealthChanged.IsDead.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class PlayerDeath : MonoBehaviour
    {
        [SerializeField] private HealthConfig _config;
        [Tooltip("Turned off on death so the player can no longer move, look or interact.")]
        [SerializeField] private Behaviour[] _disableOnDeath = System.Array.Empty<Behaviour>();
        [Tooltip("Camera pivot that falls to the floor on death. Optional.")]
        [SerializeField] private Transform _view;
        [SerializeField, Min(0f)] private float _fallHeight = 1.4f;
        [SerializeField, Min(0.01f)] private float _fallDuration = 0.6f;

        private Health _health;

        public bool IsDead { get; private set; }

        private void Awake() => _health = GetComponent<Health>();

        private void OnEnable() => _health.Died += OnDied;

        private void OnDisable() => _health.Died -= OnDied;

        private void OnDied(Health _)
        {
            if (IsDead)
                return;

            IsDead = true;
            foreach (Behaviour behaviour in _disableOnDeath)
            {
                if (behaviour != null)
                    behaviour.enabled = false;
            }

            StartCoroutine(DieAndRestart());
        }

        private IEnumerator DieAndRestart()
        {
            if (_view != null)
            {
                Vector3 from = _view.localPosition;
                Vector3 to = from + Vector3.down * _fallHeight;
                Quaternion fromRotation = _view.localRotation;
                Quaternion toRotation = fromRotation * Quaternion.Euler(0f, 0f, 70f);
                for (float t = 0f; t < 1f; t += Time.deltaTime / _fallDuration)
                {
                    float eased = 1f - (1f - t) * (1f - t);
                    _view.localPosition = Vector3.Lerp(from, to, eased);
                    _view.localRotation = Quaternion.Slerp(fromRotation, toRotation, eased);
                    yield return null;
                }
            }

            float wait = _config.RestartDelay - (_view != null ? _fallDuration : 0f);
            if (wait > 0f)
                yield return new WaitForSeconds(wait);

            LevelRestart.Restart();
        }
    }
}
