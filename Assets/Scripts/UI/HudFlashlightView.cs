using TestGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TestGame.UI
{
    /// <summary>HUD flashlight charge bar. Listens to GameEvents.FlashlightBatteryChanged.</summary>
    public sealed class HudFlashlightView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Image _fill;
        [SerializeField] private Text _value;
        [SerializeField] private Color _onColor = new Color(0.90f, 0.82f, 0.55f, 1f);
        [SerializeField] private Color _lowColor = new Color(0.76f, 0.34f, 0.14f, 1f);
        [SerializeField] private Color _offColor = new Color(0.35f, 0.36f, 0.37f, 1f);
        [SerializeField, Range(0f, 1f)] private float _lowThreshold = 0.2f;

        private bool _ended;

        private void OnEnable()
        {
            GameEvents.FlashlightBatteryChanged += OnBatteryChanged;
            GameEvents.DemoEnded += OnDemoEnded;
            _ended = false;
            SetVisible(false);
        }

        private void OnDisable()
        {
            GameEvents.FlashlightBatteryChanged -= OnBatteryChanged;
            GameEvents.DemoEnded -= OnDemoEnded;
        }

        private void OnDemoEnded()
        {
            _ended = true;
            SetVisible(false);
        }

        private void OnBatteryChanged(FlashlightBatteryChangedEvent value)
        {
            if (_ended)
                return;

            SetVisible(true);
            Color color = _offColor;
            if (value.IsOn)
                color = value.Normalized <= _lowThreshold ? _lowColor : _onColor;

            if (_fill != null)
            {
                _fill.fillAmount = value.Normalized;
                _fill.color = color;
            }

            if (_value != null)
            {
                _value.text = value.IsOn
                    ? "LIGHT " + Mathf.CeilToInt(value.Normalized * 100f) + "%"
                    : "LIGHT OFF";
                _value.color = color;
            }
        }

        private void SetVisible(bool visible)
        {
            if (_group != null)
                _group.alpha = visible ? 1f : 0f;
        }
    }
}
