using System;
using System.Collections.Generic;

namespace TestGame.Core
{
    /// <summary>
    /// Snapshot of the inventory after any change.
    /// Raised through <see cref="GameEvents.RaiseInventoryChanged"/>.
    /// </summary>
    public readonly struct InventoryChangedEvent
    {
        public const int SlotCount = 6;

        /// <summary>
        /// Slots in fixed display order, always exactly <see cref="SlotCount"/> entries.
        /// Missing entries are padded with <see cref="InventorySlot.Empty"/>. The list is a copy and can be read freely by UI.
        /// </summary>
        public IReadOnlyList<InventorySlot> Slots { get; }

        /// <summary>Selected slot index in [0, SlotCount), or -1 when nothing is selected.</summary>
        public int SelectedIndex { get; }

        public bool HasSelection => SelectedIndex >= 0 && SelectedIndex < Slots.Count;

        public InventoryChangedEvent(IReadOnlyList<InventorySlot> slots, int selectedIndex)
        {
            var copy = new InventorySlot[SlotCount];
            if (slots != null)
            {
                int count = Math.Min(slots.Count, SlotCount);
                for (int i = 0; i < count; i++)
                {
                    copy[i] = slots[i];
                }
            }

            Slots = copy;
            SelectedIndex = selectedIndex;
        }
    }
}
