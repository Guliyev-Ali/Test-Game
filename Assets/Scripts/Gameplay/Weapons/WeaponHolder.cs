using System;
using TestGame.Core;
using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// The guns the player can hold. Only one is drawn at a time; the others are put away. A gun can be drawn only
    /// while its item (from <see cref="WeaponConfig.ItemId"/>) is in the inventory. Using a weapon's inventory slot
    /// draws it, and a newly picked-up weapon is drawn at once.
    /// </summary>
    public sealed class WeaponHolder : MonoBehaviour, IInventoryItemUser
    {
        [Tooltip("Every gun the player can carry. Each one sits on its own child object with its view.")]
        [SerializeField] private Gun[] _guns = Array.Empty<Gun>();
        [SerializeField] private Inventory _inventory;

        private Gun _equipped;

        /// <summary>Raised after a different weapon was drawn (null: none).</summary>
        public event Action<Gun> EquippedChanged;

        public Gun Equipped => _equipped;

        public System.Collections.Generic.IReadOnlyList<Gun> Guns => _guns;

        public string EquippedItemId => _equipped != null ? _equipped.Config.ItemId : string.Empty;

        // Not in OnEnable: the open inventory turns this component off, and a weapon can be dropped from there.
        private void Awake()
        {
            if (_inventory != null)
                _inventory.Changed += OnInventoryChanged;
        }

        private void OnDestroy()
        {
            if (_inventory != null)
                _inventory.Changed -= OnInventoryChanged;
        }

        private void OnEnable()
        {
            if (_equipped != null)
                SetDrawn(_equipped, true);
        }

        private void OnDisable()
        {
            // Death or a cutscene: nothing can fire, but the drawn gun stays in view.
            foreach (Gun gun in _guns)
            {
                if (gun != null)
                    gun.enabled = false;
            }
        }

        private void Start()
        {
            Gun first = null;
            foreach (Gun gun in _guns)
            {
                if (gun != null && Owns(gun))
                {
                    first = gun;
                    break;
                }
            }

            Equip(_equipped != null ? _equipped : first, force: true);
        }

        public ItemUseResult TryUse(InventorySlot item)
        {
            Gun gun = Find(item.ItemId);
            if (gun == null)
                return ItemUseResult.NotUsed;

            Equip(gun, force: false);
            return ItemUseResult.Used;
        }

        /// <summary>Draws a saved weapon after a checkpoint loads.</summary>
        internal void EquipOnLoad(string itemId)
        {
            Gun gun = Find(itemId);
            if (gun != null)
                _equipped = gun; // Start draws it.
        }

        private void OnInventoryChanged(string itemId)
        {
            Gun picked = Find(itemId);
            if (isActiveAndEnabled && picked != null && picked != _equipped && Owns(picked))
            {
                Equip(picked, force: false);
                return;
            }

            if (_equipped == null)
                return;

            if (!Owns(_equipped))
                Equip(null, force: true);
            else if (!_equipped.enabled && itemId == _equipped.Config.AmmoItemId)
                _equipped.ReportAmmo(); // A gun that is off does not hear about dropped ammo.
        }

        private void Equip(Gun gun, bool force)
        {
            if (gun != null && !Owns(gun))
                return;
            if (!force && gun == _equipped)
                return;

            foreach (Gun other in _guns)
            {
                if (other != null)
                    SetDrawn(other, other == gun && isActiveAndEnabled);
            }

            bool changed = gun != _equipped;
            _equipped = gun;
            if (gun != null)
                gun.ReportAmmo();
            else
                GameEvents.RaiseAmmoChanged(new AmmoChangedEvent(0, 0));
            if (changed)
                EquippedChanged?.Invoke(gun);
        }

        private static void SetDrawn(Gun gun, bool drawn)
        {
            gun.enabled = drawn;
            if (gun.TryGetComponent(out GunView view))
                view.SetVisible(drawn);
        }

        private bool Owns(Gun gun) =>
            string.IsNullOrEmpty(gun.Config.ItemId) || (_inventory != null && _inventory.CountOf(gun.Config.ItemId) > 0);

        private Gun Find(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
                return null;

            foreach (Gun gun in _guns)
            {
                if (gun != null && gun.Config.ItemId == itemId)
                    return gun;
            }

            return null;
        }
    }
}
