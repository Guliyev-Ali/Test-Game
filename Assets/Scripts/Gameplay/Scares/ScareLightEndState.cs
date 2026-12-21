namespace TestGame.Gameplay
{
    /// <summary>What the scare's lights do after the flicker ends.</summary>
    public enum ScareLightEndState
    {
        /// <summary>Lights return to the on/off state they had before the scare.</summary>
        Restore,

        /// <summary>Lights stay off (the room goes dark).</summary>
        Off,

        /// <summary>Lights stay on.</summary>
        On
    }
}
