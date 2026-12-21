using System;
using System.Collections.Generic;
using TestGame.Core;
using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// The player's inventory: six slots. Items of the same id stack up to their limit; a full inventory refuses
    /// new items. Number keys 1-6 select a slot and use what is in it through the <see cref="IInventoryItemUser"/>
    /// components on the same object (medicine heals, a battery goes into the flashlight, a weapon is drawn).
    /// Keys and ammo are used by doors and guns directly. Reports to the UI through
    /// <see cref="GameEvents.InventoryChanged"/>.
    /// </summary>
    public sealed class Inventory : MonoBehaviour
    {
        public const int SlotCount = InventoryChangedEvent.SlotCount;

        [Serializable]
        private sealed class StartItem
        {
            public string Id = string.Empty;
            public string DisplayName = string.Empty;
            public InventoryItemKind Kind = InventoryItemKind.Other;
            [Min(1)] public int Count = 1;
            [Min(1)] public int MaxStack = 1;
        }

        private sealed class Slot
        {
            public string Id;
            public string DisplayName;
            public InventoryItemKind Kind;
            public int Count;
            public int MaxStack;

            public bool IsEmpty => string.IsNullOrEmpty(Id) || Count <= 0;
        }

        [SerializeField] private PlayerInputReader _input;
        [Tooltip("Items the player starts with, for example the pistol.")]
        [SerializeField] private StartItem[] _startItems = Array.Empty<StartItem>();

        // Ready before any Awake: other components on the player may ask for counts in their OnEnable.
        private readonly Slot[] _slots = CreateSlots();
        private readonly List<IInventoryItemUser> _users = new();
        private int _selected = -1;

        /// <summary>Raised with the item id after an item was added or removed.</summary>
        public event Action<string> Changed;

        /// <summary>Raised when the selected slot changes.</summary>
        public event Action<Inventory> SelectionChanged;

        public int SelectedIndex => _selected;

        private static Slot[] CreateSlots()
        {
            var slots = new Slot[SlotCount];
            for (int i = 0; i < SlotCount; i++)
                slots[i] = new Slot();

            return slots;
        }

        private void Awake()
        {
            GetComponents(_users);
            foreach (StartItem item in _startItems)
            {
                if (item != null && !string.IsNullOrWhiteSpace(item.Id))
                    TryAdd(item.Id, item.DisplayName, item.Kind, item.MaxStack, item.Count);
            }
        }

        // Start, not Awake: UI listeners subscribe in their OnEnable.
        private void Start() => Report();

        private void Update()
        {
            if (_input == null)
                return;

            int pressed = _input.SlotKeyPressed;
            if (pressed >= 0)
            {
                Select(pressed);
                UseSlot(pressed);
            }
            else if (_input.WasNextSlotPressed)
                Select(NextFilled(+1));
            else if (_input.WasPreviousSlotPressed)
                Select(NextFilled(-1));
        }

        public int CountOf(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
                return 0;

            int count = 0;
            foreach (Slot slot in _slots)
            {
                if (slot.Id == itemId)
                    count += slot.Count;
            }

            return count;
        }

        /// <summary>True when <paramref name="count"/> more of the item would fit.</summary>
        public bool HasRoomFor(string itemId, int maxStack, int count = 1) => Room(itemId, maxStack) >= count;

        /// <summary>
        /// Adds items, filling stacks of the same id first and then empty slots. Adds nothing and returns false
        /// when not all of them fit.
        /// </summary>
        public bool TryAdd(string itemId, string displayName, InventoryItemKind kind, int maxStack, int count = 1)
        {
            if (string.IsNullOrWhiteSpace(itemId) || count <= 0)
                return false;

            maxStack = Mathf.Max(1, maxStack);
            if (Room(itemId, maxStack) < count)
                return false;

            int left = count;
            foreach (Slot slot in _slots)
            {
                if (left == 0)
                    break;
                if (slot.IsEmpty || slot.Id != itemId)
                    continue;

                int put = Mathf.Min(left, slot.MaxStack - slot.Count);
                slot.Count += put;
                left -= put;
            }

            foreach (Slot slot in _slots)
            {
                if (left == 0)
                    break;
                if (!slot.IsEmpty)
                    continue;

                int put = Mathf.Min(left, maxStack);
                Fill(slot, itemId, displayName, kind, put, maxStack);
                left -= put;
            }

            Changed?.Invoke(itemId);
            Report();
            return true;
        }

        /// <summary>Takes one item away, from the last stack that holds it. Returns false when there is none.</summary>
        public bool TryRemove(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
                return false;

            for (int i = SlotCount - 1; i >= 0; i--)
            {
                Slot slot = _slots[i];
                if (slot.IsEmpty || slot.Id != itemId)
                    continue;

                slot.Count--;
                if (slot.Count <= 0)
                    Clear(slot);

                Changed?.Invoke(itemId);
                Report();
                return true;
            }

            return false;
        }

        public InventorySlot GetSlot(int index)
        {
            if (index < 0 || index >= SlotCount || _slots[index].IsEmpty)
                return InventorySlot.Empty;

            Slot slot = _slots[index];
            return new InventorySlot(slot.Id, slot.DisplayName, slot.Kind, slot.Count);
        }

        /// <summary>Selects a slot, or nothing with -1.</summary>
        public void Select(int index)
        {
            if (index < -1 || index >= SlotCount || index == _selected)
                return;

            _selected = index;
            SelectionChanged?.Invoke(this);
            Report();
        }

        /// <summary>
        /// Uses the item in a slot. The first item user that knows the item decides what happens.
        /// Returns false when nothing could use it (an unknown item, full health, and so on).
        /// </summary>
        public bool UseSlot(int index)
        {
            if (index < 0 || index >= SlotCount || _slots[index].IsEmpty)
                return false;

            Slot slot = _slots[index];
            InventorySlot item = GetSlot(index);
            foreach (IInventoryItemUser user in _users)
            {
                ItemUseResult result = user.TryUse(item);
                if (result == ItemUseResult.NotUsed)
                    continue;

                if (result == ItemUseResult.Consumed && slot.Id == item.ItemId)
                {
                    slot.Count--;
                    if (slot.Count <= 0)
                        Clear(slot);

                    Changed?.Invoke(item.ItemId);
                    Report();
                }

                return true;
            }

            return false;
        }

        /// <summary>Stack limit of the slot, for saving.</summary>
        internal int MaxStackAt(int index) => index >= 0 && index < SlotCount ? _slots[index].MaxStack : 1;

        /// <summary>Replaces the whole content, for loading a save.</summary>
        internal void Restore(IReadOnlyList<InventorySlot> slots, IReadOnlyList<int> maxStacks, int selected)
        {
            for (int i = 0; i < SlotCount; i++)
            {
                InventorySlot item = slots != null && i < slots.Count ? slots[i] : InventorySlot.Empty;
                if (item.IsEmpty)
                    Clear(_slots[i]);
                else
                    Fill(_slots[i], item.ItemId, item.DisplayName, item.Kind, item.Count,
                        maxStacks != null && i < maxStacks.Count ? maxStacks[i] : item.Count);
            }

            _selected = selected >= -1 && selected < SlotCount ? selected : -1;
            Changed?.Invoke(string.Empty);
            SelectionChanged?.Invoke(this);
            Report();
        }

        private int Room(string itemId, int maxStack)
        {
            int room = 0;
            foreach (Slot slot in _slots)
            {
                if (slot.IsEmpty)
                    room += Mathf.Max(1, maxStack);
                else if (slot.Id == itemId)
                    room += Mathf.Max(0, slot.MaxStack - slot.Count);
            }

            return room;
        }

        private int NextFilled(int step)
        {
            for (int i = 1; i <= SlotCount; i++)
            {
                int start = _selected >= 0 ? _selected : step > 0 ? -1 : 0;
                int index = ((start + step * i) % SlotCount + SlotCount) % SlotCount;
                if (!_slots[index].IsEmpty)
                    return index;
            }

            return _selected;
        }

        private static void Fill(Slot slot, string id, string displayName, InventoryItemKind kind, int count, int maxStack)
        {
            slot.Id = id;
            slot.DisplayName = string.IsNullOrWhiteSpace(displayName) ? id : displayName;
            slot.Kind = kind;
            slot.Count = count;
            slot.MaxStack = Mathf.Max(1, maxStack);
        }

        private static void Clear(Slot slot)
        {
            slot.Id = null;
            slot.DisplayName = null;
            slot.Kind = InventoryItemKind.Other;
            slot.Count = 0;
            slot.MaxStack = 1;
        }

        private void Report()
        {
            var slots = new InventorySlot[SlotCount];
            for (int i = 0; i < SlotCount; i++)
                slots[i] = GetSlot(i);

            GameEvents.RaiseInventoryChanged(new InventoryChangedEvent(slots, _selected));
        }
    }
}
