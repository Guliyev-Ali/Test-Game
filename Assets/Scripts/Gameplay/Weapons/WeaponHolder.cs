using System;
using TestGame.Core;
using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// The guns the player can hold. Only one is drawn at a time; the others are put away. A gun can be drawn only
    /// while its item (from <see cref="WeaponConfig.ItemId"/>) is in the inventory. Using a weapon's inventory slot
    /// draws it. Picking up a new weapon starts the same transition.
    /// </summary>
    public sealed class WeaponHolder : MonoBehaviour, IInventoryItemUser
    {
        [Tooltip("Every gun the player can carry. Each one sits on its own child object with its view.")]
        [SerializeField] private Gun[] _guns = Array.Empty<Gun>();
        [SerializeField] private Inventory _inventory;
        [SerializeField] private AudioClip _switchClip;

        private const float SwitchDuration = 1.5f;
        private const float Handoff = 0.60f;
        private Gun _equipped;
        private Gun _target;
        private double _elapsed;
        private double _lastTime;
        private AudioSource _sound;
        private bool _paused;

        /// <summary>Raised after a different weapon was drawn (null: none).</summary>
        public event Action<Gun> EquippedChanged;

        public Gun Equipped => _equipped;

        public System.Collections.Generic.IReadOnlyList<Gun> Guns => _guns;

        public string EquippedItemId => _equipped != null ? _equipped.Config.ItemId : string.Empty;

        // Not in OnEnable: the open inventory turns this component off, and a weapon can be dropped from there.
        private void Awake()
        {
            if (_switchClip != null)
            {
                _sound = gameObject.AddComponent<AudioSource>();
                _sound.playOnAwake = false;
                _sound.clip = _switchClip;
                _sound.volume = 0.8f;
            }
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
            _lastTime = Time.timeAsDouble;
            if (_target == null && _equipped != null)
                SetDrawn(_equipped, true);
        }

        private void OnDisable()
        {
            PauseSound(true);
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

            Equip(_equipped != null ? _equipped : first);
        }

        public ItemUseResult TryUse(InventorySlot item)
        {
            Gun gun = Find(item.ItemId);
            if (gun == null)
                return ItemUseResult.NotUsed;

            RequestWeapon(gun);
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
                RequestWeapon(picked);
                return;
            }

            if (_target != null && !Owns(_target))
                EndSwitch();
            if (_equipped == null)
                return;

            if (!Owns(_equipped))
                Equip(null);
            else if (!_equipped.enabled && itemId == _equipped.Config.AmmoItemId)
                _equipped.ReportAmmo(); // A gun that is off does not hear about dropped ammo.
        }

        private void RequestWeapon(Gun gun)
        {
            if (gun == _equipped || _target != null || !Owns(gun))
                return;
            if (_equipped == null)
            {
                Equip(gun);
                return;
            }

            // Keep the view alive while disabling fire, ADS and reload. Inventory use can
            // request a switch while this component is disabled; resume on close.
            _target = gun;
            _elapsed = 0f;
            _lastTime = Time.timeAsDouble;
            _equipped.enabled = false;
        }

        private void Update()
        {
            if (_target == null)
                return;
            PauseSound(Time.timeScale == 0f);
            _elapsed += Time.timeAsDouble - _lastTime;
            _lastTime = Time.timeAsDouble;
            float elapsed = (float)_elapsed;
            if (elapsed < Handoff)
            {
                if (_equipped != null && _equipped.TryGetComponent(out GunView outgoing))
                    outgoing.SetSwitchPose(elapsed / Handoff, drawing: false);
                return;
            }

            if (_equipped != _target)
            {
                Equip(_target);
                if (_sound != null)
                    _sound.Play();
            }
            if (elapsed >= SwitchDuration)
                EndSwitch();
            else if (_equipped.TryGetComponent(out GunView incoming))
                incoming.SetSwitchPose((elapsed - Handoff) / (SwitchDuration - Handoff), drawing: true);
        }

        private void PauseSound(bool pause)
        {
            if (_sound == null || _target == null || pause == _paused)
                return;
            _paused = pause;
            if (pause)
                _sound.Pause();
            else
                _sound.UnPause();
        }

        private void EndSwitch()
        {
            _target = null;
            _paused = false;
            if (_sound != null)
                _sound.Stop();
            if (_equipped == null)
                return;
            if (_equipped.TryGetComponent(out GunView view))
                view.SetSwitchPose(1f, drawing: true);
            _equipped.enabled = isActiveAndEnabled && Owns(_equipped);
        }

        private void Equip(Gun gun)
        {
            if (gun != null && !Owns(gun))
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

        private void SetDrawn(Gun gun, bool drawn)
        {
            gun.enabled = drawn && _target == null;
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
