using System;
using System.Collections.Generic;
using TestGame.Core;
using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// The player's inventory: six slots. Items of the same id stack up to their limit; a full inventory refuses
    /// new items. I or Tab opens and closes it: while it is open the player stands still, cannot shoot and gets the
    /// mouse cursor to click slots (the window itself is UI, zone B). Number keys 1-6 select a slot and use what is in it through the <see cref="IInventoryItemUser"/>
    /// components on the same object (medicine heals, a battery goes into the flashlight, a weapon is drawn).
    /// Keys and ammo are used by doors and guns directly. The open window can also throw a slot out onto the floor
    /// (see <see cref="DropSlot"/>). Reports to the UI through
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
        [Tooltip("Turned off while the inventory is open: look, movement, interaction, weapons.")]
        [SerializeField] private Behaviour[] _disableWhileOpen = Array.Empty<Behaviour>();
        [Tooltip("Stop the game while the inventory is open. Off: the world keeps moving, which is scarier.")]
        [SerializeField] private bool _pauseWhileOpen;
        [Tooltip("Items the player starts with, for example the pistol.")]
        [SerializeField] private StartItem[] _startItems = Array.Empty<StartItem>();
        [Tooltip("How dropped items look when the level has no pickup of the same item, for example the pistol.")]
        [SerializeField] private ItemPickup[] _dropLooks = Array.Empty<ItemPickup>();

        // Ready before any Awake: other components on the player may ask for counts in their OnEnable.
        private readonly Slot[] _slots = CreateSlots();
        private readonly List<IInventoryItemUser> _users = new();
        private int _selected = -1;
        private bool[] _wasEnabled = Array.Empty<bool>();
        private float _timeScaleBefore = 1f;
        private Health _health;

        /// <summary>Raised with the item id after an item was added or removed.</summary>
        public event Action<string> Changed;

        /// <summary>Raised when the selected slot changes.</summary>
        public event Action<Inventory> SelectionChanged;

        /// <summary>Raised when the inventory opens or closes.</summary>
        public event Action<Inventory> OpenChanged;

        public int SelectedIndex => _selected;

        /// <summary>True while the inventory window is open.</summary>
        public bool IsOpen { get; private set; }

        private static Slot[] CreateSlots()
        {
            var slots = new Slot[SlotCount];
            for (int i = 0; i < SlotCount; i++)
                slots[i] = new Slot();

            return slots;
        }

        private bool CanOpen => (_health == null || _health.IsAlive) &&
                                (_input == null || _input.isActiveAndEnabled);

        private void OnEnable()
        {
            if (_health != null)
                _health.Died += OnDied;
            GameEvents.InventorySlotUseRequested += OnSlotUseRequested;
            GameEvents.InventorySlotDropRequested += OnSlotDropRequested;
            GameEvents.InventorySlotMoveRequested += OnSlotMoveRequested;
            GameEvents.InventoryCloseRequested += OnCloseRequested;
        }

        private void OnDisable()
        {
            if (_health != null)
                _health.Died -= OnDied;
            GameEvents.InventorySlotUseRequested -= OnSlotUseRequested;
            GameEvents.InventorySlotDropRequested -= OnSlotDropRequested;
            GameEvents.InventorySlotMoveRequested -= OnSlotMoveRequested;
            GameEvents.InventoryCloseRequested -= OnCloseRequested;
            SetOpen(false);
        }

        private void OnDied(Health health) => SetOpen(false);

        // The UI window asks; items are only used from the open window of a living player.
        private void OnSlotUseRequested(int index)
        {
            if (!IsOpen || index < 0 || index >= SlotCount)
                return;

            Select(index);
            UseSlot(index);
        }

        private void OnSlotDropRequested(int index) => DropSlot(index);

        private void OnSlotMoveRequested(int from, int to)
        {
            if (!IsOpen || from == to || from < 0 || from >= SlotCount || to < 0 || to >= SlotCount ||
                _slots[from].IsEmpty)
                return;

            // Keep stack limits and selection with their items. No items were added or consumed.
            (_slots[from], _slots[to]) = (_slots[to], _slots[from]);
            if (_selected == from)
                Select(to);
            else if (_selected == to)
                Select(from);
            else
                Report();
        }

        private void OnCloseRequested() => SetOpen(false);

        private void Awake()
        {
            _health = GetComponent<Health>();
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
            if (_input == null || !CanOpen)
                return;

            if (_input.WasInventoryPressed)
                SetOpen(!IsOpen);
            else if (IsOpen && _input.WasClosePressed)
            {
                SetOpen(false);
                _input.IgnoreCrouchUntilReleased();
            }

            // Pause menu: no healing or weapon changes. An inventory that itself stops the time still works.
            if (Time.timeScale == 0f && !IsOpen)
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

        /// <summary>Opens or closes the inventory window.</summary>
        public void SetOpen(bool open)
        {
            if (IsOpen == open || (open && !CanOpen))
                return;

            IsOpen = open;
            if (open)
            {
                _wasEnabled = new bool[_disableWhileOpen.Length];
                for (int i = 0; i < _disableWhileOpen.Length; i++)
                {
                    Behaviour part = _disableWhileOpen[i];
                    _wasEnabled[i] = part != null && part.enabled;
                    if (part != null)
                        part.enabled = false;
                }

                // PlayerLook frees the cursor when it turns off; make sure of it anyway.
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                if (_pauseWhileOpen)
                {
                    _timeScaleBefore = Time.timeScale;
                    Time.timeScale = 0f;
                }

                if (_selected < 0)
                    Select(NextFilled(+1));
            }
            else
            {
                // A dead player's controls stay off. Otherwise only what the inventory turned off comes back.
                bool alive = _health == null || _health.IsAlive;
                for (int i = 0; alive && i < _disableWhileOpen.Length && i < _wasEnabled.Length; i++)
                {
                    if (_disableWhileOpen[i] != null && _wasEnabled[i])
                        _disableWhileOpen[i].enabled = true;
                }

                if (_pauseWhileOpen)
                    Time.timeScale = _timeScaleBefore;
            }

            OpenChanged?.Invoke(this);
            GameEvents.RaiseInventoryOpenChanged(open);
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

        /// <summary>
        /// Throws the whole stack out: it lies on the floor in front of the player as one pickup. Only while the
        /// inventory is open. Returns false for an empty slot or a wrong index; then nothing changes.
        /// </summary>
        public bool DropSlot(int index)
        {
            if (!IsOpen || index < 0 || index >= SlotCount || _slots[index].IsEmpty)
                return false;

            Slot slot = _slots[index];
            InventorySlot item = GetSlot(index);
            if (!DroppedItem.TryDrop(transform, item, slot.MaxStack, _dropLooks))
                return false;

            Clear(slot);
            Changed?.Invoke(item.ItemId);
            Report();
            return true;
        }

        /// <summary>How items without a pickup in the level look on the floor, for loading a save.</summary>
        internal IReadOnlyList<ItemPickup> DropLooks => _dropLooks;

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
