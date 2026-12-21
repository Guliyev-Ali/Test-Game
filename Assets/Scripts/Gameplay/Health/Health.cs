using System;
using System.Collections;
using TestGame.Core;
using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// Health of the player, an enemy or a breakable object. Takes damage through <see cref="IDamageable"/>,
    /// heals with medicine and reports death. Only the player's health should report to the HUD.
    /// </summary>
    public sealed class Health : MonoBehaviour, IDamageable
    {
        [SerializeField] private HealthConfig _config;
        [Tooltip("Send changes to the HUD through GameEvents.HealthChanged. Turn on for the player only.")]
        [SerializeField] private bool _reportToHud;

        private float _current;
        private float _lastHitTime = float.NegativeInfinity;
        private Coroutine _bandage;

        /// <summary>Raised after damage was applied (also for the killing blow).</summary>
        public event Action<DamageInfo> Damaged;

        /// <summary>Raised once when health reaches zero.</summary>
        public event Action<Health> Died;

        /// <summary>Raised after any change of the current value.</summary>
        public event Action<Health> Changed;

        /// <summary>
        /// Optional rule that scales incoming damage, for example armour that only a weak spot gets through.
        /// Returns a multiplier; 1 is full damage.
        /// </summary>
        public Func<DamageInfo, float> DamageScaler { get; set; }

        public float Current => _current;
        public float Max => _config.MaxHealth;
        public bool IsAlive => _current > 0f;
        public bool IsBandaging => _bandage != null;

        private void Awake() => _current = _config.MaxHealth;

        // Start, not Awake: HUD listeners subscribe in their OnEnable.
        private void Start() => Report();

        private void OnDisable() => StopBandage();

        public void TakeDamage(DamageInfo damage)
        {
            if (!IsAlive || damage.Amount <= 0f || Time.time < _lastHitTime + _config.HitCooldown)
                return;

            if (DamageScaler != null)
            {
                float scale = Mathf.Max(0f, DamageScaler(damage));
                damage = new DamageInfo(damage.Amount * scale, damage.Source);
            }

            _lastHitTime = Time.time;
            if (_config.DamageInterruptsBandage)
                StopBandage();

            SetCurrent(_current - damage.Amount);
            Damaged?.Invoke(damage);

            if (!IsAlive)
            {
                StopBandage();
                Died?.Invoke(this);
            }
        }

        /// <summary>Adds health at once. Returns false when dead or already full.</summary>
        public bool Heal(float amount)
        {
            if (!IsAlive || amount <= 0f || _current >= Max)
                return false;

            SetCurrent(_current + amount);
            return true;
        }

        /// <summary>
        /// Uses one medicine. Returns false when it would do nothing (dead, full, or a bandage is already on),
        /// so the inventory can keep the item.
        /// </summary>
        public bool UseMedicine(MedicineType type)
        {
            if (!IsAlive || _current >= Max)
                return false;

            switch (type)
            {
                case MedicineType.Painkillers:
                    return Heal(_config.PainkillerHeal);
                case MedicineType.Bandage:
                    if (IsBandaging || !isActiveAndEnabled)
                        return false;

                    _bandage = StartCoroutine(HealOverTime(_config.BandageHeal, _config.BandageDuration));
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Sets health back to full, for example after a restart or when loading a save.</summary>
        public void ResetHealth()
        {
            StopBandage();
            _lastHitTime = float.NegativeInfinity;
            SetCurrent(Max);
        }

        /// <summary>Sets health to a saved value, for loading a checkpoint.</summary>
        internal void RestoreCurrent(float value)
        {
            StopBandage();
            _lastHitTime = float.NegativeInfinity;
            SetCurrent(value);
        }

        private IEnumerator HealOverTime(float amount, float duration)
        {
            float healed = 0f;
            while (healed < amount && IsAlive)
            {
                yield return null;

                float step = Mathf.Min(amount * Time.deltaTime / duration, amount - healed);
                healed += step;
                if (!Heal(step) && _current >= Max)
                    break;
            }

            _bandage = null;
        }

        private void StopBandage()
        {
            if (_bandage == null)
                return;

            StopCoroutine(_bandage);
            _bandage = null;
        }

        private void SetCurrent(float value)
        {
            float clamped = Mathf.Clamp(value, 0f, Max);
            if (clamped == _current)
                return;

            _current = clamped;
            Changed?.Invoke(this);
            Report();
        }

        private void Report()
        {
            if (_reportToHud)
                GameEvents.RaiseHealthChanged(new HealthChangedEvent(_current, Max));
        }
    }
}
