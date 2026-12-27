using TestGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TestGame.UI
{
    /// <summary>
    /// Clicking a slot only previews it. Use and Drop send separate requests to gameplay.
    /// </summary>
    public sealed class InventoryWindowView : MonoBehaviour
    {
        [SerializeField] private GameObject _window;
        [SerializeField] private Button[] _slotButtons = new Button[InventoryChangedEvent.SlotCount];
        [SerializeField] private Image[] _slotFrames = new Image[InventoryChangedEvent.SlotCount];
        [SerializeField] private Text[] _slotLabels = new Text[InventoryChangedEvent.SlotCount];
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button _useButton;
        [SerializeField] private Button _dropButton;
        [SerializeField] private Texture2D _cursor;
        [SerializeField] private Text _selectionLabel;
        [SerializeField] private Color _slotColor = new Color(0.13f, 0.14f, 0.16f, 0.97f);
        [SerializeField] private Color _selectedColor = new Color(0.50f, 0.38f, 0.15f, 0.98f);

        private InventoryChangedEvent _inventory;
        private int _selected = -1;
        private bool _ownsCursor;

        private void Awake()
        {
            for (int i = 0; i < _slotButtons.Length; i++)
            {
                if (_slotButtons[i] == null)
                    continue;

                int index = i;
                _slotButtons[i].onClick.AddListener(() => Select(index));
            }

            if (_closeButton != null)
                _closeButton.onClick.AddListener(OnCloseClicked);
            _useButton.onClick.AddListener(OnUseClicked);
            _dropButton.onClick.AddListener(OnDropClicked);
        }

        private void OnEnable()
        {
            GameEvents.InventoryOpenChanged += OnOpenChanged;
            GameEvents.InventoryChanged += OnInventoryChanged;
            GameEvents.DemoEnded += OnDemoEnded;
            SetWindowVisible(false);
        }

        private void OnDisable()
        {
            GameEvents.InventoryOpenChanged -= OnOpenChanged;
            GameEvents.InventoryChanged -= OnInventoryChanged;
            GameEvents.DemoEnded -= OnDemoEnded;
            SetWindowVisible(false);
        }

        private void OnOpenChanged(bool open) => SetWindowVisible(open);

        private void OnDemoEnded() => SetWindowVisible(false);

        private void OnInventoryChanged(InventoryChangedEvent value)
        {
            var previous = _inventory.Slots;
            _inventory = value;
            int slots = value.Slots != null ? value.Slots.Count : 0;
            for (int i = 0; i < _slotLabels.Length; i++)
            {
                InventorySlot slot = i < slots ? value.Slots[i] : InventorySlot.Empty;
                if (previous != null && i < previous.Count && previous[i].ItemId == slot.ItemId &&
                    previous[i].Count == slot.Count && previous[i].DisplayName == slot.DisplayName)
                    continue;

                if (_slotLabels[i] != null)
                    _slotLabels[i].text = FormatSlot(i, slot);

                if (_slotButtons[i] != null)
                    _slotButtons[i].interactable = !slot.IsEmpty;
            }

            // A drop clears the preview instead of arming another item for a second click.
            Select(_selected >= 0 && _selected < slots && value.Slots[_selected].IsEmpty
                ? -1 : value.SelectedIndex);
        }

        private void Select(int index)
        {
            var slots = _inventory.Slots;
            InventorySlot selected = slots != null && index >= 0 && index < slots.Count
                ? slots[index] : InventorySlot.Empty;
            _selected = selected.IsEmpty ? -1 : index;
            for (int i = 0; i < _slotFrames.Length; i++)
            {
                if (_slotFrames[i] != null)
                    _slotFrames[i].color = i == _selected ? _selectedColor : _slotColor;
            }

            _useButton.interactable = _dropButton.interactable = !selected.IsEmpty;
            if (_selectionLabel != null)
            {
                _selectionLabel.text = selected.IsEmpty
                    ? "SELECTED: none"
                    : selected.Count > 1
                        ? "SELECTED: " + selected.DisplayName + " x" + selected.Count
                        : "SELECTED: " + selected.DisplayName;
            }
        }

        private void OnUseClicked()
        {
            if (_selected >= 0)
                GameEvents.RaiseInventorySlotUseRequested(_selected);
        }

        private void OnDropClicked()
        {
            if (_selected >= 0)
                GameEvents.RaiseInventorySlotDropRequested(_selected);
        }

        private void OnCloseClicked() => GameEvents.RaiseInventoryCloseRequested();

        private void SetWindowVisible(bool visible)
        {
            if (visible)
                Select(_inventory.SelectedIndex);
            if (_cursor != null && _ownsCursor != visible)
            {
                // Hotspot at the tallest fingertip, measured from the top left.
                Cursor.SetCursor(visible ? _cursor : null, visible ? new Vector2(21f, 1f) : Vector2.zero, CursorMode.Auto);
                _ownsCursor = visible;
            }
            if (_window != null && _window.activeSelf != visible)
                _window.SetActive(visible);
        }

        private static string FormatSlot(int index, InventorySlot slot)
        {
            string number = (index + 1).ToString();
            if (slot.IsEmpty)
                return number + "\n\n-";

            return slot.Count > 1
                ? number + "\n\n" + slot.DisplayName + "\nx" + slot.Count
                : number + "\n\n" + slot.DisplayName;
        }
    }
}
