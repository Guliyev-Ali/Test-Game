using UnityEngine;

namespace TestGame.Core
{
    /// <summary>Current health after a change. Raised through <see cref="GameEvents.RaiseHealthChanged"/>.</summary>
    public readonly struct HealthChangedEvent
    {
        public float Current { get; }
        public float Max { get; }

        public float Normalized => Max > 0f ? Mathf.Clamp01(Current / Max) : 0f;
        public bool IsDead => Current <= 0f;

        public HealthChangedEvent(float current, float max)
        {
            Current = current;
            Max = max;
        }
    }
}
