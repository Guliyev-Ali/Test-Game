using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>Tunable numbers for the player's stamina: how fast sprinting uses it and how it comes back.</summary>
    [CreateAssetMenu(fileName = "StaminaConfig", menuName = "Test Game/Gameplay/Stamina Config")]
    public sealed class StaminaConfig : ScriptableObject
    {
        [SerializeField, Min(1f)] private float _maxStamina = 100f;

        [Header("Use")]
        [Tooltip("Stamina per second while sprinting. 100 / 18 is about 5.5 seconds of sprint.")]
        [SerializeField, Min(0f)] private float _sprintCostPerSecond = 18f;
        [SerializeField, Min(0f)] private float _jumpCost = 8f;

        [Header("Recovery")]
        [SerializeField, Min(0f)] private float _recoveryPerSecond = 16f;
        [Tooltip("Seconds after the last use before stamina starts to come back.")]
        [SerializeField, Min(0f)] private float _recoveryDelay = 1f;
        [Tooltip("Recovery is slower while moving: this share of the full rate.")]
        [SerializeField, Range(0f, 1f)] private float _recoveryWhileMovingShare = 0.6f;

        [Header("Exhaustion")]
        [Tooltip("After running dry, sprinting stays blocked until stamina is back to this value.")]
        [SerializeField, Min(0f)] private float _exhaustedUntil = 30f;
        [Tooltip("Extra wait, in seconds, before recovery starts after running dry.")]
        [SerializeField, Min(0f)] private float _exhaustedExtraDelay = 1f;

        public float MaxStamina => _maxStamina;
        public float SprintCostPerSecond => _sprintCostPerSecond;
        public float JumpCost => _jumpCost;
        public float RecoveryPerSecond => _recoveryPerSecond;
        public float RecoveryDelay => _recoveryDelay;
        public float RecoveryWhileMovingShare => _recoveryWhileMovingShare;
        public float ExhaustedUntil => Mathf.Min(_exhaustedUntil, _maxStamina);
        public float ExhaustedExtraDelay => _exhaustedExtraDelay;
    }
}
