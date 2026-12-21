using UnityEngine;

namespace TestGame.Core
{
    /// <summary>
    /// Flashlight charge and power state after a change.
    /// Raised through <see cref="GameEvents.RaiseFlashlightBatteryChanged"/>.
    /// </summary>
    public readonly struct FlashlightBatteryChangedEvent
    {
        public float Current { get; }
        public float Max { get; }
        public bool IsOn { get; }

        public float Normalized => Max > 0f ? Mathf.Clamp01(Current / Max) : 0f;

        public FlashlightBatteryChangedEvent(float current, float max, bool isOn)
        {
            Current = current;
            Max = max;
            IsOn = isOn;
        }
    }
}
