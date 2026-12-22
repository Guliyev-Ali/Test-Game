using TestGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TestGame.UI
{
    /// <summary>
    /// Death screen. Shows when GameEvents.HealthChanged reports a dead player, fades in, and hides on a level
    /// load or when health is alive again. Restart goes through GameBootstrap.RestartLevel(); the automatic
    /// restart after a delay is gameplay's job.
    /// </summary>
    public sealed class DeathScreenView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField, Min(0.01f)] private float _fadeInDuration = 0.9f;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _quitButton;

        private GameBootstrap _bootstrap;
        private bool _dead;
        private float _alpha;

        private void Awake()
        {
            if (_restartButton != null)
                _restartButton.onClick.AddListener(OnRestartClicked);

            if (_quitButton != null)
                _quitButton.onClick.AddListener(OnQuitClicked);

            Apply();
        }

        private void OnEnable()
        {
            GameEvents.HealthChanged += OnHealthChanged;
            GameEvents.DemoEnded += OnDemoEnded;
            _bootstrap = GameBootstrap.Instance;
            if (_bootstrap != null)
                _bootstrap.LevelLoaded += OnLevelLoaded;

            _dead = false;
            _alpha = 0f;
            Apply();
        }

        private void OnDisable()
        {
            GameEvents.HealthChanged -= OnHealthChanged;
            GameEvents.DemoEnded -= OnDemoEnded;
            if (_bootstrap != null)
                _bootstrap.LevelLoaded -= OnLevelLoaded;

            _bootstrap = null;
        }

        private void Update()
        {
            if (!_dead || _alpha >= 1f)
                return;

            _alpha = Mathf.MoveTowards(_alpha, 1f, Time.unscaledDeltaTime / _fadeInDuration);
            Apply();
        }

        private void OnHealthChanged(HealthChangedEvent value)
        {
            _dead = value.IsDead;
            if (!_dead)
                _alpha = 0f;

            Apply();
        }

        private void OnDemoEnded()
        {
            _dead = false;
            _alpha = 0f;
            Apply();
        }

        private void OnLevelLoaded(string sceneName)
        {
            _dead = false;
            _alpha = 0f;
            Apply();
        }

        private void Apply()
        {
            if (_group == null)
                return;

            _group.alpha = _alpha;
            _group.interactable = _dead;
            _group.blocksRaycasts = _dead;
        }

        private void OnRestartClicked()
        {
            GameBootstrap bootstrap = GameBootstrap.Instance;
            if (bootstrap != null)
                bootstrap.RestartLevel();
        }

        private void OnQuitClicked() => Application.Quit();
    }
}
