namespace TestGame.Gameplay
{
    /// <summary>What an enemy is doing right now.</summary>
    public enum EnemyState
    {
        /// <summary>Walks its patrol route, or stands still without one.</summary>
        Patrol = 0,

        /// <summary>Runs after a target it can see or has just seen.</summary>
        Chase = 1,

        /// <summary>Lost the target and checks the last place it was seen.</summary>
        Search = 2,

        /// <summary>Winding up or finishing a strike.</summary>
        Attack = 3,

        Dead = 4,
    }
}
