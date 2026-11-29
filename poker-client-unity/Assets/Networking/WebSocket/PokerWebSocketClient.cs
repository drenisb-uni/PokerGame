using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using NativeWebSocket;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using PokerGame.Client.Utils;
using Core.Models;
using Core.Services;

namespace Networking.WebSocket
{
    public class PokerWebSocketClient
    {
        public static PokerWebSocketClient Instance { get; private set; }
        private static string _activeUri;
        private NativeWebSocket.WebSocket _webSocket;

        public bool IsOpen => _webSocket != null && _webSocket.State == WebSocketState.Open;

        public static async Task<bool> ConnectAsync(string uriString)
        {
            try
            {
                if (Instance != null && Instance.IsOpen)
                {
                    if (uriString == _activeUri) return true;
                    await Instance.CloseAsync();
                }

                Instance = new PokerWebSocketClient();
                _activeUri = uriString;
                return await Instance.InitWebSocketAsync(uriString);
            }
            catch (Exception e)
            {
                Debug.LogError($"[WebSocket] Connection interrupted: {e.Message}");
                return false;
            }
        }

        private async Task<bool> InitWebSocketAsync(string uriString)
        {
            _webSocket = new NativeWebSocket.WebSocket(uriString);

            _webSocket.OnOpen += () => Debug.Log("[WebSocket] ✅ Connection complete!");
            _webSocket.OnError += (e) => Debug.LogError($"[WebSocket] ❌ Error: {e}");
            _webSocket.OnClose += (e) => Debug.Log($"[WebSocket] 🔌 Disconnected. Code: {e}");

            _webSocket.OnMessage += (bytes) =>
            {
                string message = Encoding.UTF8.GetString(bytes);
                OnMessageReceived(message);
            };

            await _webSocket.Connect();
            return IsOpen;
        }

        private void OnMessageReceived(string message)
        {
            Debug.Log($"[CLIENT NETWORK TRACER] Server says: {message}");

            try
            {
                GameMessageDto envelope = JsonConvert.DeserializeObject<GameMessageDto>(message);
                if (envelope == null) return;

                string actionType = envelope.Type;
                object rawPayload = envelope.Payload;

                EventBus.Publish(envelope);

                if (actionType == "TABLE_CREATED" || actionType == "TABLE_JOINED")
                {
                    JObject payloadNode = JObject.FromObject(rawPayload);
                    if (payloadNode != null && payloadNode.ContainsKey("tableId"))
                    {
                        string inviteCode = payloadNode["tableId"].Value<string>();
                        GameContext.CurrentTableId = inviteCode;

                        UnityMainThreadDispatcher.Enqueue(() =>
                        {
                            Debug.Log("[WebSocket] Room confirmed. Swapping UI to GameTable scene.");
                            SceneNavigationService.LoadScene("GameTable");
                        });
                    }
                }

                if (actionType == "TABLE_SNAPSHOT")
                {
                    if (rawPayload is JObject jObj)
                    {
                        var snapshotData = jObj.ToObject<Dictionary<string, object>>();
                        GameContext.LastTableSnapshot = snapshotData;

                        if (string.IsNullOrEmpty(GameContext.CurrentTableId) && jObj.ContainsKey("tableId"))
                        {
                            GameContext.CurrentTableId = jObj["tableId"].Value<string>();
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[WebSocket] ❌ Failed to process message: {e.Message}");
            }
        }

        public async Task SendPayloadAsync(object payload)
        {
            if (!IsOpen)
            {
                Debug.LogError("[WebSocket] Cannot send payload. Socket is closed.");
                return;
            }

            try
            {
                string json = JsonConvert.SerializeObject(payload);
                await _webSocket.SendText(json);
                Debug.Log($"[WebSocket] 📤 Sent: {json}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[WebSocket] Failed to serialize outgoing payload: {e.Message}");
            }
        }

        public async Task CloseAsync()
        {
            if (_webSocket != null)
            {
                await _webSocket.Close();
                _webSocket = null;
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