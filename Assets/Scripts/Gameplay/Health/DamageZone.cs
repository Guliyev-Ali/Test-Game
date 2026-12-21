using TestGame.Core;
using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// A trigger volume that hurts whatever <see cref="IDamageable"/> stands in it: fire, broken glass,
    /// a test area. Damage is dealt on entry and then once per interval while inside.
    /// </summary>
    public sealed class DamageZone : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _damage = 10f;
        [Tooltip("Seconds between hits while inside. 0 hurts only on entry.")]
        [SerializeField, Min(0f)] private float _interval = 1f;

        private float _nextHitTime;

        private void OnTriggerEnter(Collider other)
        {
            if (TryHurt(other))
                _nextHitTime = Time.time + _interval;
        }

        private void OnTriggerStay(Collider other)
        {
            if (_interval > 0f && Time.time >= _nextHitTime && TryHurt(other))
                _nextHitTime = Time.time + _interval;
        }

        private bool TryHurt(Collider other)
        {
            var target = other.GetComponentInParent<IDamageable>();
            if (target == null || !target.IsAlive)
                return false;

            target.TakeDamage(new DamageInfo(_damage, gameObject));
            return true;
        }
    }
}
