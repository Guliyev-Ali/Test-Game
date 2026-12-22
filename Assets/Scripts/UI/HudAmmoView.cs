using TestGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TestGame.UI
{
    /// <summary>HUD ammo counter of the drawn weapon. Listens to GameEvents.AmmoChanged.</summary>
    public sealed class HudAmmoView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Text _value;

        private bool _ended;

        private void OnEnable()
        {
            GameEvents.AmmoChanged += OnAmmoChanged;
            GameEvents.DemoEnded += OnDemoEnded;
            _ended = false;
            SetVisible(false);
        }

        private void OnDisable()
        {
            GameEvents.AmmoChanged -= OnAmmoChanged;
            GameEvents.DemoEnded -= OnDemoEnded;
        }

        private void OnDemoEnded()
        {
            _ended = true;
            SetVisible(false);
        }

        private void OnAmmoChanged(AmmoChangedEvent value)
        {
            if (_ended)
                return;

            SetVisible(true);
            if (_value != null)
                _value.text = value.InMagazine + " / " + value.Reserve;
        }

        private void SetVisible(bool visible)
        {
            if (_group != null)
                _group.alpha = visible ? 1f : 0f;
        }
    }
}
