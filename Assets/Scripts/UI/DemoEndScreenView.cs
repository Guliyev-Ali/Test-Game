using System.Collections;
using TestGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TestGame.UI
{
    /// <summary>
    /// Final screen of the demo. On GameEvents.DemoEnded it fades the screen to black and then fades in the
    /// "To be continued" message and Restart / Quit buttons, replacing gameplay's temporary IMGUI placeholder.
    /// </summary>
    public sealed class DemoEndScreenView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _fadeGroup;
        [SerializeField] private CanvasGroup _textGroup;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _quitButton;
        [SerializeField, Min(0.01f)] private float _fadeDuration = 2.5f;
        [SerializeField, Min(0f)] private float _textDelay = 0.35f;
        [SerializeField, Min(0.01f)] private float _textFadeDuration = 0.9f;

        private Coroutine _routine;
        private bool _ended;
        private bool _ready;
        private bool _restarting;

        private void Awake()
        {
            if (_restartButton != null)
                _restartButton.onClick.AddListener(OnRestartClicked);

            if (_quitButton != null)
                _quitButton.onClick.AddListener(OnQuitClicked);
        }

        private void OnEnable()
        {
            GameEvents.DemoEnded += OnDemoEnded;
            _ended = false;
            _restarting = false;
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

            _ended = false;
            ResetScreen();
        }

        private void OnDestroy()
        {
            if (_restartButton != null)
                _restartButton.onClick.RemoveListener(OnRestartClicked);

            if (_quitButton != null)
                _quitButton.onClick.RemoveListener(OnQuitClicked);
        }

        // PlayerLook can capture the cursor on a click; keep the final menu usable afterwards.
        private void LateUpdate()
        {
            if (!_ready)
                return;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void ResetScreen()
        {
            _ready = false;
            if (_fadeGroup != null)
            {
                _fadeGroup.alpha = 0f;
                _fadeGroup.blocksRaycasts = false;
                _fadeGroup.interactable = false;
            }

            if (_textGroup != null)
            {
                _textGroup.alpha = 0f;
                _textGroup.interactable = false;
                _textGroup.blocksRaycasts = false;
            }
        }

        private void OnDemoEnded()
        {
            if (_ended)
                return;

            _ended = true;
            _routine = StartCoroutine(Play());
        }

        private IEnumerator Play()
        {
            ResetScreen();
            if (_fadeGroup != null)
                _fadeGroup.blocksRaycasts = true;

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
            {
                _textGroup.alpha = 1f;
                _textGroup.interactable = true;
                _textGroup.blocksRaycasts = true;
            }

            _ready = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (_restartButton != null)
                _restartButton.Select();

            _routine = null;
        }

        private void OnRestartClicked()
        {
            if (!_ready || _restarting)
                return;

            GameBootstrap bootstrap = GameBootstrap.Instance;
            if (bootstrap == null || bootstrap.IsLoading)
                return;

            _restarting = true;
            if (bootstrap.RestartLevel())
            {
                Time.timeScale = 1f;
                if (_textGroup != null)
                    _textGroup.interactable = false;
            }
            else
            {
                _restarting = false;
            }
        }

        private void OnQuitClicked()
        {
            if (_ready && !_restarting)
                Application.Quit();
        }
    }
}
