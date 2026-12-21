namespace TestGame.Gameplay
{
    /// <summary>How a medicine heals. Values come from <see cref="HealthConfig"/>.</summary>
    public enum MedicineType
    {
        /// <summary>Heals a little at once.</summary>
        Painkillers = 0,

        /// <summary>Heals more, slowly over a few seconds.</summary>
        Bandage = 1
    }
}
