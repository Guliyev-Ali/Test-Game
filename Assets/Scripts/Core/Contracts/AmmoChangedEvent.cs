namespace TestGame.Core
{
    /// <summary>Ammo counts after a shot or reload. Raised through <see cref="GameEvents.RaiseAmmoChanged"/>.</summary>
    public readonly struct AmmoChangedEvent
    {
        /// <summary>Rounds currently loaded in the weapon.</summary>
        public int InMagazine { get; }

        /// <summary>Spare rounds outside the weapon.</summary>
        public int Reserve { get; }

        public AmmoChangedEvent(int inMagazine, int reserve)
        {
            InMagazine = inMagazine;
            Reserve = reserve;
        }
    }
}
