using UnityEngine;

namespace TestGame.Core
{
    /// <summary>Current stamina after a change. Raised through <see cref="GameEvents.RaiseStaminaChanged"/>.</summary>
    public readonly struct StaminaChangedEvent
    {
        public float Current { get; }
        public float Max { get; }

        public float Normalized => Max > 0f ? Mathf.Clamp01(Current / Max) : 0f;

        public StaminaChangedEvent(float current, float max)
        {
            Current = current;
            Max = max;
        }
    }
}
