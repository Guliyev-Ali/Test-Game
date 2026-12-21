using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// Temporary developer aid until the HUD (zone B) exists: small health, stamina, flashlight and ammo text in the
    /// corner, a crosshair in the middle (hidden while aiming down the sights), and a plain six-slot window while the
    /// inventory is open (click a slot to use it). Editor and development builds only. Hides itself as soon as a canvas whose name contains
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
        private GUIStyle _slotStyle;
        private WeaponAim _aim;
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
            _aim = GetComponent<WeaponAim>();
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
            string keys = _inventory != null ? "\n[I] / [Tab] inventory" : string.Empty;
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

            if (_inventory != null && _inventory.IsOpen)
                DrawInventoryWindow();
            else
                DrawCrosshair();
        }

        private void DrawCrosshair()
        {
            if (!_health.IsAlive || _weapons == null || _weapons.Equipped == null || (_aim != null && _aim.IsAiming))
                return;

            const float length = 8f;
            const float gap = 5f;
            const float thickness = 2f;
            float x = Screen.width * 0.5f;
            float y = Screen.height * 0.5f;
            DrawBar(new Rect(x - gap - length, y - thickness * 0.5f, length, thickness));
            DrawBar(new Rect(x + gap, y - thickness * 0.5f, length, thickness));
            DrawBar(new Rect(x - thickness * 0.5f, y - gap - length, thickness, length));
            DrawBar(new Rect(x - thickness * 0.5f, y + gap, thickness, length));
        }

        // White bar with a thin dark edge so it shows on light and dark walls.
        private static void DrawBar(Rect bar)
        {
            Color before = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(bar.x - 1f, bar.y - 1f, bar.width + 2f, bar.height + 2f), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, 0.85f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = before;
        }

        private void DrawInventoryWindow()
        {
            const float size = 120f;
            const float gap = 10f;
            float width = Inventory.SlotCount * size + (Inventory.SlotCount - 1) * gap;
            float left = (Screen.width - width) * 0.5f;
            float top = Screen.height * 0.5f - size * 0.5f;

            Color before = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(left - 20f, top - 50f, width + 40f, size + 100f), Texture2D.whiteTexture);
            GUI.color = before;

            _slotStyle ??= new GUIStyle(GUI.skin.button) { fontSize = 16, wordWrap = true };
            _style.normal.textColor = Color.white;
            GUI.Label(new Rect(left, top - 42f, width, 32f), "Inventory - click or press 1-6 to use,  I / Tab / Esc to close", _style);
            for (int i = 0; i < Inventory.SlotCount; i++)
            {
                var slot = _inventory.GetSlot(i);
                string label = slot.IsEmpty ? $"{i + 1}\n\n-" : slot.Count > 1 ? $"{i + 1}\n\n{slot.DisplayName}\nx{slot.Count}" : $"{i + 1}\n\n{slot.DisplayName}";
                var rect = new Rect(left + i * (size + gap), top, size, size);
                GUI.color = i == _inventory.SelectedIndex ? new Color(1f, 0.85f, 0.4f) : Color.white;
                if (GUI.Button(rect, label, _slotStyle) && !slot.IsEmpty)
                {
                    _inventory.Select(i);
                    _inventory.UseSlot(i);
                }
            }

            GUI.color = before;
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
