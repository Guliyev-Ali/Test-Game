using System.Text;
using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// Temporary developer aid until the HUD (zone B) exists: small health, stamina, flashlight, ammo and inventory
    /// text in the corner. Editor and development builds only. Hides itself as soon as a canvas whose name contains
    /// "HUD" is active in the scene.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class HealthDebugOverlay : MonoBehaviour
    {
        private const float HudCheckInterval = 1f;

        private Health _health;
        private Flashlight _flashlight;
        private WeaponHolder _weapons;
        private Stamina _stamina;
        private Inventory _inventory;
        private readonly StringBuilder _slotsText = new();
        private GUIStyle _style;
        private float _nextHudCheck;
        private float _savedMessageUntil;
        private bool _hudPresent;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _flashlight = GetComponent<Flashlight>();
            _weapons = GetComponent<WeaponHolder>();
            _stamina = GetComponent<Stamina>();
            _inventory = GetComponent<Inventory>();
            if (!Debug.isDebugBuild)
                enabled = false;
        }

        private void OnEnable() => Checkpoint.Saved += OnSaved;

        private void OnDisable() => Checkpoint.Saved -= OnSaved;

        private void OnSaved(string radioId) => _savedMessageUntil = Time.unscaledTime + 2.5f;

        private void Update()
        {
            if (Time.unscaledTime >= _nextHudCheck)
            {
                _nextHudCheck = Time.unscaledTime + HudCheckInterval;
                _hudPresent = IsHudPresent();
            }
        }

        private void OnGUI()
        {
            if (_hudPresent)
                return;

            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
            string bandage = _health.IsBandaging ? "  (bandage...)" : string.Empty;
            string keys = _inventory != null ? "\n" + DescribeInventory() : string.Empty;
            string light = string.Empty;
            if (_flashlight != null)
            {
                int percent = Mathf.CeilToInt(_flashlight.Charge / _flashlight.MaxCharge * 100f);
                string spares = _flashlight.SpareBatteries > 0 ? $" (+{_flashlight.SpareBatteries} spare)" : string.Empty;
                light = $"\nLight {(_flashlight.IsOn ? "on" : "off")} {percent}%{spares}  [F]";
            }

            string stamina = string.Empty;
            if (_stamina != null)
                stamina = $"\nStamina {Mathf.CeilToInt(_stamina.Current)}{(_stamina.IsExhausted ? "  (out of breath)" : string.Empty)}  [Shift]";

            string ammo = string.Empty;
            Gun gun = _weapons != null ? _weapons.Equipped : null;
            if (gun != null)
                ammo = $"\n{gun.Config.DisplayName}: {gun.InMagazine} / {gun.Reserve}{(gun.IsReloading ? "  (reloading...)" : string.Empty)}  [R]";

            string saved = Time.unscaledTime < _savedMessageUntil ? "\nGame saved" : string.Empty;
            string text = $"HP {Mathf.CeilToInt(_health.Current)} / {Mathf.RoundToInt(_health.Max)}{bandage}{stamina}{light}{ammo}{keys}{saved}";

            var area = new Rect(16f, 12f, 900f, 232f);
            _style.normal.textColor = Color.black;
            GUI.Label(new Rect(area.x + 1f, area.y + 1f, area.width, area.height), text, _style);
            _style.normal.textColor = _health.IsAlive ? Color.white : new Color(1f, 0.3f, 0.3f);
            GUI.Label(area, text, _style);
        }

        private string DescribeInventory()
        {
            _slotsText.Clear();
            for (int i = 0; i < Inventory.SlotCount; i++)
            {
                var slot = _inventory.GetSlot(i);
                string mark = i == _inventory.SelectedIndex ? ">" : string.Empty;
                string item = slot.IsEmpty ? "-" : slot.Count > 1 ? $"{slot.DisplayName} x{slot.Count}" : slot.DisplayName;
                _slotsText.Append(mark).Append('[').Append(i + 1).Append("] ").Append(item).Append("  ");
            }

            return _slotsText.ToString();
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
