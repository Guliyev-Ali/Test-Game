using TestGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TestGame.UI
{
    /// <summary>
    /// Six-slot inventory window. Gameplay opens and closes it through GameEvents.InventoryOpenChanged; the window
    /// only draws the slots from InventoryChanged and sends clicks back as InventorySlotUseRequested /
    /// InventoryCloseRequested. It never touches gameplay code directly.
    /// </summary>
    public sealed class InventoryWindowView : MonoBehaviour
    {
        [SerializeField] private GameObject _window;
        [SerializeField] private Button[] _slotButtons = new Button[InventoryChangedEvent.SlotCount];
        [SerializeField] private Image[] _slotFrames = new Image[InventoryChangedEvent.SlotCount];
        [SerializeField] private Text[] _slotLabels = new Text[InventoryChangedEvent.SlotCount];
        [SerializeField] private Button _closeButton;
        [SerializeField] private Text _selectionLabel;
        [SerializeField] private Color _slotColor = new Color(0.13f, 0.14f, 0.16f, 0.97f);
        [SerializeField] private Color _selectedColor = new Color(0.50f, 0.38f, 0.15f, 0.98f);

        private void Awake()
        {
            for (int i = 0; i < _slotButtons.Length; i++)
            {
                if (_slotButtons[i] == null)
                    continue;

                int index = i;
                _slotButtons[i].onClick.AddListener(() => OnSlotClicked(index));
            }

            if (_closeButton != null)
                _closeButton.onClick.AddListener(OnCloseClicked);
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
        }

        private void OnOpenChanged(bool open) => SetWindowVisible(open);

        private void OnDemoEnded() => SetWindowVisible(false);

        private void OnInventoryChanged(InventoryChangedEvent value)
        {
            int slots = value.Slots != null ? value.Slots.Count : 0;
            for (int i = 0; i < _slotLabels.Length; i++)
            {
                InventorySlot slot = i < slots ? value.Slots[i] : InventorySlot.Empty;
                if (_slotLabels[i] != null)
                    _slotLabels[i].text = FormatSlot(i, slot);

                if (_slotFrames[i] != null)
                    _slotFrames[i].color = i == value.SelectedIndex ? _selectedColor : _slotColor;

                if (_slotButtons[i] != null)
                    _slotButtons[i].interactable = !slot.IsEmpty;
            }

            bool hasSelection = value.Slots != null && value.HasSelection;
            InventorySlot selected = hasSelection ? value.Slots[value.SelectedIndex] : InventorySlot.Empty;
            if (_selectionLabel != null)
            {
                _selectionLabel.text = selected.IsEmpty
                    ? "SELECTED: none"
                    : selected.Count > 1
                        ? "SELECTED: " + selected.DisplayName + " x" + selected.Count
                        : "SELECTED: " + selected.DisplayName;
            }
        }

        private void OnSlotClicked(int index) => GameEvents.RaiseInventorySlotUseRequested(index);

        private void OnCloseClicked() => GameEvents.RaiseInventoryCloseRequested();

        private void SetWindowVisible(bool visible)
        {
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
