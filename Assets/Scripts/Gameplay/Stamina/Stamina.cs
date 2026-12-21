using System;
using TestGame.Core;
using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// The player's stamina. Sprinting and jumping use it; it comes back after a short rest. Running dry leaves
    /// the player exhausted: no sprint until it is partly back. Other actions (melee later) spend it through
    /// <see cref="TrySpend"/>. Reports to the HUD through <see cref="GameEvents.StaminaChanged"/>.
    /// </summary>
    public sealed class Stamina : MonoBehaviour
    {
        [SerializeField] private StaminaConfig _config;

        private float _current;
        private float _lastUseTime = float.NegativeInfinity;
        private bool _usedThisFrame;
        private bool _moving;
        private int _reportedValue = -1;

        /// <summary>Raised when the player runs dry and when the exhaustion ends.</summary>
        public event Action<Stamina> ExhaustionChanged;

        public float Current => _current;
        public float Max => _config.MaxStamina;
        public bool IsExhausted { get; private set; }

        /// <summary>True when there is stamina to sprint and the player is not exhausted.</summary>
        public bool CanSprint => !IsExhausted && _current > 0f;

        private void Awake() => _current = _config.MaxStamina;

        // Start, not Awake: HUD listeners subscribe in their OnEnable.
        private void Start() => Report(force: true);

        /// <summary>Uses stamina for a continuous action this frame, such as sprinting.</summary>
        public void Drain(float perSecond) => Use(perSecond * Time.deltaTime);

        /// <summary>
        /// Spends a fixed amount for a one-off action (a jump, a melee swing). Returns false and spends nothing
        /// when the player is exhausted or has nothing left. A swing with less than the full cost still goes
        /// through and empties the bar.
        /// </summary>
        public bool TrySpend(float amount)
        {
            if (IsExhausted || _current <= 0f)
                return false;

            Use(amount);
            return true;
        }

        /// <summary>Cost of a jump from the config, for the motor.</summary>
        public float JumpCost => _config.JumpCost;

        /// <summary>Cost of one second of sprint from the config, for the motor.</summary>
        public float SprintCostPerSecond => _config.SprintCostPerSecond;

        /// <summary>Tells the stamina whether the player is moving, so it recovers slower on the move.</summary>
        public void SetMoving(bool moving) => _moving = moving;

        /// <summary>Sets the value directly, for loading a save.</summary>
        public void SetCurrent(float value)
        {
            _current = Mathf.Clamp(value, 0f, Max);
            SetExhausted(false);
            Report(force: true);
        }

        private void Use(float amount)
        {
            if (amount <= 0f)
                return;

            _current = Mathf.Max(0f, _current - amount);
            _lastUseTime = Time.time;
            _usedThisFrame = true;
            if (_current <= 0f)
                SetExhausted(true);
        }

        private void LateUpdate()
        {
            if (!_usedThisFrame)
                Recover();

            _usedThisFrame = false;
            if (IsExhausted && _current >= _config.ExhaustedUntil)
                SetExhausted(false);

            Report(force: false);
        }

        private void Recover()
        {
            float delay = _config.RecoveryDelay + (IsExhausted ? _config.ExhaustedExtraDelay : 0f);
            if (_current >= Max || Time.time < _lastUseTime + delay)
                return;

            float rate = _config.RecoveryPerSecond * (_moving ? _config.RecoveryWhileMovingShare : 1f);
            _current = Mathf.Min(Max, _current + rate * Time.deltaTime);
        }

        private void SetExhausted(bool exhausted)
        {
            if (IsExhausted == exhausted)
                return;

            IsExhausted = exhausted;
            ExhaustionChanged?.Invoke(this);
        }

        private void Report(bool force)
        {
            int value = Mathf.CeilToInt(_current);
            if (!force && value == _reportedValue)
                return;

            _reportedValue = value;
            GameEvents.RaiseStaminaChanged(new StaminaChangedEvent(_current, Max));
        }
    }
}
