using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace TestGame.Core
{
    /// <summary>
    /// UI-facing event hub. Gameplay raises events; UI subscribes in OnEnable and unsubscribes in OnDisable.
    /// </summary>
    [NoAutoStaticsCleanup] // Reset() clears subscribers manually when domain reload is disabled.
    public static class GameEvents
    {
        public static event Action<HealthChangedEvent> HealthChanged;
        public static event Action<StaminaChangedEvent> StaminaChanged;
        public static event Action<AmmoChangedEvent> AmmoChanged;
        public static event Action<FlashlightBatteryChangedEvent> FlashlightBatteryChanged;
        public static event Action<InventoryChangedEvent> InventoryChanged;
        public static event Action<InteractionPromptChangedEvent> InteractionPromptChanged;

        public static void RaiseHealthChanged(HealthChangedEvent value) => HealthChanged?.Invoke(value);

        public static void RaiseStaminaChanged(StaminaChangedEvent value) => StaminaChanged?.Invoke(value);

        public static void RaiseAmmoChanged(AmmoChangedEvent value) => AmmoChanged?.Invoke(value);

        public static void RaiseFlashlightBatteryChanged(FlashlightBatteryChangedEvent value) =>
            FlashlightBatteryChanged?.Invoke(value);

        public static void RaiseInventoryChanged(InventoryChangedEvent value) => InventoryChanged?.Invoke(value);

        public static void RaiseInteractionPromptChanged(InteractionPromptChangedEvent value) =>
            InteractionPromptChanged?.Invoke(value);

        // Clears stale subscribers when the editor skips domain reload between Play Mode sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            HealthChanged = null;
            StaminaChanged = null;
            AmmoChanged = null;
            FlashlightBatteryChanged = null;
            InventoryChanged = null;
            InteractionPromptChanged = null;
        }
    }
}
