using PokerGame.Client.Core.Utils;
using PokerGame.Client.Networking;
using UnityEngine;

namespace PokerGame.Client.Core.Services
{
    /// <summary>
    /// Persistent root MonoBehaviour responsible for initializing main-thread marshalling,
    /// pumping NativeWebSocket's incoming message queue every frame, and closing the socket on exit.
    /// </summary>
    public class AppBootstrap : MonoBehaviour
    {
        public static AppBootstrap Instance { get; private set; }

        /// <summary>
        /// Ensures AppBootstrap and its companion persistent components exist in any starting scene.
        /// </summary>
        public static AppBootstrap EnsureExists()
        {
            if (Instance != null) return Instance;

            var existing = FindFirstObjectByType<AppBootstrap>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }

            var go = new GameObject("[AppBootstrap]");
            Instance = go.AddComponent<AppBootstrap>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (GetComponent<UnityMainThreadDispatcher>() == null)
            {
                gameObject.AddComponent<UnityMainThreadDispatcher>();
            }

            if (GetComponent<WebSocketClientApi>() == null)
            {
                gameObject.AddComponent<WebSocketClientApi>();
            }
        }

        private void Update()
        {
            PokerWebSocketClient.Instance?.DispatchMessageQueue();
        }

        private void OnApplicationQuit()
        {
            if (PokerWebSocketClient.Instance != null)
            {
                _ = PokerWebSocketClient.Instance.CloseAsync();
            }
        }
    }
}
