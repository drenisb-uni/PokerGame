using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NativeWebSocket;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PokerGame.Client.Core.Models;
using PokerGame.Client.Core.Services;
using PokerGame.Client.Core.Utils;
using UnityEngine;

namespace PokerGame.Client.Networking
{
    /// <summary>
    /// NativeWebSocket transport wrapper.
    /// Fires NativeWebSocket.Connect() in a background receive loop and awaits a TaskCompletionSource
    /// for the initial Open/Error/Close handshake instead of blocking on Connect().
    /// </summary>
    public class PokerWebSocketClient
    {
        public static PokerWebSocketClient Instance { get; private set; }

        private static readonly SemaphoreSlim ConnectionLock = new SemaphoreSlim(1, 1);

        private WebSocket _webSocket;
        private string _activeUri;
        private volatile bool _isOpen;
        private bool _intentionalClose;

        public bool IsOpen => _webSocket != null && _isOpen;

        public static string BuildServerUri(string jwtToken, int buyIn = GameContext.DefaultBuyIn, string wsBaseUrl = "ws://localhost:8081")
        {
            string trimmedBase = string.IsNullOrWhiteSpace(wsBaseUrl) ? "ws://localhost:8081" : wsBaseUrl.TrimEnd('/');
            string encodedToken = Uri.EscapeDataString(jwtToken ?? string.Empty);
            int sanitizedBuyIn = Math.Max(1, buyIn);
            return $"{trimmedBase}/?token={encodedToken}&buyIn={sanitizedBuyIn}";
        }

        public static async Task<bool> ConnectAsync(string uriString, int timeoutMs = 8000)
        {
            if (string.IsNullOrWhiteSpace(uriString))
            {
                Debug.LogError("[WebSocket] Cannot connect with empty URI.");
                return false;
            }

            await ConnectionLock.WaitAsync();
            try
            {
                if (Instance != null && Instance.IsOpen)
                {
                    if (string.Equals(Instance._activeUri, uriString, StringComparison.Ordinal))
                    {
                        return true;
                    }

                    await Instance.CloseAsync();
                }

                var client = new PokerWebSocketClient();
                Instance = client;
                client._activeUri = uriString;

                bool connected = await client.InitAndAwaitHandshakeAsync(uriString, timeoutMs);
                if (!connected && ReferenceEquals(Instance, client))
                {
                    await client.CloseAsync();
                    Instance = null;
                }

                return connected;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[WebSocket] Connection error: {ex.Message}");
                return false;
            }
            finally
            {
                ConnectionLock.Release();
            }
        }

        private async Task<bool> InitAndAwaitHandshakeAsync(string uriString, int timeoutMs)
        {
            _intentionalClose = false;
            _isOpen = false;
            _webSocket = new WebSocket(uriString);

            var handshakeTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            _webSocket.OnOpen += () =>
            {
                _isOpen = true;
                Debug.Log("[WebSocket] Handshake completed.");
                handshakeTcs.TrySetResult(true);
            };

            _webSocket.OnError += errorMsg =>
            {
                _isOpen = false;
                Debug.LogError($"[WebSocket] Transport error: {errorMsg}");
                handshakeTcs.TrySetResult(false);

                UnityMainThreadDispatcher.RunOnMainThread(() =>
                    EventBus.Publish(new WebSocketErrorEvent(errorMsg)));
            };

            _webSocket.OnClose += closeCode =>
            {
                bool wasExpected = _intentionalClose;
                _isOpen = false;
                handshakeTcs.TrySetResult(false);
                Debug.Log($"[WebSocket] Closed with code {(int)closeCode} ({closeCode}).");

                if (!wasExpected)
                {
                    GameContext.ClearCurrentTable();
                    UnityMainThreadDispatcher.RunOnMainThread(() =>
                        EventBus.Publish(new WebSocketDisconnectedEvent((int)closeCode, closeCode.ToString())));
                }
            };

            _webSocket.OnMessage += bytes =>
            {
                string rawJson = Encoding.UTF8.GetString(bytes);
                OnMessageReceived(rawJson);
            };

            // Connect() runs the full Receive() loop until close, so never await it directly for handshake.
            _ = RunConnectLoopAsync(_webSocket, handshakeTcs);

            Task completed = await Task.WhenAny(handshakeTcs.Task, Task.Delay(timeoutMs));
            if (completed != handshakeTcs.Task)
            {
                Debug.LogError($"[WebSocket] Handshake timed out after {timeoutMs}ms.");
                return false;
            }

            return await handshakeTcs.Task && _isOpen;
        }

        private static async Task RunConnectLoopAsync(WebSocket socket, TaskCompletionSource<bool> handshakeTcs)
        {
            try
            {
                await socket.Connect();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[WebSocket] Receive loop terminated with exception: {ex.Message}");
                handshakeTcs.TrySetResult(false);
            }
        }

        private void OnMessageReceived(string rawJson)
        {
            Debug.Log($"[WebSocket <- Server] {rawJson}");

            try
            {
                GameMessageDto envelope = JsonConvert.DeserializeObject<GameMessageDto>(rawJson);
                if (envelope == null || string.IsNullOrWhiteSpace(envelope.Type))
                {
                    return;
                }

                string messageType = envelope.Type;
                JToken payload = envelope.Payload;

                if (messageType == "TABLE_SNAPSHOT" || messageType == "TARGETED_SNAPSHOT")
                {
                    if (payload is JObject snapshotObj)
                    {
                        var snapshot = snapshotObj.ToObject<TableSnapshotPayload>();
                        GameContext.CacheTableSnapshot(snapshot);
                    }
                }
                else if (messageType == "TABLE_CREATED" || messageType == "TABLE_JOINED")
                {
                    string tableId = payload?["tableId"]?.Value<string>();
                    if (!string.IsNullOrWhiteSpace(tableId))
                    {
                        GameContext.CurrentTableId = tableId.Trim().ToUpperInvariant();
                        SceneNavigationService.LoadGameTable();
                    }
                }

                UnityMainThreadDispatcher.RunOnMainThread(() => EventBus.Publish(envelope));
            }
            catch (Exception ex)
            {
                Debug.LogError($"[WebSocket] Failed to process inbound message: {ex.Message}");
            }
        }

        public async Task<bool> SendPayloadAsync(object payload)
        {
            if (!IsOpen)
            {
                Debug.LogWarning("[WebSocket] Cannot send payload while socket is closed.");
                return false;
            }

            try
            {
                string json = JsonConvert.SerializeObject(payload, Formatting.None);
                await _webSocket.SendText(json);
                Debug.Log($"[WebSocket -> Server] {json}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[WebSocket] Failed to serialize/send payload: {ex.Message}");
                return false;
            }
        }

        public async Task CloseAsync()
        {
            _intentionalClose = true;
            _isOpen = false;

            WebSocket socketToClose = _webSocket;
            _webSocket = null;
            _activeUri = null;

            if (socketToClose != null)
            {
                try
                {
                    await socketToClose.Close();
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[WebSocket] Exception while closing socket: {ex.Message}");
                }
            }

            if (ReferenceEquals(Instance, this))
            {
                Instance = null;
            }
        }

        public void DispatchMessageQueue()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            _webSocket?.DispatchMessageQueue();
#endif
        }
    }
}
