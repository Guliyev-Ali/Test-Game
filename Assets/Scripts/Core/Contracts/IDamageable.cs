namespace TestGame.Core
{
    /// <summary>Anything that can receive damage: the player, enemies and breakable objects.</summary>
    public interface IDamageable
    {
        bool IsAlive { get; }

        void TakeDamage(DamageInfo damage);
    }
}
