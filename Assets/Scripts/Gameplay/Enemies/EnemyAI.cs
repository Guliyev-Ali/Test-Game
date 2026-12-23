using System;
using System.Collections.Generic;
using TestGame.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.AI;

namespace TestGame.Gameplay
{
    /// <summary>
    /// Simple NavMesh enemy: walks a patrol route, notices the target by sight (or when hurt),
    /// chases it, strikes in melee after a short wind-up, searches when it loses the target, and dies
    /// through its <see cref="Health"/>. The level needs a baked NavMesh.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(Health))]
    [NoAutoStaticsCleanup] // Enemies leave the Active list in OnDisable, so it is empty between Play Mode sessions.
    public sealed class EnemyAI : MonoBehaviour
    {
        private const float SightInterval = 0.1f;
        private const float RepathInterval = 0.2f;

        [SerializeField] private EnemyConfig _config;
        [Tooltip("Points walked in order while the enemy has no target. Empty: it stands where it spawned.")]
        [SerializeField] private Transform[] _patrolPoints = Array.Empty<Transform>();
        [Tooltip("Where the enemy looks from. Empty: the root raised by the config's eye height.")]
        [SerializeField] private Transform _eyes;
        [Tooltip("What to hunt. Empty: the object tagged Player.")]
        [SerializeField] private Transform _target;
        [Tooltip("Layers that block the enemy's sight.")]
        [SerializeField] private LayerMask _sightBlockers = Physics.DefaultRaycastLayers;
        [Tooltip("Stand still and sense nothing until Wake is called (or it is hurt). For bosses.")]
        [SerializeField] private bool _startDormant;

        private static readonly List<EnemyAI> ActiveEnemies = new();

        private NavMeshAgent _agent;
        private Health _health;
        private IDamageable _targetHealth;
        private Collider _targetCollider;
        private Vector3 _home;
        private Vector3 _lastKnownPosition;
        private float _lastSeenTime = float.NegativeInfinity;
        private float _stateStartTime;
        private float _arrivedTime = -1f;
        private float _nextSightCheck;
        private float _nextRepath;
        private int _patrolIndex;
        private bool _strikeDone;
        private bool _warnedOffMesh;
        private float _speedMultiplier = 1f;
        private float _attackSpeedMultiplier = 1f;

        /// <summary>Raised when a strike starts winding up.</summary>
        public event Action<EnemyAI> AttackStarted;

        /// <summary>Raised when the strike lands; the bool says whether it hit.</summary>
        public event Action<EnemyAI, bool> AttackLanded;

        /// <summary>Raised once when the enemy dies.</summary>
        public event Action<EnemyAI> Died;

        /// <summary>Enemies that are enabled in the loaded levels.</summary>
        public static IReadOnlyList<EnemyAI> Active => ActiveEnemies;

        /// <summary>True while the enemy is after its target (chasing or striking).</summary>
        public bool IsHunting => !IsDormant && (State == EnemyState.Chase || State == EnemyState.Attack);

        /// <summary>True until <see cref="Wake"/>: the enemy stands still and senses nothing.</summary>
        public bool IsDormant { get; private set; }

        /// <summary>True while something else (a stagger) holds the enemy in place.</summary>
        public bool IsHeld { get; private set; }

        /// <summary>Multiplies the chase speed, for example when a boss gets angry. 1 is normal.</summary>
        public float SpeedMultiplier
        {
            get => _speedMultiplier;
            set
            {
                _speedMultiplier = Mathf.Max(0.1f, value);
                if (State == EnemyState.Chase && OnNavMesh())
                    _agent.speed = _config.ChaseSpeed * _speedMultiplier;
            }
        }

        /// <summary>Makes strikes faster (wind-up and recovery). 1 is normal.</summary>
        public float AttackSpeedMultiplier
        {
            get => _attackSpeedMultiplier;
            set => _attackSpeedMultiplier = Mathf.Max(0.1f, value);
        }

        /// <summary>Seconds from the start of a strike until it lands, with the attack speed applied.</summary>
        public float AttackWindup => _config.AttackWindup / _attackSpeedMultiplier;

        private float AttackRecovery => _config.AttackRecovery / _attackSpeedMultiplier;

        public EnemyState State { get; private set; }
        public bool CanSeeTarget { get; private set; }
        public EnemyConfig Config => _config;
        public Transform Target => _target;

        private Vector3 EyePosition =>
            _eyes != null ? _eyes.position : transform.position + Vector3.up * _config.EyeHeight;

        private bool TargetAlive => _target != null && (_targetHealth == null || _targetHealth.IsAlive);

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _health = GetComponent<Health>();
            _agent.angularSpeed = _config.TurnSpeed;
            _agent.acceleration = _config.Acceleration;
            _home = transform.position;
            IsDormant = IsDormant || _startDormant; // An encounter may have put it to sleep already.
        }

        private void OnEnable()
        {
            _health.Damaged += OnDamaged;
            _health.Died += OnDied;
            ActiveEnemies.Add(this);
        }

        private void OnDisable()
        {
            _health.Damaged -= OnDamaged;
            _health.Died -= OnDied;
            ActiveEnemies.Remove(this);
        }

        private void Start()
        {
            // The agent is off in the prefab: while a level loads it would be created before the level's NavMesh.
            _agent.enabled = true;

            if (_target == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null)
                    _target = player.transform;
            }

            if (_target != null)
            {
                _targetHealth = _target.GetComponentInParent<IDamageable>();
                _targetCollider = _target.GetComponent<Collider>();
            }

            EnterState(EnemyState.Patrol);
        }

        private void Update()
        {
            if (State == EnemyState.Dead || !OnNavMesh())
                return;

            if (IsDormant || IsHeld)
            {
                _agent.isStopped = true;
                if (IsHeld && _target != null)
                    FaceTowards(_target.position);
                return;
            }

            if (Time.time >= _nextSightCheck)
            {
                _nextSightCheck = Time.time + SightInterval;
                CanSeeTarget = TargetAlive && LookForTarget();
                if (CanSeeTarget)
                {
                    _lastKnownPosition = _target.position;
                    _lastSeenTime = Time.time;
                }
            }

            switch (State)
            {
                case EnemyState.Patrol: UpdatePatrol(); break;
                case EnemyState.Chase: UpdateChase(); break;
                case EnemyState.Search: UpdateSearch(); break;
                case EnemyState.Attack: UpdateAttack(); break;
            }
        }

        /// <summary>Puts the enemy to sleep until <see cref="Wake"/>.</summary>
        public void SetDormant()
        {
            if (State != EnemyState.Dead)
                IsDormant = true;
        }

        /// <summary>Wakes a dormant enemy and sends it straight after its target.</summary>
        public void Wake()
        {
            if (!IsDormant || State == EnemyState.Dead)
                return;

            IsDormant = false;
            if (_target != null)
            {
                _lastKnownPosition = _target.position;
                _lastSeenTime = Time.time;
            }

            EnterState(EnemyState.Chase);
        }

        /// <summary>
        /// Holds the enemy in place (it keeps facing its target) or lets it go again. Releasing goes back to the chase.
        /// </summary>
        public void SetHeld(bool held)
        {
            if (IsHeld == held || State == EnemyState.Dead)
                return;

            IsHeld = held;
            if (!held)
                EnterState(TargetAlive ? EnemyState.Chase : EnemyState.Patrol);
        }

        private void UpdatePatrol()
        {
            if (CanSeeTarget)
            {
                EnterState(EnemyState.Chase);
                return;
            }

            if (!Arrived())
                return;

            if (_patrolPoints.Length == 0)
                return;

            if (_arrivedTime < 0f)
                _arrivedTime = Time.time;
            else if (Time.time >= _arrivedTime + _config.PatrolWait)
            {
                _patrolIndex = (_patrolIndex + 1) % _patrolPoints.Length;
                GoToPatrolPoint();
            }
        }

        private void UpdateChase()
        {
            if (!TargetAlive)
            {
                EnterState(EnemyState.Patrol);
                return;
            }

            if (!CanSeeTarget && Time.time > _lastSeenTime + _config.LoseTargetAfter)
            {
                EnterState(EnemyState.Search);
                return;
            }

            if (CanSeeTarget && FlatDistance(_target.position) <= _config.AttackRange)
            {
                EnterState(EnemyState.Attack);
                return;
            }

            if (Time.time >= _nextRepath)
            {
                _nextRepath = Time.time + RepathInterval;
                _agent.SetDestination(_lastKnownPosition);
            }
        }

        private void UpdateSearch()
        {
            if (CanSeeTarget)
            {
                EnterState(EnemyState.Chase);
                return;
            }

            if (!Arrived())
                return;

            if (_arrivedTime < 0f)
                _arrivedTime = Time.time;
            else if (Time.time >= _arrivedTime + _config.SearchWait)
                EnterState(EnemyState.Patrol);
        }

        private void UpdateAttack()
        {
            float elapsed = Time.time - _stateStartTime;
            if (_target != null)
                FaceTowards(_target.position);

            if (!_strikeDone && elapsed >= AttackWindup)
            {
                _strikeDone = true;
                bool hit = TargetAlive && InStrikeZone();
                if (hit)
                    _targetHealth?.TakeDamage(new DamageInfo(_config.AttackDamage, gameObject));

                AttackLanded?.Invoke(this, hit);
            }

            if (elapsed >= AttackWindup + AttackRecovery)
                EnterState(TargetAlive ? EnemyState.Chase : EnemyState.Patrol);
        }

        private void EnterState(EnemyState state)
        {
            State = state;
            _stateStartTime = Time.time;
            _arrivedTime = -1f;
            _nextRepath = 0f;
            if (!OnNavMesh())
                return;

            switch (state)
            {
                case EnemyState.Patrol:
                    _agent.isStopped = false;
                    _agent.speed = _config.PatrolSpeed;
                    _agent.stoppingDistance = 0.1f;
                    if (_patrolPoints.Length > 0)
                        GoToPatrolPoint();
                    else
                        _agent.SetDestination(_home);
                    break;

                case EnemyState.Chase:
                    _agent.isStopped = false;
                    _agent.speed = _config.ChaseSpeed * _speedMultiplier;
                    _agent.stoppingDistance = _config.AttackRange * 0.8f;
                    break;

                case EnemyState.Search:
                    _agent.isStopped = false;
                    _agent.speed = _config.PatrolSpeed;
                    _agent.stoppingDistance = 0.5f;
                    _agent.SetDestination(_lastKnownPosition);
                    break;

                case EnemyState.Attack:
                    _strikeDone = false;
                    _agent.isStopped = true;
                    _agent.velocity = Vector3.zero;
                    AttackStarted?.Invoke(this);
                    break;
            }
        }

        private void GoToPatrolPoint()
        {
            _arrivedTime = -1f;
            Transform point = _patrolPoints[_patrolIndex];
            _agent.SetDestination(point != null ? point.position : _home);
        }

        private bool LookForTarget()
        {
            Vector3 eye = EyePosition;
            Vector3 aim = _targetCollider != null
                ? _targetCollider.bounds.center + Vector3.up * (_targetCollider.bounds.extents.y * 0.5f)
                : _target.position + Vector3.up;
            Vector3 toTarget = aim - eye;
            float distance = toTarget.magnitude;
            if (distance > _config.SightRange)
                return false;

            // While hunting, the enemy keeps track all around; on patrol it only sees ahead.
            bool hunting = State == EnemyState.Chase || State == EnemyState.Attack;
            if (!hunting && distance > _config.CloseSenseRange)
            {
                Vector3 flat = Vector3.ProjectOnPlane(toTarget, Vector3.up);
                if (Vector3.Angle(transform.forward, flat) > _config.SightAngle * 0.5f)
                    return false;
            }

            if (Physics.Linecast(eye, aim, out RaycastHit hit, _sightBlockers, QueryTriggerInteraction.Ignore))
                return hit.transform == _target || hit.transform.IsChildOf(_target);

            return true;
        }

        private bool InStrikeZone()
        {
            Vector3 toTarget = _target.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.magnitude > _config.AttackRange + _config.AttackReach)
                return false;

            return Vector3.Angle(transform.forward, toTarget) <= _config.AttackAngle * 0.5f;
        }

        private void OnDamaged(DamageInfo damage)
        {
            if (State == EnemyState.Dead || !_health.IsAlive)
                return;

            if (IsDormant)
            {
                Wake();
                return;
            }

            // Being hurt gives the attacker away, even from behind or in the dark.
            Vector3 from = damage.Source != null ? damage.Source.transform.position : transform.position;
            if (_target != null && (damage.Source == null || damage.Source.transform.IsChildOf(_target)))
                from = _target.position;

            _lastKnownPosition = from;
            _lastSeenTime = Time.time;
            if (State != EnemyState.Attack && State != EnemyState.Chase)
                EnterState(EnemyState.Chase);
        }

        private void OnDied(Health _)
        {
            State = EnemyState.Dead;
            CanSeeTarget = false;
            if (OnNavMesh())
            {
                _agent.isStopped = true;
                _agent.ResetPath();
            }

            _agent.enabled = false;
            foreach (Collider body in GetComponentsInChildren<Collider>())
                body.enabled = false;

            Died?.Invoke(this);
        }

        private bool Arrived() =>
            !_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + 0.05f;

        private bool OnNavMesh()
        {
            if (_agent.enabled && _agent.isOnNavMesh)
                return true;

            if (!_warnedOffMesh && State != EnemyState.Dead)
            {
                _warnedOffMesh = true;
                Debug.LogWarning($"{name}: not on a NavMesh. Bake one for this level.", this);
            }

            return false;
        }

        private void FaceTowards(Vector3 point)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
                return;

            Quaternion goal = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, goal, _config.TurnSpeed * Time.deltaTime);
        }

        private float FlatDistance(Vector3 point)
        {
            Vector3 delta = point - transform.position;
            delta.y = 0f;
            return delta.magnitude;
        }

        private void OnDrawGizmosSelected()
        {
            if (_config == null)
                return;

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, _config.SightRange);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, _config.AttackRange);
        }
    }
}
