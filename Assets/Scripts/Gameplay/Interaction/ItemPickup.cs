using TestGame.Core;
using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>An item lying in the level. E puts it into the player's inventory if there is room.</summary>
    public sealed class ItemPickup : MonoBehaviour, IInteractable, IInteractorPrompt
    {
        private const string FullPrompt = "Inventory is full";

        [SerializeField] private string _itemId;
        [SerializeField] private string _displayName;
        [SerializeField] private InventoryItemKind _kind = InventoryItemKind.Other;
        [Tooltip("How many items this pickup gives.")]
        [SerializeField, Min(1)] private int _count = 1;
        [Tooltip("How many of this item fit in one inventory slot.")]
        [SerializeField, Min(1)] private int _maxStack = 1;

        public string InteractionPrompt { get; private set; }

        public string ItemId => _itemId;

        /// <summary>What the pickup gives, for saving.</summary>
        internal InventorySlot Content => new InventorySlot(_itemId, _displayName, _kind, _count);

        internal int MaxStack => _maxStack;

        private Renderer[] _renderers;
        private MaterialPropertyBlock _highlight;

        private void Awake()
        {
            UpdatePrompt();
            _renderers = GetComponentsInChildren<MeshRenderer>();
            _highlight = new MaterialPropertyBlock();
            _highlight.SetColor("_BaseColor", new Color(1f, 0.9f, 0.36f));
        }

        /// <summary>Makes this the pickup of an item thrown out of the inventory.</summary>
        internal void SetContent(InventorySlot item, int maxStack)
        {
            _itemId = item.ItemId;
            _displayName = item.DisplayName;
            _kind = item.Kind;
            _count = Mathf.Max(1, item.Count);
            _maxStack = Mathf.Max(1, maxStack);
            UpdatePrompt();
        }

        private void UpdatePrompt() => InteractionPrompt = "Press E to pick up " + _displayName;

        internal void SetHighlighted(bool highlighted)
        {
            foreach (Renderer part in _renderers)
            {
                if (part != null) part.SetPropertyBlock(highlighted ? _highlight : null);
            }
        }

        string IInteractorPrompt.GetPromptFor(GameObject interactor) =>
            interactor != null && interactor.TryGetComponent(out Inventory inventory)
            && !inventory.HasRoomFor(_itemId, _maxStack, _count)
                ? FullPrompt
                : InteractionPrompt;

        public bool CanInteract(GameObject interactor) =>
            isActiveAndEnabled && !string.IsNullOrWhiteSpace(_itemId)
            && interactor.TryGetComponent<Inventory>(out _);

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor)) return;

            if (!interactor.GetComponent<Inventory>().TryAdd(_itemId, _displayName, _kind, _maxStack, _count))
                return;

            gameObject.SetActive(false);
            // The level's own pickups stay, turned off: the checkpoint and dropped items need them.
            if (TryGetComponent(out DroppedItem _))
                Destroy(gameObject);
        }
    }
}
