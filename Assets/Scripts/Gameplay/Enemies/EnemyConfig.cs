using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>Tunable numbers for one kind of enemy: movement, senses and attack. Health lives in a HealthConfig.</summary>
    [CreateAssetMenu(fileName = "EnemyConfig", menuName = "Test Game/Gameplay/Enemy Config")]
    public sealed class EnemyConfig : ScriptableObject
    {
        [Header("Movement")]
        [SerializeField, Min(0f)] private float _patrolSpeed = 1.4f;
        [Tooltip("Keep below the player's sprint speed so running away is possible.")]
        [SerializeField, Min(0f)] private float _chaseSpeed = 3.6f;
        [Tooltip("Degrees per second.")]
        [SerializeField, Min(1f)] private float _turnSpeed = 360f;
        [SerializeField, Min(0.1f)] private float _acceleration = 12f;
        [Tooltip("Seconds to stand at each patrol point.")]
        [SerializeField, Min(0f)] private float _patrolWait = 1.5f;

        [Header("Senses")]
        [SerializeField, Min(0f)] private float _sightRange = 15f;
        [Tooltip("Full width of the view cone in degrees. While chasing, the enemy tracks the target all around.")]
        [SerializeField, Range(1f, 360f)] private float _sightAngle = 110f;
        [Tooltip("Inside this distance the enemy notices the target from any direction.")]
        [SerializeField, Min(0f)] private float _closeSenseRange = 2.5f;
        [Tooltip("Eye height above the feet, used when no Eyes transform is set.")]
        [SerializeField, Min(0f)] private float _eyeHeight = 2f;
        [Tooltip("Seconds without seeing the target before the enemy gives up the chase and searches.")]
        [SerializeField, Min(0f)] private float _loseTargetAfter = 4f;
        [Tooltip("Seconds to look around the last known position before going back to the patrol.")]
        [SerializeField, Min(0f)] private float _searchWait = 3f;

        [Header("Attack")]
        [Tooltip("Distance at which the enemy stops and starts a strike.")]
        [SerializeField, Min(0.1f)] private float _attackRange = 1.9f;
        [Tooltip("Extra distance the strike still reaches, so stepping back at the last moment is possible but tight.")]
        [SerializeField, Min(0f)] private float _attackReach = 0.4f;
        [Tooltip("The target must be inside this angle in front of the enemy when the strike lands.")]
        [SerializeField, Range(1f, 360f)] private float _attackAngle = 90f;
        [SerializeField, Min(0f)] private float _attackDamage = 25f;
        [Tooltip("Seconds from starting the strike to the hit. The warning the player gets.")]
        [SerializeField, Min(0f)] private float _attackWindup = 0.7f;
        [Tooltip("Seconds after the hit before the enemy moves again.")]
        [SerializeField, Min(0f)] private float _attackRecovery = 0.8f;

        public float PatrolSpeed => _patrolSpeed;
        public float ChaseSpeed => _chaseSpeed;
        public float TurnSpeed => _turnSpeed;
        public float Acceleration => _acceleration;
        public float PatrolWait => _patrolWait;
        public float SightRange => _sightRange;
        public float SightAngle => _sightAngle;
        public float CloseSenseRange => _closeSenseRange;
        public float EyeHeight => _eyeHeight;
        public float LoseTargetAfter => _loseTargetAfter;
        public float SearchWait => _searchWait;
        public float AttackRange => _attackRange;
        public float AttackReach => _attackReach;
        public float AttackAngle => _attackAngle;
        public float AttackDamage => _attackDamage;
        public float AttackWindup => _attackWindup;
        public float AttackRecovery => _attackRecovery;
    }
}
