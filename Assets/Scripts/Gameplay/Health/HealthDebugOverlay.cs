using UnityEngine;
using UnityEngine.InputSystem;

namespace TestGame.Gameplay
{
    /// <summary>
    /// Temporary developer aid until the HUD (zone B) exists: small health text in the corner, and keys
    /// 1 / 2 use painkillers / a bandage. Editor and development builds only. Hides itself as soon as a
    /// canvas whose name contains "HUD" is active in the scene.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class HealthDebugOverlay : MonoBehaviour
    {
        private const float HudCheckInterval = 1f;

        [SerializeField] private bool _medicineKeys = true;

        private Health _health;
        private GUIStyle _style;
        private float _nextHudCheck;
        private bool _hudPresent;

        private void Awake()
        {
            _health = GetComponent<Health>();
            if (!Debug.isDebugBuild)
                enabled = false;
        }

        private void Update()
        {
            if (Time.unscaledTime >= _nextHudCheck)
            {
                _nextHudCheck = Time.unscaledTime + HudCheckInterval;
                _hudPresent = IsHudPresent();
            }

            if (_hudPresent || !_medicineKeys || Keyboard.current == null)
                return;

            if (Keyboard.current.digit1Key.wasPressedThisFrame)
                _health.UseMedicine(MedicineType.Painkillers);
            if (Keyboard.current.digit2Key.wasPressedThisFrame)
                _health.UseMedicine(MedicineType.Bandage);
        }

        private void OnGUI()
        {
            if (_hudPresent)
                return;

            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
            string bandage = _health.IsBandaging ? "  (bandage...)" : string.Empty;
            string keys = _medicineKeys ? "\n[1] painkillers  [2] bandage" : string.Empty;
            string text = $"HP {Mathf.CeilToInt(_health.Current)} / {Mathf.RoundToInt(_health.Max)}{bandage}{keys}";

            var area = new Rect(16f, 12f, 480f, 72f);
            _style.normal.textColor = Color.black;
            GUI.Label(new Rect(area.x + 1f, area.y + 1f, area.width, area.height), text, _style);
            _style.normal.textColor = _health.IsAlive ? Color.white : new Color(1f, 0.3f, 0.3f);
            GUI.Label(area, text, _style);
        }

        // Name convention agreed with zone B; no reference to UI code is needed.
        private static bool IsHudPresent()
        {
            foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
            {
                if (canvas.isRootCanvas && canvas.name.IndexOf("HUD", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }

            return false;
        }
    }
}
