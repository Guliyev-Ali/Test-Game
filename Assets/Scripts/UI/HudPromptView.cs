using TestGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TestGame.UI
{
    /// <summary>Interaction prompt in the HUD. Empty text from GameEvents.InteractionPromptChanged hides it.</summary>
    public sealed class HudPromptView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Text _label;

        private bool _ended;

        private void OnEnable()
        {
            GameEvents.InteractionPromptChanged += OnPromptChanged;
            GameEvents.DemoEnded += OnDemoEnded;
            _ended = false;
            SetVisible(false);
        }

        private void OnDisable()
        {
            GameEvents.InteractionPromptChanged -= OnPromptChanged;
            GameEvents.DemoEnded -= OnDemoEnded;
        }

        private void OnDemoEnded()
        {
            _ended = true;
            SetVisible(false);
        }

        private void OnPromptChanged(InteractionPromptChangedEvent value)
        {
            if (_ended)
                return;

            if (_label != null)
                _label.text = value.Text;

            SetVisible(value.IsVisible);
        }

        private void SetVisible(bool visible)
        {
            if (_group != null)
                _group.alpha = visible ? 1f : 0f;
        }
    }
}
