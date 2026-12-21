using System;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using PokerGame.Client.Core.Models;
using PokerGame.Client.Core.Services;
using PokerGame.Client.Core.Utils;
using PokerGame.Client.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PokerGame.Client.View
{
    /// <summary>
    /// uGUI + TextMeshPro controller for LobbyScene (Play Now, Host Table, Join Table, and Logout).
    /// </summary>
    public class LobbyControllerUI : MonoBehaviour
    {
        [Header("Header")]
        [SerializeField] private TMP_Text playerInfoText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button reconnectButton;
        [SerializeField] private Button logoutButton;

        [Header("Play Now")]
        [SerializeField] private TMP_InputField playNowBuyInInput;
        [SerializeField] private TMP_InputField playNowBotCountInput;
        [SerializeField] private Button playNowButton;

        [Header("Host Table")]
        [SerializeField] private TMP_InputField hostBuyInInput;
        [SerializeField] private Button hostTableButton;

        [Header("Join Table")]
        [SerializeField] private TMP_InputField joinTableIdInput;
        [SerializeField] private TMP_InputField joinBuyInInput;
        [SerializeField] private Button joinTableButton;

        private bool _isBusy;

        private void Awake()
        {
            AppBootstrap.EnsureExists();

            if (playNowButton != null) playNowButton.onClick.AddListener(OnPlayNowClicked);
            if (hostTableButton != null) hostTableButton.onClick.AddListener(OnHostTableClicked);
            if (joinTableButton != null) joinTableButton.onClick.AddListener(OnJoinTableClicked);
            if (reconnectButton != null) reconnectButton.onClick.AddListener(OnReconnectClicked);
            if (logoutButton != null) logoutButton.onClick.AddListener(OnLogoutClicked);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<GameMessageDto>(OnGameMessage);
            EventBus.Subscribe<WebSocketErrorEvent>(OnWebSocketError);
            EventBus.Subscribe<WebSocketDisconnectedEvent>(OnWebSocketDisconnected);

            RefreshHeader();
            SetDefaultInputValues();
            UpdateConnectionStatus();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GameMessageDto>(OnGameMessage);
            EventBus.Unsubscribe<WebSocketErrorEvent>(OnWebSocketError);
            EventBus.Unsubscribe<WebSocketDisconnectedEvent>(OnWebSocketDisconnected);
        }

        private void OnDestroy()
        {
            if (playNowButton != null) playNowButton.onClick.RemoveListener(OnPlayNowClicked);
            if (hostTableButton != null) hostTableButton.onClick.RemoveListener(OnHostTableClicked);
            if (joinTableButton != null) joinTableButton.onClick.RemoveListener(OnJoinTableClicked);
            if (reconnectButton != null) reconnectButton.onClick.RemoveListener(OnReconnectClicked);
            if (logoutButton != null) logoutButton.onClick.RemoveListener(OnLogoutClicked);
        }

        private void RefreshHeader()
        {
            if (playerInfoText == null) return;

            if (!GameContext.IsAuthenticated)
            {
                playerInfoText.text = "Not Signed In";
                return;
            }

            playerInfoText.text = $"Player: {GameContext.Username}   |   Bankroll: ${GameContext.PlayerProfile.TotalBankroll:N0}";
        }

        private void SetDefaultInputValues()
        {
            if (playNowBuyInInput != null && string.IsNullOrWhiteSpace(playNowBuyInInput.text))
            {
                playNowBuyInInput.text = GameContext.DefaultBuyIn.ToString();
            }

            if (playNowBotCountInput != null && string.IsNullOrWhiteSpace(playNowBotCountInput.text))
            {
                playNowBotCountInput.text = "1";
            }

            if (hostBuyInInput != null && string.IsNullOrWhiteSpace(hostBuyInInput.text))
            {
                hostBuyInInput.text = GameContext.DefaultBuyIn.ToString();
            }

            if (joinBuyInInput != null && string.IsNullOrWhiteSpace(joinBuyInInput.text))
            {
                joinBuyInInput.text = GameContext.DefaultBuyIn.ToString();
            }
        }

        private void UpdateConnectionStatus()
        {
            bool connected = PokerWebSocketClient.Instance != null && PokerWebSocketClient.Instance.IsOpen;
            if (reconnectButton != null)
            {
                reconnectButton.gameObject.SetActive(!connected);
            }

            SetStatus(
                connected ? "Connected to Poker Server. Choose a table mode." : "WebSocket disconnected. Click Reconnect.",
                !connected);
        }

        private async void OnPlayNowClicked()
        {
            if (_isBusy) return;

            if (!TryParsePositiveInt(playNowBuyInInput, "Buy-In", out int buyIn)) return;
            if (!TryParseRangeInt(playNowBotCountInput, "Bots", 0, 5, out int botCount)) return;

            await ExecuteTableRequestAsync(
                "Creating table...",
                () => WebSocketClientApi.Instance.CreateTableAsync(buyIn, botCount));
        }

        private async void OnHostTableClicked()
        {
            if (_isBusy) return;

            if (!TryParsePositiveInt(hostBuyInInput, "Host Buy-In", out int buyIn)) return;

            await ExecuteTableRequestAsync(
                "Hosting new table...",
                () => WebSocketClientApi.Instance.CreateTableAsync(buyIn, 0));
        }

        private async void OnJoinTableClicked()
        {
            if (_isBusy) return;

            string tableCode = joinTableIdInput != null ? joinTableIdInput.text.Trim().ToUpperInvariant() : string.Empty;
            if (tableCode.Length != 6)
            {
                SetStatus("Enter a valid 6-character Table ID.", true);
                return;
            }

            if (!TryParsePositiveInt(joinBuyInInput, "Join Buy-In", out int buyIn)) return;

            await ExecuteTableRequestAsync(
                $"Joining table {tableCode}...",
                () => WebSocketClientApi.Instance.JoinTableAsync(tableCode, buyIn));
        }

        private async void OnReconnectClicked()
        {
            if (_isBusy) return;
            if (!GameContext.IsAuthenticated)
            {
                SceneNavigationService.LoadLogin();
                return;
            }

            SetBusy(true, "Reconnecting WebSocket...", false);
            try
            {
                string wsUri = PokerWebSocketClient.BuildServerUri(GameContext.JwtToken, GameContext.DefaultBuyIn);
                bool ok = await PokerWebSocketClient.ConnectAsync(wsUri);
                UpdateConnectionStatus();
                if (!ok)
                {
                    SetStatus("Reconnect failed. Check server or log in again.", true);
                }
            }
            catch (Exception ex)
            {
                SetStatus($"Reconnect failed: {ex.Message}", true);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async void OnLogoutClicked()
        {
            if (_isBusy) return;
            SetBusy(true, "Signing out...", false);
            try
            {
                if (PokerWebSocketClient.Instance != null)
                {
                    await PokerWebSocketClient.Instance.CloseAsync();
                }

                GameContext.ClearSession();
                SceneNavigationService.LoadLogin();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LobbyUI] Logout exception: {ex.Message}");
                SceneNavigationService.LoadLogin();
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async Task ExecuteTableRequestAsync(string statusMessage, Func<Task<bool>> sendOperation)
        {
            SetBusy(true, statusMessage, false);
            try
            {
                if (PokerWebSocketClient.Instance == null || !PokerWebSocketClient.Instance.IsOpen)
                {
                    if (!GameContext.IsAuthenticated)
                    {
                        SetStatus("Session expired. Returning to Login...", true);
                        SceneNavigationService.LoadLogin();
                        return;
                    }

                    string wsUri = PokerWebSocketClient.BuildServerUri(GameContext.JwtToken, GameContext.DefaultBuyIn);
                    bool reconnected = await PokerWebSocketClient.ConnectAsync(wsUri);
                    if (!reconnected)
                    {
                        SetStatus("Cannot reach WebSocket server (:8081).", true);
                        return;
                    }
                }

                bool sent = await sendOperation();
                if (!sent)
                {
                    // Detailed error is already published by WebSocketClientApi via WebSocketErrorEvent.
                    SetBusy(false);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LobbyUI] Table action failed: {ex}");
                SetStatus($"Error: {ex.Message}", true);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void OnGameMessage(GameMessageDto message)
        {
            if (message == null) return;

            if (message.Type == "ERROR")
            {
                string errorMsg = message.Payload?.Type == JTokenType.String
                    ? message.Payload.Value<string>()
                    : message.Payload?["message"]?.Value<string>() ?? "Table request failed.";
                SetBusy(false, errorMsg, true);
            }
        }

        private void OnWebSocketError(WebSocketErrorEvent errorEvent)
        {
            if (errorEvent == null) return;
            SetBusy(false, errorEvent.Message, true);
        }

        private void OnWebSocketDisconnected(WebSocketDisconnectedEvent disconnectedEvent)
        {
            SetBusy(false);
            UpdateConnectionStatus();
        }

        private bool TryParsePositiveInt(TMP_InputField input, string fieldName, out int value)
        {
            string raw = input != null ? input.text.Trim() : string.Empty;
            if (!int.TryParse(raw, out value) || value <= 0)
            {
                SetStatus($"{fieldName} must be a positive integer.", true);
                return false;
            }
            return true;
        }

        private bool TryParseRangeInt(TMP_InputField input, string fieldName, int min, int max, out int value)
        {
            string raw = input != null ? input.text.Trim() : string.Empty;
            if (!int.TryParse(raw, out value) || value < min || value > max)
            {
                SetStatus($"{fieldName} must be between {min} and {max}.", true);
                return false;
            }
            return true;
        }

        private void SetBusy(bool busy, string message = null, bool isError = false)
        {
            _isBusy = busy;
            if (playNowButton != null) playNowButton.interactable = !busy;
            if (hostTableButton != null) hostTableButton.interactable = !busy;
            if (joinTableButton != null) joinTableButton.interactable = !busy;
            if (reconnectButton != null) reconnectButton.interactable = !busy;

            if (message != null)
            {
                SetStatus(message, isError);
            }
        }

        private void SetStatus(string message, bool isError)
        {
            if (statusText == null) return;
            statusText.text = message;
            statusText.color = isError ? new Color(1f, 0.42f, 0.42f) : new Color(0.86f, 0.92f, 0.98f);
        }
    }
}
