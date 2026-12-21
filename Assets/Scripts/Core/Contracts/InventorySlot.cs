namespace TestGame.Core
{
    /// <summary>Read-only snapshot of one inventory slot for UI.</summary>
    public readonly struct InventorySlot
    {
        public string ItemId { get; }
        public string DisplayName { get; }
        public InventoryItemKind Kind { get; }
        public int Count { get; }

        public bool IsEmpty => string.IsNullOrEmpty(ItemId) || Count <= 0;

        public InventorySlot(string itemId, string displayName, InventoryItemKind kind, int count)
        {
            ItemId = itemId;
            DisplayName = displayName;
            Kind = kind;
            Count = count;
        }

        public static InventorySlot Empty => default;
    }
}
