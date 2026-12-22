using TestGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TestGame.UI
{
    /// <summary>HUD stamina bar. Listens to GameEvents.StaminaChanged; hides itself until the first update.</summary>
    public sealed class HudStaminaView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Image _fill;

        private bool _ended;

        private void OnEnable()
        {
            GameEvents.StaminaChanged += OnStaminaChanged;
            GameEvents.DemoEnded += OnDemoEnded;
            _ended = false;
            SetVisible(false);
        }

        private void OnDisable()
        {
            GameEvents.StaminaChanged -= OnStaminaChanged;
            GameEvents.DemoEnded -= OnDemoEnded;
        }

        private void OnDemoEnded()
        {
            _ended = true;
            SetVisible(false);
        }

        private void OnStaminaChanged(StaminaChangedEvent value)
        {
            if (_ended)
                return;

            SetVisible(true);
            if (_fill != null)
                _fill.fillAmount = value.Normalized;
        }

        private void SetVisible(bool visible)
        {
            if (_group != null)
                _group.alpha = visible ? 1f : 0f;
        }
    }
}
