using TestGame.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TestGame.UI
{
    /// <summary>
    /// Click to preview, double click to use, drag to move/swap or drag outside to drop.
    /// </summary>
    public sealed class InventoryWindowView : MonoBehaviour
    {
        [SerializeField] private GameObject _window;
        [SerializeField] private Button[] _slotButtons = new Button[InventoryChangedEvent.SlotCount];
        [SerializeField] private Image[] _slotFrames = new Image[InventoryChangedEvent.SlotCount];
        [SerializeField] private Text[] _slotLabels = new Text[InventoryChangedEvent.SlotCount];
        [SerializeField] private Button _closeButton;
        [SerializeField] private RectTransform _panel;
        [SerializeField] private Text _dragLabel;
        [SerializeField] private Texture2D _cursor;
        [SerializeField] private Text _selectionLabel;
        [SerializeField] private Color _slotColor = new Color(0.12f, 0.15f, 0.18f, 0.97f);
        [SerializeField] private Color _selectedColor = new Color(0.23f, 0.34f, 0.41f, 0.98f);
        [SerializeField] private Color _targetColor = new Color(0.28f, 0.43f, 0.51f);

        private InventoryChangedEvent _inventory;
        private int _selected = -1;
        private int _dragIndex = -1;
        private int _targetIndex = -1;
        private int _dragPointer;
        private bool _ownsCursor;

        private void Awake()
        {
            for (int i = 0; i < _slotButtons.Length; i++)
            {
                if (_slotButtons[i] == null)
                    continue;

                int index = i;
                _slotButtons[i].onClick.AddListener(() => Select(index));
                _slotButtons[i].gameObject.AddComponent<InventorySlotGesture>().Initialize(this, index);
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
            SetWindowVisible(false);
        }

        private void OnOpenChanged(bool open) => SetWindowVisible(open);

        private void OnDemoEnded() => SetWindowVisible(false);

        private void OnInventoryChanged(InventoryChangedEvent value)
        {
            CancelDrag();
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

            if (_selectionLabel != null)
            {
                _selectionLabel.text = selected.IsEmpty
                    ? "SELECTED: none"
                    : selected.Count > 1
                        ? "SELECTED: " + selected.DisplayName + " x" + selected.Count
                        : "SELECTED: " + selected.DisplayName;
            }
        }

        internal void Use(int index)
        {
            if (_slotButtons[index].IsInteractable() && _dragIndex < 0)
                GameEvents.RaiseInventorySlotUseRequested(index);
        }

        internal void BeginDrag(int index, PointerEventData pointer)
        {
            if (_dragIndex >= 0 || !_slotButtons[index].IsInteractable() || _inventory.Slots == null ||
                index >= _inventory.Slots.Count || _inventory.Slots[index].IsEmpty)
                return;

            Select(index);
            _dragIndex = index;
            _dragPointer = pointer.pointerId;
            _dragLabel.gameObject.SetActive(true);
            Drag(pointer);
        }

        internal void Drag(PointerEventData pointer)
        {
            if (_dragIndex < 0 || pointer.pointerId != _dragPointer)
                return;

            Vector2 point = pointer.position;
            Camera camera = pointer.pressEventCamera;
            bool outside = !RectTransformUtility.RectangleContainsScreenPoint(_panel, point, camera);
            SetTarget(outside ? -1 : SlotAt(pointer));
            string action = outside ? "DROP: " : _targetIndex < 0 ? "" :
                _inventory.Slots[_targetIndex].IsEmpty ? "MOVE: " : "SWAP: ";
            _dragLabel.text = action + _inventory.Slots[_dragIndex].DisplayName;
            _dragLabel.color = outside ? new Color(1f, 0.42f, 0.33f) : Color.white;
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(_panel, point, camera, out Vector3 world))
                _dragLabel.rectTransform.position = world + _panel.up * (36f * _panel.lossyScale.y);
        }

        private int SlotAt(PointerEventData pointer)
        {
            // Empty slots are disabled buttons, but are still valid drop targets.
            for (int i = 0; i < _slotFrames.Length && i < _inventory.Slots.Count; i++)
            {
                Image frame = _slotFrames[i];
                if (i != _dragIndex && frame != null && frame.isActiveAndEnabled &&
                    RectTransformUtility.RectangleContainsScreenPoint(frame.rectTransform,
                        pointer.position, pointer.pressEventCamera))
                    return i;
            }
            return -1;
        }

        private void SetTarget(int index)
        {
            if (_targetIndex == index)
                return;
            if (_targetIndex >= 0)
                _slotFrames[_targetIndex].color = _slotColor;
            _targetIndex = index;
            if (index >= 0)
                _slotFrames[index].color = _targetColor;
        }

        internal void EndDrag(PointerEventData pointer)
        {
            if (_dragIndex < 0 || pointer.pointerId != _dragPointer)
                return;

            int index = _dragIndex;
            int target = SlotAt(pointer);
            CancelDrag();
            if (!_window.activeInHierarchy)
                return;
            if (target >= 0)
            {
                GameEvents.RaiseInventorySlotMoveRequested(index, target);
                Select(target);
            }
            else if (!RectTransformUtility.RectangleContainsScreenPoint(_panel, pointer.position, pointer.pressEventCamera))
                GameEvents.RaiseInventorySlotDropRequested(index);
        }

        private void CancelDrag()
        {
            SetTarget(-1);
            _dragIndex = -1;
            if (_dragLabel != null)
                _dragLabel.gameObject.SetActive(false);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
                CancelDrag();
        }

        private void OnCloseClicked() => GameEvents.RaiseInventoryCloseRequested();

        private void SetWindowVisible(bool visible)
        {
            if (visible)
                Select(_inventory.SelectedIndex);
            else
                CancelDrag();
            if (_cursor != null && _ownsCursor != visible)
            {
                // Use the tallest fingertip; software rendering avoids a hardware cursor size limit.
                Cursor.SetCursor(visible ? _cursor : null, visible ? new Vector2(25f, 1f) : Vector2.zero,
                    visible ? CursorMode.ForceSoftware : CursorMode.Auto);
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
