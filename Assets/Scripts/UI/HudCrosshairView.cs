using TestGame.Core;
using UnityEngine;

namespace TestGame.UI
{
    /// <summary>
    /// Crosshair in the middle of the screen. Hidden while aiming down the sights, while the inventory is open,
    /// when the player is dead and after the demo ending starts.
    /// </summary>
    public sealed class HudCrosshairView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;

        private bool _aiming;
        private bool _inventoryOpen;
        private bool _dead;
        private bool _ended;

        private void OnEnable()
        {
            GameEvents.AimingChanged += OnAimingChanged;
            GameEvents.InventoryOpenChanged += OnInventoryOpenChanged;
            GameEvents.HealthChanged += OnHealthChanged;
            GameEvents.DemoEnded += OnDemoEnded;
            _aiming = false;
            _inventoryOpen = false;
            _dead = false;
            _ended = false;
            Refresh();
        }

        private void OnDisable()
        {
            GameEvents.AimingChanged -= OnAimingChanged;
            GameEvents.InventoryOpenChanged -= OnInventoryOpenChanged;
            GameEvents.HealthChanged -= OnHealthChanged;
            GameEvents.DemoEnded -= OnDemoEnded;
        }

        private void OnAimingChanged(bool aiming)
        {
            _aiming = aiming;
            Refresh();
        }

        private void OnInventoryOpenChanged(bool open)
        {
            _inventoryOpen = open;
            Refresh();
        }

        private void OnHealthChanged(HealthChangedEvent value)
        {
            _dead = value.IsDead;
            Refresh();
        }

        private void OnDemoEnded()
        {
            _ended = true;
            Refresh();
        }

        private void Refresh()
        {
            if (_group != null)
                _group.alpha = _aiming || _inventoryOpen || _dead || _ended ? 0f : 1f;
        }
    }
}
