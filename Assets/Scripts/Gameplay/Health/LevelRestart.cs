using UnityEngine.SceneManagement;

namespace TestGame.Gameplay
{
    // The one place that restarts the level, so switching to the C-02 bootstrap later touches only this file.
    internal static class LevelRestart
    {
        public static void Restart()
        {
            Scene active = SceneManager.GetActiveScene();
            if (active.buildIndex >= 0)
            {
                SceneManager.LoadScene(active.buildIndex);
                return;
            }

#if UNITY_EDITOR
            // Dev scenes are not in the build list; the editor can still reload them by path.
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                active.path, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        }
    }
}
