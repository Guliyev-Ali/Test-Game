using System;
using System.Collections;
using System.IO;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace TestGame.Core
{
    /// <summary>
    /// Persistent scene bootstrap. It is placed in Main.unity and survives single-scene loads so any module
    /// can load a level or restart after death through <see cref="Instance"/> without referencing Gameplay or UI.
    /// When Play Mode starts in a scene without a bootstrap (for example a Dev scene), it creates itself.
    /// </summary>
    [DefaultExecutionOrder(-10000)]
    [DisallowMultipleComponent]
    [NoAutoStaticsCleanup] // OnDestroy clears the instance; Instance recreates it on demand in Play Mode.
    public sealed class GameBootstrap : MonoBehaviour
    {
        [Tooltip("Scene name from Build Settings to load after Main. Leave empty to stay in Main.")]
        [SerializeField] private string _initialLevelScene = string.Empty;

        private static GameBootstrap _instance;
        private bool _isDuplicate;
        private string _currentLevelPath = string.Empty;

        /// <summary>
        /// The active bootstrap. In Play Mode it is created on demand in scenes that do not contain one;
        /// outside Play Mode it is always null.
        /// </summary>
        public static GameBootstrap Instance
        {
            get
            {
                if (_instance == null && Application.isPlaying)
                    CreateInstance();

                return _instance;
            }
        }

        /// <summary>Name of the currently active scene or the level loaded through the bootstrap.</summary>
        public string CurrentLevelScene { get; private set; } = string.Empty;

        /// <summary>True while an asynchronous scene load is in progress.</summary>
        public bool IsLoading { get; private set; }

        /// <summary>Raised when an accepted load starts, before the new scene becomes active.</summary>
        public event Action<string> LevelLoadStarted;

        /// <summary>Raised after the requested scene has finished loading and is active.</summary>
        public event Action<string> LevelLoaded;

        // Covers scenes without a bootstrap (Dev scenes) even if no script touched Instance during Awake.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureInstance()
        {
            if (_instance == null)
            {
                CreateInstance();
                return;
            }

            _instance.SetCurrentSceneIfEmpty();
        }

        private static GameBootstrap CreateInstance()
        {
            var host = new GameObject(nameof(GameBootstrap));
            return host.AddComponent<GameBootstrap>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                _isDuplicate = true;
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            SetCurrentSceneIfEmpty();
        }

        private void Start()
        {
            if (_isDuplicate || string.IsNullOrWhiteSpace(_initialLevelScene))
                return;

            LoadLevel(_initialLevelScene);
        }

        private void OnDestroy()
        {
            if (_instance != this)
                return;

            _instance = null;
            LevelLoadStarted = null;
            LevelLoaded = null;
        }

        /// <summary>
        /// Loads a scene in single mode. Build Settings scenes are accepted by name or path; in Editor Play Mode
        /// a scene asset path outside Build Settings (for example a Dev scene) is accepted too.
        /// The bootstrap survives the load. Returns false when another load is running, the name is empty or
        /// the scene is unavailable.
        /// </summary>
        public bool LoadLevel(string sceneName)
        {
            if (IsLoading)
            {
                Debug.LogWarning($"{nameof(GameBootstrap)}: cannot load '{sceneName}' while another scene is loading.", this);
                return false;
            }

            if (string.IsNullOrWhiteSpace(sceneName))
            {
                Debug.LogWarning($"{nameof(GameBootstrap)}: scene name is empty; load ignored.", this);
                return false;
            }

            string scenePath = sceneName.Trim();
            bool loadFromEditorAsset = false;
            if (!IsSceneInBuildSettings(scenePath))
            {
#if UNITY_EDITOR
                if (IsEditorSceneAsset(scenePath))
                {
                    loadFromEditorAsset = true;
                }
                else
#endif
                {
                    Debug.LogWarning($"{nameof(GameBootstrap)}: scene '{scenePath}' is not in Build Settings; load ignored.", this);
                    return false;
                }
            }

            string levelName = Path.GetFileNameWithoutExtension(scenePath);
            if (string.IsNullOrEmpty(levelName))
                levelName = scenePath;

            IsLoading = true;
            RaiseSafely(LevelLoadStarted, levelName);
            StartCoroutine(LoadLevelRoutine(levelName, scenePath, loadFromEditorAsset));
            return true;
        }

        /// <summary>
        /// Reloads the current level (for example, after the player dies). In Editor Play Mode this also works
        /// for a Dev scene outside Build Settings.
        /// </summary>
        public bool RestartLevel()
        {
            if (IsLoading)
            {
                Debug.LogWarning($"{nameof(GameBootstrap)}: cannot restart while another scene is loading.", this);
                return false;
            }

            if (string.IsNullOrEmpty(CurrentLevelScene))
            {
                Debug.LogWarning($"{nameof(GameBootstrap)}: no level is loaded; restart ignored.", this);
                return false;
            }

#if UNITY_EDITOR
            if (!IsSceneInBuildSettings(CurrentLevelScene)
                && !string.IsNullOrEmpty(_currentLevelPath)
                && IsEditorSceneAsset(_currentLevelPath))
            {
                return LoadLevel(_currentLevelPath);
            }
#endif
            return LoadLevel(CurrentLevelScene);
        }

        private IEnumerator LoadLevelRoutine(string requestedName, string scenePath, bool loadFromEditorAsset)
        {
            AsyncOperation operation;
            try
            {
                operation = StartSceneLoad(scenePath, loadFromEditorAsset);
            }
            catch (Exception exception)
            {
                IsLoading = false;
                Debug.LogException(exception, this);
                yield break;
            }

            if (operation == null)
            {
                IsLoading = false;
                Debug.LogWarning($"{nameof(GameBootstrap)}: Unity could not start loading '{scenePath}'.", this);
                yield break;
            }

            while (!operation.isDone)
                yield return null;

            Scene activeScene = SceneManager.GetActiveScene();
            string loadedSceneName = activeScene.name;
            CurrentLevelScene = string.IsNullOrEmpty(loadedSceneName) ? requestedName : loadedSceneName;
            string loadedScenePath = activeScene.path ?? string.Empty;
            if (string.IsNullOrEmpty(loadedScenePath) && loadFromEditorAsset)
                loadedScenePath = scenePath;
            _currentLevelPath = loadedScenePath;
            IsLoading = false;
            RaiseSafely(LevelLoaded, CurrentLevelScene);
        }

        private static AsyncOperation StartSceneLoad(string sceneName, bool loadFromEditorAsset)
        {
#if UNITY_EDITOR
            if (loadFromEditorAsset)
            {
                return EditorSceneManager.LoadSceneAsyncInPlayMode(
                    sceneName,
                    new LoadSceneParameters(LoadSceneMode.Single));
            }
#endif
            return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        }

        private void SetCurrentSceneIfEmpty()
        {
            if (!string.IsNullOrEmpty(CurrentLevelScene) && !string.IsNullOrEmpty(_currentLevelPath))
                return;

            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid() || !activeScene.isLoaded)
                return;

            if (string.IsNullOrEmpty(CurrentLevelScene))
                CurrentLevelScene = activeScene.name;
            if (string.IsNullOrEmpty(_currentLevelPath))
                _currentLevelPath = activeScene.path ?? string.Empty;
        }

        private static bool IsSceneInBuildSettings(string sceneName)
        {
            if (SceneUtility.GetBuildIndexByScenePath(sceneName) >= 0)
                return true;

            // Application.CanStreamedLevelBeLoaded returns false in Editor Play Mode, so match the scene name
            // against Build Settings directly. This works both in the Editor and in a player build.
            int sceneCount = SceneManager.sceneCountInBuildSettings;
            for (int i = 0; i < sceneCount; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                if (string.Equals(Path.GetFileNameWithoutExtension(path), sceneName, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

#if UNITY_EDITOR
        private static bool IsEditorSceneAsset(string path)
        {
            return path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)
                && AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null;
        }
#endif

        // One broken listener must not leave IsLoading stuck or prevent the level from loading.
        private static void RaiseSafely(Action<string> handlers, string sceneName)
        {
            if (handlers == null)
                return;

            foreach (Action<string> handler in handlers.GetInvocationList())
            {
                try
                {
                    handler(sceneName);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }
    }
}
