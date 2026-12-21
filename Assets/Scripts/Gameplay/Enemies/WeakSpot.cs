using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// Put on a collider that takes extra damage from guns, such as an enemy's head. The collider must be a child
    /// of the object with the enemy's <see cref="Health"/>.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class WeakSpot : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float _damageMultiplier = 2f;

        public float DamageMultiplier => _damageMultiplier;
    }
}
