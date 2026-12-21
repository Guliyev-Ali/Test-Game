using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>Tunable numbers for the player's flashlight: battery, light shape and the low-battery flicker.</summary>
    [CreateAssetMenu(fileName = "FlashlightConfig", menuName = "Test Game/Gameplay/Flashlight Config")]
    public sealed class FlashlightConfig : ScriptableObject
    {
        [Header("Battery")]
        [SerializeField, Min(1f)] private float _maxCharge = 100f;
        [SerializeField, Min(0f)] private float _startCharge = 100f;
        [Tooltip("Charge lost per second while the light is on. 0.5 of 100 = about 3 minutes 20 seconds.")]
        [SerializeField, Min(0f)] private float _drainPerSecond = 0.5f;
        [Tooltip("Charge one spare battery gives.")]
        [SerializeField, Min(0f)] private float _batteryCharge = 100f;
        [Tooltip("Item id of spare batteries in the player's collected items.")]
        [SerializeField] private string _batteryItemId = "battery";
        [SerializeField] private bool _startOn = true;

        [Header("Light")]
        [SerializeField, Min(0f)] private float _intensity = 6f;
        [SerializeField, Min(0f)] private float _range = 25f;
        [SerializeField, Range(1f, 179f)] private float _spotAngle = 60f;
        [SerializeField, Range(0f, 179f)] private float _innerSpotAngle = 32f;
        [SerializeField] private Color _color = new Color(1f, 0.95f, 0.85f);

        [Header("Low battery")]
        [Tooltip("Below this share of the charge the light dims and flickers.")]
        [SerializeField, Range(0f, 1f)] private float _lowChargeShare = 0.2f;
        [Tooltip("Brightness left when the battery is almost empty, as a share of full.")]
        [SerializeField, Range(0f, 1f)] private float _lowMinBrightness = 0.35f;
        [SerializeField, Min(0f)] private float _flickerSpeed = 9f;

        public float MaxCharge => _maxCharge;
        public float StartCharge => Mathf.Min(_startCharge, _maxCharge);
        public float DrainPerSecond => _drainPerSecond;
        public float BatteryCharge => _batteryCharge;
        public string BatteryItemId => _batteryItemId;
        public bool StartOn => _startOn;
        public float Intensity => _intensity;
        public float Range => _range;
        public float SpotAngle => _spotAngle;
        public float InnerSpotAngle => Mathf.Min(_innerSpotAngle, _spotAngle);
        public Color Color => _color;
        public float LowChargeShare => _lowChargeShare;
        public float LowMinBrightness => _lowMinBrightness;
        public float FlickerSpeed => _flickerSpeed;
    }
}
