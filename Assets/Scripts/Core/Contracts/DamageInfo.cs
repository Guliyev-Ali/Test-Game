using UnityEngine;

namespace TestGame.Core
{
    /// <summary>Damage payload passed to <see cref="IDamageable.TakeDamage"/>.</summary>
    public readonly struct DamageInfo
    {
        public float Amount { get; }

        /// <summary>The object that dealt the damage, or null for environmental damage.</summary>
        public GameObject Source { get; }

        public DamageInfo(float amount, GameObject source = null)
        {
            Amount = amount;
            Source = source;
        }
    }
}
