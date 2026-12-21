using TestGame.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestGame.Gameplay
{
    // The one place that restarts the level after death.
    internal static class LevelRestart
    {
        public static void Restart()
        {
            GameBootstrap bootstrap = GameBootstrap.Instance;
            // A load already running will replace this level anyway.
            if (bootstrap != null && (bootstrap.IsLoading || bootstrap.RestartLevel()))
                return;

            // Fallback if the bootstrap is missing or refuses.
            Debug.LogWarning("LevelRestart: GameBootstrap could not restart; reloading the active scene directly.");
            Scene active = SceneManager.GetActiveScene();
            if (active.buildIndex >= 0)
            {
                SceneManager.LoadScene(active.buildIndex);
                return;
            }

#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                active.path, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        }
    }
}
