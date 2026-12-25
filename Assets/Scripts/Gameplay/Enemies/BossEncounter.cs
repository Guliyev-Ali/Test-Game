using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace TestGame.Gameplay
{
    /// <summary>
    /// Starts a boss fight: the boss sleeps until the player walks into this trigger, then a scare plays (for
    /// example the lights go out) and the boss wakes after a short delay. Reports when the boss is dead.
    /// </summary>
    public sealed class BossEncounter : MonoBehaviour
    {
        [SerializeField] private EnemyAI _boss;
        [Tooltip("Scare that opens the fight, for example the lights going out. Optional.")]
        [SerializeField] private ScareTrigger _openingScare;
        [Tooltip("Seconds between the scare and the boss waking up.")]
        [SerializeField, Min(0f)] private float _wakeDelay = 2f;
        [SerializeField] private string _playerTag = "Player";
        [Tooltip("Reactions in the Inspector when the boss dies (doors open, the ending starts).")]
        [SerializeField] private UnityEvent _onDefeated = new UnityEvent();

        /// <summary>Raised once when the fight starts.</summary>
        public event Action<BossEncounter> Started;

        /// <summary>Raised once when the boss dies.</summary>
        public event Action<BossEncounter> Defeated;

        public EnemyAI Boss => _boss;
        public bool HasStarted { get; private set; }
        public bool IsDefeated { get; private set; }

        private void Awake()
        {
            if (_boss != null)
                _boss.SetDormant();
        }

        private void OnEnable()
        {
            if (_boss != null)
                _boss.Died += OnBossDied;
        }

        private void OnDisable()
        {
            if (_boss != null)
                _boss.Died -= OnBossDied;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag(_playerTag) || other.transform.root.CompareTag(_playerTag))
                Begin();
        }

        /// <summary>Starts the fight now, for example from a door or a cutscene.</summary>
        public void Begin()
        {
            if (HasStarted || IsDefeated || _boss == null)
                return;

            HasStarted = true;
            if (_openingScare != null)
                _openingScare.Fire();
            Started?.Invoke(this);
            StartCoroutine(WakeLater());
        }

        /// <summary>Marks the fight as won without playing anything. For loading a save.</summary>
        internal void MarkAsDefeated()
        {
            HasStarted = true;
            IsDefeated = true;
        }

        private IEnumerator WakeLater()
        {
            if (_wakeDelay > 0f)
                yield return new WaitForSeconds(_wakeDelay);

            if (_boss != null)
                _boss.Wake();
        }

        private void OnBossDied(EnemyAI boss)
        {
            if (IsDefeated)
                return;

            IsDefeated = true;
            Defeated?.Invoke(this);
            _onDefeated.Invoke();
        }
    }
}
