using System;
using System.Threading.Tasks;
using PokerGame.Client.Core.Models;
using PokerGame.Client.Core.Services;
using PokerGame.Client.Core.Utils;
using UnityEngine;

namespace PokerGame.Client.Networking
{
    /// <summary>
    /// Hardened async Task facade over PokerWebSocketClient.
    /// Enforces local input guardrails and relies strictly on session-derived server identity.
    /// </summary>
    public class WebSocketClientApi : MonoBehaviour
    {
        public static WebSocketClientApi Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        public async Task<bool> CreateTableAsync(int buyIn, int botCount = 0)
        {
            if (!ValidateAuthenticatedSession(out string authError))
            {
                PublishValidationError(authError);
                return false;
            }

            if (!ValidateBuyIn(buyIn, out string buyInError))
            {
                PublishValidationError(buyInError);
                return false;
            }

            if (botCount < 0 || botCount > 5)
            {
                PublishValidationError("Bot count must be between 0 and 5.");
                return false;
            }

            var payload = new OutboundActionPayload
            {
                Action = "CREATE_TABLE",
                Amount = 0,
                BuyIn = buyIn,
                BotCount = botCount
            };

            return await SendValidatedAsync(payload);
        }

        public async Task<bool> JoinTableAsync(string tableId, int buyIn = GameContext.DefaultBuyIn)
        {
            if (!ValidateAuthenticatedSession(out string authError))
            {
                PublishValidationError(authError);
                return false;
            }

            string normalizedId = tableId?.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(normalizedId) || normalizedId.Length != 6)
            {
                PublishValidationError("Table ID must be exactly 6 characters.");
                return false;
            }

            if (!ValidateBuyIn(buyIn, out string buyInError))
            {
                PublishValidationError(buyInError);
                return false;
            }

            var payload = new OutboundActionPayload
            {
                Action = "JOIN_TABLE",
                Amount = 0,
                TableId = normalizedId,
                BuyIn = buyIn
            };

            return await SendValidatedAsync(payload);
        }

        public Task<bool> FoldAsync()
        {
            return SendTableActionAsync("FOLD", 0);
        }

        public Task<bool> CallAsync()
        {
            return SendTableActionAsync("CALL", 0);
        }

        /// <summary>
        /// Submits a RAISE command. Per BettingPot.handleRaise, amount is the player's total round bet target (> 0).
        /// </summary>
        public Task<bool> RaiseAsync(int raiseToTarget)
        {
            if (raiseToTarget <= 0)
            {
                PublishValidationError("Raise amount must be a positive integer.");
                return Task.FromResult(false);
            }

            return SendTableActionAsync("RAISE", raiseToTarget);
        }

        public Task<bool> StartHandAsync()
        {
            return SendTableActionAsync("START_HAND", 0);
        }

        public Task<bool> AddBotAsync()
        {
            return SendTableActionAsync("ADD_BOT", 0);
        }

        public async Task<bool> LeaveTableAsync()
        {
            bool sent = await SendTableActionAsync("LEAVE_TABLE", 0);
            GameContext.ClearCurrentTable();
            SceneNavigationService.LoadLobby();
            return sent;
        }

        private async Task<bool> SendTableActionAsync(string action, int amount)
        {
            if (!ValidateAuthenticatedSession(out string authError))
            {
                PublishValidationError(authError);
                return false;
            }

            if (string.IsNullOrWhiteSpace(GameContext.CurrentTableId))
            {
                PublishValidationError("You are not currently seated at a table.");
                return false;
            }

            var payload = new OutboundActionPayload
            {
                Action = action,
                Amount = amount
            };

            return await SendValidatedAsync(payload);
        }

        private static async Task<bool> SendValidatedAsync(OutboundActionPayload payload)
        {
            var client = PokerWebSocketClient.Instance;
            if (client == null || !client.IsOpen)
            {
                PublishValidationError("WebSocket is not connected to the poker server.");
                return false;
            }

            bool sent = await client.SendPayloadAsync(payload);
            if (!sent)
            {
                PublishValidationError($"Failed to transmit '{payload.Action}' over WebSocket.");
            }

            return sent;
        }

        private static bool ValidateAuthenticatedSession(out string error)
        {
            if (!GameContext.IsAuthenticated)
            {
                error = "Your session is not authenticated. Please log in again.";
                return false;
            }

            error = null;
            return true;
        }

        private static bool ValidateBuyIn(int buyIn, out string error)
        {
            if (buyIn <= 0)
            {
                error = "Buy-in must be greater than $0.";
                return false;
            }

            int bankroll = GameContext.PlayerProfile?.TotalBankroll ?? 0;
            if (buyIn > bankroll)
            {
                error = $"Insufficient bankroll (${bankroll:N0}) for ${buyIn:N0} buy-in.";
                return false;
            }

            error = null;
            return true;
        }

        private static void PublishValidationError(string message)
        {
            Debug.LogWarning($"[WebSocketClientApi] {message}");
            UnityMainThreadDispatcher.RunOnMainThread(() =>
                EventBus.Publish(new WebSocketErrorEvent(message)));
        }
    }
}
