using System;
using System.Collections.Generic;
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
    /// uGUI + TextMeshPro controller for GameTableScene.
    /// Renders 6 physical seats, pot/phase header, 5 community cards, action feed,
    /// Fold/Call/Raise slider controls, and StartHand/AddBot/LeaveTable buttons.
    /// </summary>
    public class GameTableControllerUI : MonoBehaviour, IGameTableView
    {
        private static readonly Color CommunityCardEmptyBg = new Color(0.08f, 0.14f, 0.11f, 0.55f);
        private static readonly Color CommunityCardFaceBg = new Color(0.13f, 0.17f, 0.22f, 1f);
        private const int MaxFeedLines = 35;

        [Header("Table Header & Status")]
        [SerializeField] private TMP_Text tableIdText;
        [SerializeField] private TMP_Text gameStateText;
        [SerializeField] private TMP_Text potText;
        [SerializeField] private TMP_Text myChipsText;
        [SerializeField] private TMP_Text statusBannerText;

        [Header("Community Cards (5 Slots)")]
        [SerializeField] private Image[] communityCardBackgrounds = new Image[5];
        [SerializeField] private TMP_Text[] communityCardTexts = new TMP_Text[5];

        [Header("6 Player Seats")]
        [SerializeField] private PlayerSeatUI[] seats = new PlayerSeatUI[6];

        [Header("Action Feed")]
        [SerializeField] private TMP_Text actionFeedText;
        [SerializeField] private ScrollRect actionFeedScrollRect;

        [Header("Turn Action Controls")]
        [SerializeField] private Button foldButton;
        [SerializeField] private Button callButton;
        [SerializeField] private TMP_Text callButtonText;
        [SerializeField] private Button raiseButton;
        [SerializeField] private TMP_Text raiseButtonText;
        [SerializeField] private Slider raiseSlider;
        [SerializeField] private TMP_InputField raiseAmountInput;

        [Header("Table Admin Controls")]
        [SerializeField] private Button startHandButton;
        [SerializeField] private Button addBotButton;
        [SerializeField] private Button leaveTableButton;

        private readonly Dictionary<string, PlayerSeatUI> _seatsByUsername = new Dictionary<string, PlayerSeatUI>(StringComparer.Ordinal);
        private readonly List<string> _feedLines = new List<string>();
        private TableNetworkMessageHandler _networkHandler;
        private int _communityCount;
        private bool _syncingRaiseInput;
        private bool _isRequestInFlight;

        private void Awake()
        {
            AppBootstrap.EnsureExists();

            if (foldButton != null) foldButton.onClick.AddListener(OnFoldClicked);
            if (callButton != null) callButton.onClick.AddListener(OnCallClicked);
            if (raiseButton != null) raiseButton.onClick.AddListener(OnRaiseClicked);
            if (startHandButton != null) startHandButton.onClick.AddListener(OnStartHandClicked);
            if (addBotButton != null) addBotButton.onClick.AddListener(OnAddBotClicked);
            if (leaveTableButton != null) leaveTableButton.onClick.AddListener(OnLeaveTableClicked);

            if (raiseSlider != null)
            {
                raiseSlider.wholeNumbers = true;
                raiseSlider.onValueChanged.AddListener(OnRaiseSliderChanged);
            }

            if (raiseAmountInput != null)
            {
                raiseAmountInput.onEndEdit.AddListener(OnRaiseInputEdited);
            }

            InitializeEmptyTable();
        }

        private void OnEnable()
        {
            if (_networkHandler == null)
            {
                _networkHandler = new TableNetworkMessageHandler(this);
            }
        }

        private void OnDisable()
        {
            _networkHandler?.Dispose();
            _networkHandler = null;
        }

        private void OnDestroy()
        {
            _networkHandler?.Dispose();
            _networkHandler = null;

            if (foldButton != null) foldButton.onClick.RemoveListener(OnFoldClicked);
            if (callButton != null) callButton.onClick.RemoveListener(OnCallClicked);
            if (raiseButton != null) raiseButton.onClick.RemoveListener(OnRaiseClicked);
            if (startHandButton != null) startHandButton.onClick.RemoveListener(OnStartHandClicked);
            if (addBotButton != null) addBotButton.onClick.RemoveListener(OnAddBotClicked);
            if (leaveTableButton != null) leaveTableButton.onClick.RemoveListener(OnLeaveTableClicked);
            if (raiseSlider != null) raiseSlider.onValueChanged.RemoveListener(OnRaiseSliderChanged);
            if (raiseAmountInput != null) raiseAmountInput.onEndEdit.RemoveListener(OnRaiseInputEdited);
        }

        private void InitializeEmptyTable()
        {
            for (int i = 0; i < seats.Length; i++)
            {
                if (seats[i] != null) seats[i].SetEmpty(i);
            }

            ClearCommunityCards();
            SetTurnControls(false, 0, 0, 0, 20);
            SetTableHeader(GameContext.CurrentTableId, GameStateConstants.WaitingForPlayers, 0, 0, 10, 20);
            SetGameStatus("Waiting for players...");
        }

        #region IGameTableView Implementation

        public void SetTableHeader(string tableId, string gameState, int potSize, int myChips, int smallBlind, int bigBlind)
        {
            if (tableIdText != null)
            {
                tableIdText.text = string.IsNullOrWhiteSpace(tableId) ? "Table: -" : $"Table: {tableId}";
            }

            if (gameStateText != null)
            {
                string readable = string.IsNullOrWhiteSpace(gameState) ? "WAITING" : gameState.Replace('_', ' ');
                gameStateText.text = $"{readable}   (Blinds ${smallBlind}/${bigBlind})";
            }

            if (potText != null) potText.text = $"Pot: ${potSize:N0}";
            if (myChipsText != null) myChipsText.text = $"Your Chips: ${myChips:N0}";
        }

        public void RenderSeats(IReadOnlyList<HandParticipantDto> snapshotSeats, string activeTurnUsername, ISet<string> foldedPlayers)
        {
            _seatsByUsername.Clear();

            for (int i = 0; i < seats.Length; i++)
            {
                if (seats[i] != null) seats[i].SetEmpty(i);
            }

            if (snapshotSeats == null) return;

            string localUsername = GameContext.Username;
            for (int i = 0; i < snapshotSeats.Count; i++)
            {
                var dto = snapshotSeats[i];
                if (dto == null || string.IsNullOrWhiteSpace(dto.PlayerUsername)) continue;

                int seatIdx = dto.SeatIndex >= 0 && dto.SeatIndex < seats.Length ? dto.SeatIndex : i;
                if (seatIdx < 0 || seatIdx >= seats.Length || seats[seatIdx] == null) continue;

                bool isMe = string.Equals(dto.PlayerUsername, localUsername, StringComparison.Ordinal);
                bool isTurn = !string.IsNullOrEmpty(activeTurnUsername) &&
                              string.Equals(dto.PlayerUsername, activeTurnUsername, StringComparison.Ordinal);
                bool isFolded = dto.HasFolded || (foldedPlayers != null && foldedPlayers.Contains(dto.PlayerUsername));

                seats[seatIdx].SetOccupied(dto, isMe, isTurn, isFolded);
                _seatsByUsername[dto.PlayerUsername] = seats[seatIdx];
            }
        }

        public void UpdateSeatHoleCards(string username, string cardsToken)
        {
            if (string.IsNullOrEmpty(username)) return;
            if (_seatsByUsername.TryGetValue(username, out var seat) && seat != null)
            {
                seat.UpdateHoleCards(cardsToken);
            }
        }

        public void UpdateSeatChips(string username, int newChips)
        {
            if (string.IsNullOrEmpty(username)) return;
            if (_seatsByUsername.TryGetValue(username, out var seat) && seat != null)
            {
                seat.UpdateChips(newChips, 0);
            }

            if (string.Equals(username, GameContext.Username, StringComparison.Ordinal) && myChipsText != null)
            {
                myChipsText.text = $"Your Chips: ${newChips:N0}";
            }
        }

        public void UpdateSeatAction(string username, string actionText, bool folded)
        {
            if (string.IsNullOrEmpty(username)) return;
            if (_seatsByUsername.TryGetValue(username, out var seat) && seat != null)
            {
                seat.SetAction(actionText, folded);
            }
        }

        public void SetPotSize(int potSize)
        {
            if (potText != null) potText.text = $"Pot: ${potSize:N0}";
        }

        public void SetCommunityCards(IReadOnlyList<CardDto> cards)
        {
            ClearCommunityCards();
            AppendCommunityCards(cards);
        }

        public void AppendCommunityCards(IReadOnlyList<CardDto> newCards)
        {
            if (newCards == null) return;

            for (int i = 0; i < newCards.Count; i++)
            {
                if (_communityCount >= communityCardTexts.Length) break;

                if (communityCardBackgrounds[_communityCount] != null)
                {
                    communityCardBackgrounds[_communityCount].color = CommunityCardFaceBg;
                }

                if (communityCardTexts[_communityCount] != null)
                {
                    communityCardTexts[_communityCount].text = CardParser.FormatRichCardLabel(newCards[i]);
                }

                _communityCount++;
            }
        }

        public void ClearCommunityCards()
        {
            _communityCount = 0;
            for (int i = 0; i < communityCardTexts.Length; i++)
            {
                if (communityCardBackgrounds != null && i < communityCardBackgrounds.Length && communityCardBackgrounds[i] != null)
                {
                    communityCardBackgrounds[i].color = CommunityCardEmptyBg;
                }

                if (communityCardTexts[i] != null)
                {
                    communityCardTexts[i].text = string.Empty;
                }
            }
        }

        public void SetActiveTurnSeat(string activeTurnUsername)
        {
            for (int i = 0; i < seats.Length; i++)
            {
                if (seats[i] == null) continue;
                bool isTurn = !string.IsNullOrEmpty(activeTurnUsername) &&
                              string.Equals(seats[i].CurrentUsername, activeTurnUsername, StringComparison.Ordinal);
                seats[i].SetTurnHighlight(isTurn);
            }
        }

        public void SetTurnControls(bool isMyTurn, int amountToCall, int myChips, int myRoundBet, int bigBlind)
        {
            if (foldButton != null) foldButton.interactable = isMyTurn;
            if (callButton != null) callButton.interactable = isMyTurn;

            if (callButtonText != null)
            {
                callButtonText.text = isMyTurn
                    ? (amountToCall > 0 ? $"Call ${amountToCall:N0}" : "Check")
                    : "Call";
            }

            int maxRaiseTo = Mathf.Max(1, myChips + myRoundBet);
            int minRaiseTo = Mathf.Min(maxRaiseTo, Mathf.Max(1, myRoundBet + Mathf.Max(0, amountToCall) + Mathf.Max(1, bigBlind)));
            bool canRaise = isMyTurn && myChips > Mathf.Max(0, amountToCall);

            if (raiseButton != null) raiseButton.interactable = canRaise;
            if (raiseSlider != null)
            {
                raiseSlider.interactable = canRaise;
                raiseSlider.minValue = minRaiseTo;
                raiseSlider.maxValue = maxRaiseTo;
                raiseSlider.SetValueWithoutNotify(minRaiseTo);
            }

            if (raiseAmountInput != null)
            {
                raiseAmountInput.interactable = canRaise;
            }

            SyncRaiseDisplays(minRaiseTo);
        }

        public void SetAdminControlsEnabled(bool enabled)
        {
            if (startHandButton != null) startHandButton.interactable = enabled;
            if (addBotButton != null) addBotButton.interactable = enabled;
        }

        public void SetGameStatus(string statusText)
        {
            if (statusBannerText != null)
            {
                statusBannerText.text = statusText;
            }
        }

        public void AppendActionFeed(string entry)
        {
            if (string.IsNullOrWhiteSpace(entry) || actionFeedText == null) return;

            _feedLines.Add(entry);
            while (_feedLines.Count > MaxFeedLines)
            {
                _feedLines.RemoveAt(0);
            }

            actionFeedText.text = string.Join("\n", _feedLines);

            if (actionFeedScrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                actionFeedScrollRect.verticalNormalizedPosition = 0f;
            }
        }

        public void HighlightWinners(IReadOnlyList<string> winnerUsernames)
        {
            var winnerSet = new HashSet<string>(winnerUsernames ?? Array.Empty<string>(), StringComparer.Ordinal);
            for (int i = 0; i < seats.Length; i++)
            {
                if (seats[i] == null || string.IsNullOrEmpty(seats[i].CurrentUsername)) continue;
                seats[i].SetWinnerHighlight(winnerSet.Contains(seats[i].CurrentUsername));
            }
        }

        public void ResetHandVisuals()
        {
            for (int i = 0; i < seats.Length; i++)
            {
                if (seats[i] != null) seats[i].ResetForNewHand();
            }
        }

        #endregion

        #region UI Input Handlers

        private void OnRaiseSliderChanged(float value)
        {
            SyncRaiseDisplays(Mathf.RoundToInt(value));
        }

        private void OnRaiseInputEdited(string raw)
        {
            if (_syncingRaiseInput || raiseSlider == null) return;

            int min = Mathf.RoundToInt(raiseSlider.minValue);
            int max = Mathf.RoundToInt(raiseSlider.maxValue);
            int parsed = int.TryParse(raw?.Trim(), out int val) ? Mathf.Clamp(val, min, max) : min;

            raiseSlider.SetValueWithoutNotify(parsed);
            SyncRaiseDisplays(parsed);
        }

        private void SyncRaiseDisplays(int raiseToTarget)
        {
            _syncingRaiseInput = true;
            if (raiseAmountInput != null)
            {
                raiseAmountInput.text = raiseToTarget.ToString();
            }
            if (raiseButtonText != null)
            {
                raiseButtonText.text = $"Raise to ${raiseToTarget:N0}";
            }
            _syncingRaiseInput = false;
        }

        private async void OnFoldClicked()
        {
            if (_isRequestInFlight) return;
            _isRequestInFlight = true;
            try
            {
                if (await WebSocketClientApi.Instance.FoldAsync())
                {
                    SetTurnControls(false, 0, 0, 0, 20);
                }
            }
            catch (Exception ex)
            {
                SetGameStatus($"Fold error: {ex.Message}");
            }
            finally
            {
                _isRequestInFlight = false;
            }
        }

        private async void OnCallClicked()
        {
            if (_isRequestInFlight) return;
            _isRequestInFlight = true;
            try
            {
                if (await WebSocketClientApi.Instance.CallAsync())
                {
                    SetTurnControls(false, 0, 0, 0, 20);
                }
            }
            catch (Exception ex)
            {
                SetGameStatus($"Call error: {ex.Message}");
            }
            finally
            {
                _isRequestInFlight = false;
            }
        }

        private async void OnRaiseClicked()
        {
            if (_isRequestInFlight) return;

            int target = raiseSlider != null ? Mathf.RoundToInt(raiseSlider.value) : 0;
            if (raiseAmountInput != null && int.TryParse(raiseAmountInput.text.Trim(), out int typed))
            {
                if (raiseSlider != null)
                {
                    target = Mathf.Clamp(typed, Mathf.RoundToInt(raiseSlider.minValue), Mathf.RoundToInt(raiseSlider.maxValue));
                }
                else
                {
                    target = typed;
                }
            }

            _isRequestInFlight = true;
            try
            {
                if (await WebSocketClientApi.Instance.RaiseAsync(target))
                {
                    SetTurnControls(false, 0, 0, 0, 20);
                }
            }
            catch (Exception ex)
            {
                SetGameStatus($"Raise error: {ex.Message}");
            }
            finally
            {
                _isRequestInFlight = false;
            }
        }

        private async void OnStartHandClicked()
        {
            if (_isRequestInFlight) return;
            _isRequestInFlight = true;
            try
            {
                await WebSocketClientApi.Instance.StartHandAsync();
            }
            catch (Exception ex)
            {
                SetGameStatus($"Start Hand error: {ex.Message}");
            }
            finally
            {
                _isRequestInFlight = false;
            }
        }

        private async void OnAddBotClicked()
        {
            if (_isRequestInFlight) return;
            _isRequestInFlight = true;
            try
            {
                await WebSocketClientApi.Instance.AddBotAsync();
            }
            catch (Exception ex)
            {
                SetGameStatus($"Add Bot error: {ex.Message}");
            }
            finally
            {
                _isRequestInFlight = false;
            }
        }

        private async void OnLeaveTableClicked()
        {
            if (_isRequestInFlight) return;
            _isRequestInFlight = true;
            try
            {
                await WebSocketClientApi.Instance.LeaveTableAsync();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameTableUI] Leave table error: {ex.Message}");
                GameContext.ClearCurrentTable();
                SceneNavigationService.LoadLobby();
            }
            finally
            {
                _isRequestInFlight = false;
            }
        }

        #endregion
    }
}
