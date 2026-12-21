using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>Tunable numbers for health, healing and death. One asset per kind of creature.</summary>
    [CreateAssetMenu(fileName = "HealthConfig", menuName = "Test Game/Gameplay/Health Config")]
    public sealed class HealthConfig : ScriptableObject
    {
        [Header("Health")]
        [SerializeField, Min(1f)] private float _maxHealth = 100f;
        [Tooltip("Seconds after a hit during which further hits are ignored, so one attack is not counted twice.")]
        [SerializeField, Min(0f)] private float _hitCooldown = 0.3f;

        [Header("Painkillers (instant)")]
        [SerializeField, Min(0f)] private float _painkillerHeal = 25f;

        [Header("Bandage (slow, stronger)")]
        [SerializeField, Min(0f)] private float _bandageHeal = 40f;
        [SerializeField, Min(0.1f)] private float _bandageDuration = 4f;
        [Tooltip("A hit stops the bandage; the part not healed yet is lost.")]
        [SerializeField] private bool _damageInterruptsBandage = true;

        [Header("Death")]
        [Tooltip("Seconds from death to restarting the level. Used by the player only.")]
        [SerializeField, Min(0f)] private float _restartDelay = 3f;

        public float MaxHealth => _maxHealth;
        public float HitCooldown => _hitCooldown;
        public float PainkillerHeal => _painkillerHeal;
        public float BandageHeal => _bandageHeal;
        public float BandageDuration => _bandageDuration;
        public bool DamageInterruptsBandage => _damageInterruptsBandage;
        public float RestartDelay => _restartDelay;
    }
}
