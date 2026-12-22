using TestGame.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TestGame.UI
{
    /// <summary>
    /// Pause menu. Esc toggles it while the player is alive, the inventory is closed and the demo has not ended.
    /// While paused the game time stops and the cursor is free; gameplay's look, aim and fire already ignore an
    /// unlocked cursor, so the UI does not need to touch gameplay components.
    /// </summary>
    public sealed class PauseMenuView : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _quitButton;
        [SerializeField] private Key _toggleKey = Key.Escape;

        private bool _paused;
        private bool _inventoryOpen;
        private bool _wasInventoryOpen;
        private bool _dead;
        private bool _ended;
        private int _inventoryClosedFrame = -1;

        private void Awake()
        {
            if (_resumeButton != null)
                _resumeButton.onClick.AddListener(OnResumeClicked);

            if (_restartButton != null)
                _restartButton.onClick.AddListener(OnRestartClicked);

            if (_quitButton != null)
                _quitButton.onClick.AddListener(OnQuitClicked);

            Apply();
        }

        private void OnEnable()
        {
            GameEvents.InventoryOpenChanged += OnInventoryOpenChanged;
            GameEvents.HealthChanged += OnHealthChanged;
            GameEvents.DemoEnded += OnDemoEnded;
            _paused = false;
            _inventoryOpen = false;
            _wasInventoryOpen = false;
            _dead = false;
            _ended = false;
            _inventoryClosedFrame = -1;
            Apply();
        }

        private void OnDisable()
        {
            GameEvents.InventoryOpenChanged -= OnInventoryOpenChanged;
            GameEvents.HealthChanged -= OnHealthChanged;
            GameEvents.DemoEnded -= OnDemoEnded;
            if (_paused)
            {
                _paused = false;
                Time.timeScale = 1f;
            }

            Apply();
        }

        private void Update()
        {
            if (_dead || _ended || _inventoryOpen)
                return;

            // The Esc that closes the inventory must not open the pause menu in the same frame.
            if (Time.frameCount == _inventoryClosedFrame)
                return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard[_toggleKey].wasPressedThisFrame)
                return;

            SetPaused(!_paused, true);
        }

        // Runs after PlayerLook: a click on a menu button must not capture the cursor again.
        private void LateUpdate()
        {
            if (!_paused)
                return;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnInventoryOpenChanged(bool open)
        {
            if (_wasInventoryOpen && !open)
                _inventoryClosedFrame = Time.frameCount;

            _wasInventoryOpen = open;
            _inventoryOpen = open;
            if (open && _paused)
                SetPaused(false, false);
        }

        private void OnHealthChanged(HealthChangedEvent value)
        {
            _dead = value.IsDead;
            if (_dead && _paused)
                SetPaused(false, true);
        }

        private void OnDemoEnded()
        {
            _ended = true;
            if (_paused)
                SetPaused(false, true);
        }

        private void SetPaused(bool paused, bool restoreCursor)
        {
            _paused = paused;
            if (paused)
            {
                Time.timeScale = 0f;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                Time.timeScale = 1f;
                if (restoreCursor && !_inventoryOpen && !_dead && !_ended)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }

            Apply();
        }

        private void Apply()
        {
            if (_panel != null && _panel.activeSelf != _paused)
                _panel.SetActive(_paused);
        }

        private void OnResumeClicked() => SetPaused(false, true);

        private void OnRestartClicked()
        {
            if (_paused)
                SetPaused(false, false);

            GameBootstrap bootstrap = GameBootstrap.Instance;
            if (bootstrap != null)
                bootstrap.RestartLevel();
        }

        private void OnQuitClicked() => Application.Quit();
    }
}
