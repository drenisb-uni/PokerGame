using System;
using System.Collections.Generic;
using PokerGame.Client.Core.Models;
using PokerGame.Client.Core.Services;
using PokerGame.Client.Core.Utils;
using PokerGame.Client.Networking;
using UnityEngine;

namespace PokerGame.Client.UI.Adapters
{
    /// <summary>
    /// Thin decoupled adapter connecting the new 3-zone minimalist UI (PokerTableUIController)
    /// to the existing read-only networking layer (TableNetworkMessageHandler / IGameTableView / WebSocketClientApi).
    /// Disabled by default in PokerUIPreview so preview mode works offline with zero server dependency.
    /// </summary>
    public class PokerTableNetworkAdapter : MonoBehaviour, IGameTableView
    {
        [SerializeField] private PokerTableUIController tableUI;
        [SerializeField] private bool connectToLiveNetwork;
        [SerializeField] private int fallbackMinRaiseStep = 20;

        private readonly List<PokerCardData> _communityBuffer = new List<PokerCardData>();
        private readonly Dictionary<string, int> _usernameToSeat = new Dictionary<string, int>(StringComparer.Ordinal);
        private TableNetworkMessageHandler _handler;
        private int _lastAmountToCall;
        private int _lastMyRoundBet;
        private int _lastBigBlind = 20;
        private int _lastMyChips;

        private void Awake()
        {
            if (tableUI == null)
            {
                tableUI = GetComponent<PokerTableUIController>();
            }
        }

        private void OnEnable()
        {
            if (!connectToLiveNetwork || tableUI == null) return;

            tableUI.OnFoldAction += HandleFoldRequested;
            tableUI.OnCallAction += HandleCallRequested;
            tableUI.OnRaiseAction += HandleRaiseRequested;

            _handler = new TableNetworkMessageHandler(this);
        }

        private void OnDisable()
        {
            if (tableUI != null)
            {
                tableUI.OnFoldAction -= HandleFoldRequested;
                tableUI.OnCallAction -= HandleCallRequested;
                tableUI.OnRaiseAction -= HandleRaiseRequested;
            }

            _handler?.Dispose();
            _handler = null;
        }

        #region Outbound UI Action Handlers

        private async void HandleFoldRequested()
        {
            try
            {
                if (WebSocketClientApi.Instance != null)
                {
                    await WebSocketClientApi.Instance.FoldAsync();
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[PokerTableNetworkAdapter] Fold failed: {ex.Message}");
            }
        }

        private async void HandleCallRequested()
        {
            try
            {
                if (WebSocketClientApi.Instance != null)
                {
                    await WebSocketClientApi.Instance.CallAsync();
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[PokerTableNetworkAdapter] Call failed: {ex.Message}");
            }
        }

        private async void HandleRaiseRequested()
        {
            // TODO: Wire an optional raise-size slider or swipe-distance multiplier if variable bet sizing is desired.
            int minRaiseTo = _lastMyRoundBet + Mathf.Max(0, _lastAmountToCall) + Mathf.Max(1, _lastBigBlind > 0 ? _lastBigBlind : fallbackMinRaiseStep);
            int maxRaiseTo = Mathf.Max(minRaiseTo, _lastMyChips + _lastMyRoundBet);
            int target = Mathf.Clamp(minRaiseTo, 1, maxRaiseTo);

            try
            {
                if (WebSocketClientApi.Instance != null)
                {
                    await WebSocketClientApi.Instance.RaiseAsync(target);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[PokerTableNetworkAdapter] Raise failed: {ex.Message}");
            }
        }

        #endregion

        #region IGameTableView Adapter Implementation

        public void SetTableHeader(string tableId, string gameState, int potSize, int myChips, int smallBlind, int bigBlind)
        {
            _lastMyChips = myChips;
            if (bigBlind > 0) _lastBigBlind = bigBlind;

            if (tableUI == null) return;

            if (string.Equals(gameState, GameStateConstants.FlopDealing, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(gameState, GameStateConstants.TurnDealing, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(gameState, GameStateConstants.RiverDealing, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(gameState, GameStateConstants.WaitingForPlayers, StringComparison.OrdinalIgnoreCase))
            {
                tableUI.SetPhase(PokerUIPhase.Deal);
            }
        }

        public void RenderSeats(IReadOnlyList<HandParticipantDto> seats, string activeTurnUsername, ISet<string> foldedPlayers)
        {
            _usernameToSeat.Clear();
            if (tableUI == null || seats == null) return;

            string localUser = GameContext.Username;
            int activeSeat = -1;

            for (int i = 0; i < seats.Count; i++)
            {
                var dto = seats[i];
                if (dto == null || string.IsNullOrEmpty(dto.PlayerUsername)) continue;

                int idx = Mathf.Clamp(dto.SeatIndex, 0, 5);
                _usernameToSeat[dto.PlayerUsername] = idx;
                tableUI.SetPlayerLabel(idx, $"P{idx + 1}");

                bool folded = dto.HasFolded || (foldedPlayers != null && foldedPlayers.Contains(dto.PlayerUsername));
                tableUI.SetPlayerFolded(idx, folded);

                if (string.Equals(dto.PlayerUsername, activeTurnUsername, StringComparison.Ordinal))
                {
                    activeSeat = idx;
                }

                if (string.Equals(dto.PlayerUsername, localUser, StringComparison.Ordinal))
                {
                    _lastMyChips = dto.StartChips;
                    _lastMyRoundBet = dto.EndChips;
                    UpdatePocketCardsFromToken(dto.HoleCards);
                }
            }

            tableUI.SetActivePlayer(activeSeat);
        }

        public void UpdateSeatHoleCards(string username, string cardsToken)
        {
            if (string.Equals(username, GameContext.Username, StringComparison.Ordinal))
            {
                UpdatePocketCardsFromToken(cardsToken);
            }
        }

        public void UpdateSeatChips(string username, int newChips)
        {
            if (string.Equals(username, GameContext.Username, StringComparison.Ordinal))
            {
                _lastMyChips = newChips;
            }
        }

        public void UpdateSeatAction(string username, string actionText, bool folded)
        {
            if (tableUI != null && _usernameToSeat.TryGetValue(username, out int idx))
            {
                tableUI.SetPlayerFolded(idx, folded);
            }
        }

        public void SetPotSize(int potSize)
        {
            // Minimalist mockup hides numeric pot text on the table.
        }

        public void SetCommunityCards(IReadOnlyList<CardDto> cards)
        {
            _communityBuffer.Clear();
            if (cards != null)
            {
                for (int i = 0; i < cards.Count; i++)
                {
                    _communityBuffer.Add(MapCard(cards[i]));
                }
            }

            tableUI?.SetCommunityCards(_communityBuffer);
        }

        public void AppendCommunityCards(IReadOnlyList<CardDto> newCards)
        {
            if (newCards != null)
            {
                for (int i = 0; i < newCards.Count; i++)
                {
                    _communityBuffer.Add(MapCard(newCards[i]));
                }
            }

            tableUI?.SetCommunityCards(_communityBuffer);
            tableUI?.SetPhase(PokerUIPhase.Deal);
            tableUI?.PlayDealAnimation();
        }

        public void ClearCommunityCards()
        {
            _communityBuffer.Clear();
            tableUI?.ClearCommunityCards();
        }

        public void SetTurnControls(bool isMyTurn, int amountToCall, int myChips, int myRoundBet, int bigBlind)
        {
            _lastAmountToCall = amountToCall;
            _lastMyChips = myChips;
            _lastMyRoundBet = myRoundBet;
            if (bigBlind > 0) _lastBigBlind = bigBlind;

            tableUI?.SetPhase(isMyTurn ? PokerUIPhase.YourTurn : PokerUIPhase.PlayersTurn);
        }

        public void SetActiveTurnSeat(string activeTurnUsername)
        {
            if (tableUI == null) return;
            if (!string.IsNullOrEmpty(activeTurnUsername) && _usernameToSeat.TryGetValue(activeTurnUsername, out int idx))
            {
                tableUI.SetActivePlayer(idx);
            }
            else
            {
                tableUI.SetActivePlayer(-1);
            }
        }

        public void SetAdminControlsEnabled(bool enabled) { }
        public void SetGameStatus(string statusText) { }
        public void AppendActionFeed(string entry) { }
        public void HighlightWinners(IReadOnlyList<string> winnerUsernames) { }

        public void ResetHandVisuals()
        {
            tableUI?.ResetPlayerFoldStates();
        }

        #endregion

        private void UpdatePocketCardsFromToken(string token)
        {
            if (tableUI == null) return;
            var parsed = CardParser.ParseCardsString(token);
            if (parsed.Count >= 2)
            {
                tableUI.SetPocketCards(MapCard(parsed[0]), MapCard(parsed[1]));
            }
        }

        private static PokerCardData MapCard(CardDto dto)
        {
            PokerSuit suit = dto.SuitLetter switch
            {
                "H" => PokerSuit.Hearts,
                "D" => PokerSuit.Diamonds,
                "C" => PokerSuit.Clubs,
                _ => PokerSuit.Spades
            };
            return new PokerCardData(dto.Value, suit);
        }
    }
}
