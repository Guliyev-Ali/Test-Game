using TestGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TestGame.UI
{
    /// <summary>HUD health bar and number. Listens to GameEvents.HealthChanged; hides itself until the first update.</summary>
    public sealed class HudHealthView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Image _fill;
        [SerializeField] private Text _value;
        [SerializeField] private Color _healthyColor = new Color(0.82f, 0.86f, 0.84f, 1f);
        [SerializeField] private Color _lowColor = new Color(0.72f, 0.16f, 0.14f, 1f);
        [SerializeField, Range(0f, 1f)] private float _lowThreshold = 0.3f;

        private bool _ended;

        private void OnEnable()
        {
            GameEvents.HealthChanged += OnHealthChanged;
            GameEvents.DemoEnded += OnDemoEnded;
            _ended = false;
            SetVisible(false);
        }

        private void OnDisable()
        {
            GameEvents.HealthChanged -= OnHealthChanged;
            GameEvents.DemoEnded -= OnDemoEnded;
        }

        private void OnDemoEnded()
        {
            _ended = true;
            SetVisible(false);
        }

        private void OnHealthChanged(HealthChangedEvent value)
        {
            if (_ended)
                return;

            SetVisible(true);
            if (_fill != null)
            {
                _fill.fillAmount = value.Normalized;
                _fill.color = value.Normalized <= _lowThreshold ? _lowColor : _healthyColor;
            }

            if (_value != null)
                _value.text = Mathf.CeilToInt(value.Current).ToString();
        }

        private void SetVisible(bool visible)
        {
            if (_group != null)
                _group.alpha = visible ? 1f : 0f;
        }
    }
}
