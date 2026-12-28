using UnityEngine;
using UnityEngine.EventSystems;

namespace TestGame.UI
{
    public sealed class InventorySlotGesture : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        private InventoryWindowView _window;
        private int _index;

        internal void Initialize(InventoryWindowView window, int index)
        {
            _window = window;
            _index = index;
        }

        public void OnPointerClick(PointerEventData pointer)
        {
            if (pointer.button == PointerEventData.InputButton.Left && pointer.clickCount == 2)
                _window.Use(_index);
        }

        public void OnBeginDrag(PointerEventData pointer)
        {
            if (pointer.button != PointerEventData.InputButton.Left)
                return;

            pointer.eligibleForClick = false;
            _window.BeginDrag(_index, pointer);
        }

        public void OnDrag(PointerEventData pointer) => _window.Drag(pointer);
        public void OnEndDrag(PointerEventData pointer) => _window.EndDrag(pointer);
    }
}
