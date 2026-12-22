using System.Collections;
using TestGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TestGame.UI
{
    /// <summary>
    /// Final screen of the demo. On GameEvents.DemoEnded it fades the screen to black and then fades in the
    /// "To be continued" message, replacing gameplay's temporary IMGUI placeholder.
    /// </summary>
    public sealed class DemoEndScreenView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _fadeGroup;
        [SerializeField] private CanvasGroup _textGroup;
        [SerializeField, Min(0.01f)] private float _fadeDuration = 2.5f;
        [SerializeField, Min(0f)] private float _textDelay = 0.35f;
        [SerializeField, Min(0.01f)] private float _textFadeDuration = 0.9f;

        private Coroutine _routine;

        private void OnEnable()
        {
            GameEvents.DemoEnded += OnDemoEnded;
            ResetScreen();
        }

        private void OnDisable()
        {
            GameEvents.DemoEnded -= OnDemoEnded;
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }
        }

        private void ResetScreen()
        {
            if (_fadeGroup != null)
            {
                _fadeGroup.alpha = 0f;
                _fadeGroup.blocksRaycasts = false;
            }

            if (_textGroup != null)
                _textGroup.alpha = 0f;
        }

        private void OnDemoEnded()
        {
            if (_routine == null)
                _routine = StartCoroutine(Play());
        }

        private IEnumerator Play()
        {
            ResetScreen();
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / _fadeDuration)
            {
                if (_fadeGroup != null)
                    _fadeGroup.alpha = Mathf.Clamp01(t);

                yield return null;
            }

            if (_fadeGroup != null)
                _fadeGroup.alpha = 1f;

            if (_textDelay > 0f)
                yield return new WaitForSecondsRealtime(_textDelay);

            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / _textFadeDuration)
            {
                if (_textGroup != null)
                    _textGroup.alpha = Mathf.Clamp01(t);

                yield return null;
            }

            if (_textGroup != null)
                _textGroup.alpha = 1f;

            if (_fadeGroup != null)
                _fadeGroup.blocksRaycasts = true;

            _routine = null;
        }
    }
}
