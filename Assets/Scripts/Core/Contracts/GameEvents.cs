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

        /// <summary>Raised by gameplay when the inventory window opens (true) or closes (false).</summary>
        public static event Action<bool> InventoryOpenChanged;

        /// <summary>Raised by UI when the player asks to close the inventory (optional close button).</summary>
        public static event Action InventoryCloseRequested;

        /// <summary>Raised by UI when a slot is clicked. Payload is a zero-based slot index (0-5).</summary>
        public static event Action<int> InventorySlotUseRequested;

        /// <summary>Raised by UI when the player asks to drop a slot's item. Payload is a zero-based slot index (0-5).</summary>
        public static event Action<int> InventorySlotDropRequested;

        /// <summary>Move a whole stack or exchange two slots (source and destination, zero-based).</summary>
        public static event Action<int, int> InventorySlotMoveRequested;

        /// <summary>Raised by gameplay when aiming starts (true) or stops (false).</summary>
        public static event Action<bool> AimingChanged;

        /// <summary>Raised once when the demo ending starts; the UI shows the final screen.</summary>
        public static event Action DemoEnded;

        public static void RaiseHealthChanged(HealthChangedEvent value) => HealthChanged?.Invoke(value);

        public static void RaiseStaminaChanged(StaminaChangedEvent value) => StaminaChanged?.Invoke(value);

        public static void RaiseAmmoChanged(AmmoChangedEvent value) => AmmoChanged?.Invoke(value);

        public static void RaiseFlashlightBatteryChanged(FlashlightBatteryChangedEvent value) =>
            FlashlightBatteryChanged?.Invoke(value);

        public static void RaiseInventoryChanged(InventoryChangedEvent value) => InventoryChanged?.Invoke(value);

        public static void RaiseInteractionPromptChanged(InteractionPromptChangedEvent value) =>
            InteractionPromptChanged?.Invoke(value);

        public static void RaiseInventoryOpenChanged(bool isOpen) => InventoryOpenChanged?.Invoke(isOpen);

        public static void RaiseInventoryCloseRequested() => InventoryCloseRequested?.Invoke();

        public static void RaiseInventorySlotUseRequested(int slotIndex) =>
            InventorySlotUseRequested?.Invoke(slotIndex);

        public static void RaiseInventorySlotDropRequested(int slotIndex) =>
            InventorySlotDropRequested?.Invoke(slotIndex);

        public static void RaiseInventorySlotMoveRequested(int from, int to) =>
            InventorySlotMoveRequested?.Invoke(from, to);

        public static void RaiseAimingChanged(bool isAiming) => AimingChanged?.Invoke(isAiming);

        public static void RaiseDemoEnded() => DemoEnded?.Invoke();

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
            InventoryOpenChanged = null;
            InventoryCloseRequested = null;
            InventorySlotUseRequested = null;
            InventorySlotDropRequested = null;
            InventorySlotMoveRequested = null;
            AimingChanged = null;
            DemoEnded = null;
        }
    }
}
