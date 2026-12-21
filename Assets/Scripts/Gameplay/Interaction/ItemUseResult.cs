namespace TestGame.Gameplay
{
    /// <summary>What happened when the player used an inventory item.</summary>
    public enum ItemUseResult
    {
        /// <summary>This user does not know the item, or it would do nothing now (for example, full health).</summary>
        NotUsed = 0,

        /// <summary>The item did something and stays, for example a weapon that was drawn.</summary>
        Used = 1,

        /// <summary>The item did something and one of it is gone, for example a bandage.</summary>
        Consumed = 2
    }
}
