using TestGame.Core;
using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// The player's flashlight: F toggles it, the battery drains while it is on, the light dims and flickers
    /// when the battery runs low, and an empty battery is swapped for a spare one automatically.
    /// Reports to the HUD through <see cref="GameEvents.FlashlightBatteryChanged"/>.
    /// </summary>
    public sealed class Flashlight : MonoBehaviour
    {
        [SerializeField] private FlashlightConfig _config;
        [SerializeField] private PlayerInputReader _input;
        [Tooltip("Spot light that moves with the camera.")]
        [SerializeField] private Light _light;
        [Tooltip("Where spare batteries are kept. Optional.")]
        [SerializeField] private Inventory _items;

        private Health _health;
        private float _charge;
        private int _reportedPercent = -1;
        private bool _reportedOn;

        public bool IsOn { get; private set; }
        public float Charge => _charge;
        public float MaxCharge => _config.MaxCharge;
        public int SpareBatteries => _items != null ? _items.CountOf(_config.BatteryItemId) : 0;
        public string BatteryItemId => _config.BatteryItemId;

        private void Awake()
        {
            _health = GetComponentInParent<Health>();
            _charge = _config.StartCharge;
            _light.type = LightType.Spot;
            _light.range = _config.Range;
            _light.spotAngle = _config.SpotAngle;
            _light.innerSpotAngle = _config.InnerSpotAngle;
            _light.color = _config.Color;
            SetOn(_config.StartOn);
        }

        // Start, not Awake: HUD listeners subscribe in their OnEnable.
        private void Start() => Report(force: true);

        private void OnDisable() => _light.enabled = false;

        private void OnEnable() => _light.enabled = IsOn;

        private void Update()
        {
            // After death the light stays as it was: no switching, no drain, no battery swap.
            if (_health != null && !_health.IsAlive)
                return;

            // The switch does nothing in the pause menu or with the inventory open.
            bool busy = Time.timeScale == 0f || (_items != null && _items.IsOpen);
            if (_input != null && !busy && _input.WasFlashlightPressed)
                SetOn(!IsOn);

            if (IsOn)
            {
                _charge = Mathf.Max(0f, _charge - _config.DrainPerSecond * Time.deltaTime);
                if (_charge <= 0f && !UseSpareBattery())
                    SetOn(false);
            }

            UpdateBrightness();
            Report(force: false);
        }

        /// <summary>Turns the light on or off. It cannot turn on with an empty battery and no spare.</summary>
        public void SetOn(bool on)
        {
            if (on && _charge <= 0f && !UseSpareBattery())
                on = false;

            IsOn = on;
            _light.enabled = on && isActiveAndEnabled;
        }

        /// <summary>Puts in a fresh battery. Returns false when the battery is already full.</summary>
        public bool AddCharge(float amount)
        {
            if (amount <= 0f || _charge >= _config.MaxCharge)
                return false;

            _charge = Mathf.Min(_config.MaxCharge, _charge + amount);
            Report(force: false);
            return true;
        }

        /// <summary>
        /// Puts a fresh battery in without touching the inventory (the inventory takes the item away itself).
        /// Returns false when the battery is already full.
        /// </summary>
        public bool InsertBattery()
        {
            if (!AddCharge(_config.BatteryCharge))
                return false;

            if (!IsOn)
                SetOn(true);
            return true;
        }

        /// <summary>Uses one spare battery from the inventory, if there is one and it is not wasted.</summary>
        public bool UseSpareBattery()
        {
            if (_items == null || _charge >= _config.MaxCharge || !_items.TryRemove(_config.BatteryItemId))
                return false;

            AddCharge(_config.BatteryCharge);
            return true;
        }

        /// <summary>Puts back a saved charge and on/off state, for loading a checkpoint.</summary>
        internal void Restore(float charge, bool on)
        {
            _charge = Mathf.Clamp(charge, 0f, _config.MaxCharge);
            SetOn(on);
            Report(force: true);
        }

        private void UpdateBrightness()
        {
            if (!IsOn)
                return;

            float brightness = 1f;
            float lowCharge = _config.MaxCharge * _config.LowChargeShare;
            if (_charge < lowCharge && lowCharge > 0f)
            {
                float share = _charge / lowCharge;
                brightness = Mathf.Lerp(_config.LowMinBrightness, 1f, share);

                // Short dips that get more frequent as the battery empties.
                float noise = Mathf.PerlinNoise(Time.time * _config.FlickerSpeed, 0.37f);
                if (noise > 0.55f + 0.35f * share)
                    brightness *= 0.25f;
            }

            _light.intensity = _config.Intensity * brightness;
        }

        private void Report(bool force)
        {
            int percent = Mathf.CeilToInt(_charge / _config.MaxCharge * 100f);
            if (!force && percent == _reportedPercent && IsOn == _reportedOn)
                return;

            _reportedPercent = percent;
            _reportedOn = IsOn;
            GameEvents.RaiseFlashlightBatteryChanged(new FlashlightBatteryChangedEvent(_charge, _config.MaxCharge, IsOn));
        }
    }
}
