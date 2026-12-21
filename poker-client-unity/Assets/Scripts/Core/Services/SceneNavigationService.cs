using PokerGame.Client.Core.Utils;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PokerGame.Client.Core.Services
{
    /// <summary>
    /// Thread-safe scene loader ensuring all SceneManager transitions execute on Unity's main thread.
    /// </summary>
    public static class SceneNavigationService
    {
        public const string LoginSceneName = "LoginScene";
        public const string LobbySceneName = "LobbyScene";
        public const string GameTableSceneName = "GameTableScene";

        private static string _pendingScene;

        public static void LoadLogin() => LoadScene(LoginSceneName);
        public static void LoadLobby() => LoadScene(LobbySceneName);
        public static void LoadGameTable() => LoadScene(GameTableSceneName);

        public static void LoadScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                Debug.LogError("[SceneNavigation] Cannot load null or empty scene name.");
                return;
            }

            UnityMainThreadDispatcher.RunOnMainThread(() => LoadOnMainThread(sceneName));
        }

        private static void LoadOnMainThread(string sceneName)
        {
            var active = SceneManager.GetActiveScene();
            if (active.IsValid() && active.name == sceneName)
            {
                _pendingScene = null;
                return;
            }

            if (_pendingScene == sceneName)
            {
                return;
            }

            _pendingScene = sceneName;
            Debug.Log($"[SceneNavigation] Loading scene '{sceneName}'...");
            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
            _pendingScene = null;
        }
    }
}
