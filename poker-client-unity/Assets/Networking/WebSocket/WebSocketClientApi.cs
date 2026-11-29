using System;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using PokerGame.Client.Utils;
using UnityEngine;

namespace Networking.WebSocket
{
    public class WebSocketClientApi : MonoBehaviour , IPublicActionAPI
    {
        public static WebSocketClientApi Instance { get; private set; }

        // Events for UI Controllers to subscribe to
        public static event Action<JObject> OnTableSnapshotReceived;
        public static event Action<string, int> OnPlayerTurnReceived;
        public static event Action<string> OnErrorReceived;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        #region Public Gameplay API
        
        public async Task FoldAsync()
        {
            await SendActionAsync("FOLD", 0);
        }
        
        public async Task CallAsync(int amountToCall)
        {
            if (amountToCall < 0)
            {
                Debug.LogWarning("[Client API] Cannot call a negative amount.");
                return;
            }

            await SendActionAsync("CALL", amountToCall);
        }
        
        public async Task RaiseAsync(int raiseAmount)
        {
            if (raiseAmount <= 0)
            {
                Debug.LogWarning("[Client API] Raise amount must be greater than zero.");
                return;
            }

            await SendActionAsync("RAISE", raiseAmount);
        }
        
        public async Task RefreshTableAsync()
        {
            await SendActionAsync("REFRESH_TABLE", 0);
        }

        #endregion

        #region Network Transport & Parsing

        // Central helper to serialize and transmit action frames asynchronously.
        private async Task SendActionAsync(string actionType, int amount)
        {
            try
            {
                if (PokerWebSocketClient.Instance == null || !PokerWebSocketClient.Instance.IsOpen)
                {
                    Debug.LogError("[Client API] Cannot send action: WebSocket is disconnected.");
                    return;
                }

                var payload = new OutboundActionPayload
                {
                    action = actionType,
                    amount = amount,
                    tableId = GameContext.CurrentTableId
                };

                string jsonMessage = JsonUtility.ToJson(payload);
                await PokerWebSocketClient.Instance.SendPayloadAsync(jsonMessage);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Client API] Exception sending '{actionType}': {ex.Message}");
            }
        }
        
        public void HandleIncomingMessage(string rawJson)
        {
            try
            {
                JObject message = JObject.Parse(rawJson);
                string messageType = message["type"]?.Value<string>();
                JObject payloadNode = message["payload"] as JObject;

                if (payloadNode == null) return;

                // Safely dispatch events to Unity Main Thread
                UnityMainThreadDispatcher.Enqueue(() =>
                {
                    switch (messageType)
                    {
                        case "TABLE_SNAPSHOT":
                        case "TARGETED_SNAPSHOT":
                            OnTableSnapshotReceived?.Invoke(payloadNode);
                            break;

                        case "PLAYER_TURN":
                            string turnUser = payloadNode["username"]?.Value<string>();
                            int amountToCall = payloadNode["amountToCall"]?.Value<int>() ?? 0;
                            OnPlayerTurnReceived?.Invoke(turnUser, amountToCall);
                            break;

                        case "ERROR":
                            string errorMsg = payloadNode["message"]?.Value<string>();
                            OnErrorReceived?.Invoke(errorMsg);
                            break;
                    }
                });
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Client API] Failed to parse inbound JSON: {ex.Message}");
            }
        }

        #endregion



        // Might find other solution aver! 
        public void Fold(string username)
        {
            FoldAsync();
        }

        public void Call(string username)
        {
            throw new NotImplementedException();
        }

        public void Raise(string username, int amount)
        {
            throw new NotImplementedException();
        }

        public void JoinTable(string playerId, int buyIn)
        {
            throw new NotImplementedException();
        }

        public void LeaveTable(string playerId)
        {
            throw new NotImplementedException();
        }

        public void DisconnectPlayer(string playerId)
        {
            throw new NotImplementedException();
        }

        public void AddBot()
        {
            throw new NotImplementedException();
        }

        public void RefreshSnapshot(string playerId)
        {
            throw new NotImplementedException();
        }

        public void StartHand()
        {
            throw new NotImplementedException();
        }
    }
}