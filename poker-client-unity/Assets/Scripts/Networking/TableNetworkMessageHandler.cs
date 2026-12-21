using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using PokerGame.Client.Core.Models;
using PokerGame.Client.Core.Services;
using PokerGame.Client.Core.Utils;
using UnityEngine;

namespace PokerGame.Client.Networking
{
    /// <summary>
    /// View contract implemented by GameTableControllerUI so Networking remains decoupled from View.
    /// </summary>
    public interface IGameTableView
    {
        void SetTableHeader(string tableId, string gameState, int potSize, int myChips, int smallBlind, int bigBlind);
        void RenderSeats(IReadOnlyList<HandParticipantDto> seats, string activeTurnUsername, ISet<string> foldedPlayers);
        void UpdateSeatHoleCards(string username, string cardsToken);
        void UpdateSeatChips(string username, int newChips);
        void UpdateSeatAction(string username, string actionText, bool folded);
        void SetPotSize(int potSize);
        void SetCommunityCards(IReadOnlyList<CardDto> cards);
        void AppendCommunityCards(IReadOnlyList<CardDto> newCards);
        void ClearCommunityCards();
        void SetTurnControls(bool isMyTurn, int amountToCall, int myChips, int myRoundBet, int bigBlind);
        void SetActiveTurnSeat(string activeTurnUsername);
        void SetAdminControlsEnabled(bool enabled);
        void SetGameStatus(string statusText);
        void AppendActionFeed(string entry);
        void HighlightWinners(IReadOnlyList<string> winnerUsernames);
        void ResetHandVisuals();
    }

    /// <summary>
    /// Routes WebSocket snapshots and delta events to the table UI while protecting
    /// the local player's dealt hole cards against delayed public "HIDDEN" snapshots.
    /// </summary>
    public sealed class TableNetworkMessageHandler : IDisposable
    {
        private readonly IGameTableView _view;
        private readonly HashSet<string> _foldedPlayersThisHand = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> _displayedCommunityTokens = new List<string>();

        private string _myCachedHoleCards;
        private string _currentGameState = GameStateConstants.WaitingForPlayers;
        private string _activeTurnUsername;
        private int _lastAmountToCall;
        private int _currentPotSize;
        private int _smallBlind = 10;
        private int _bigBlind = 20;
        private int _myChips;
        private int _myRoundBet;
        private bool _disposed;

        public TableNetworkMessageHandler(IGameTableView view)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));

            EventBus.Subscribe<GameMessageDto>(HandleGameMessage);
            EventBus.Subscribe<WebSocketErrorEvent>(HandleLocalError);
            EventBus.Subscribe<WebSocketDisconnectedEvent>(HandleDisconnected);

            if (GameContext.LastTableSnapshot != null)
            {
                ApplySnapshot(GameContext.LastTableSnapshot);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            EventBus.Unsubscribe<GameMessageDto>(HandleGameMessage);
            EventBus.Unsubscribe<WebSocketErrorEvent>(HandleLocalError);
            EventBus.Unsubscribe<WebSocketDisconnectedEvent>(HandleDisconnected);
        }

        private void HandleGameMessage(GameMessageDto message)
        {
            if (_disposed || message == null || string.IsNullOrWhiteSpace(message.Type))
            {
                return;
            }

            try
            {
                switch (message.Type)
                {
                    case "TABLE_SNAPSHOT":
                    case "TARGETED_SNAPSHOT":
                    {
                        var snapshot = message.Payload?.ToObject<TableSnapshotPayload>();
                        if (snapshot != null)
                        {
                            ApplySnapshot(snapshot);
                        }
                        break;
                    }

                    case "HOLE_CARDS_DEALT":
                    case "OPPONENT_CARDS_DEALT":
                    {
                        string username = message.Payload?["username"]?.Value<string>();
                        string cards = message.Payload?["cards"]?.Value<string>();
                        HandleHoleCardsEvent(username, cards);
                        break;
                    }

                    case "POT_UPDATED":
                    {
                        int totalPot = message.Payload?["totalPot"]?.Value<int>() ?? 0;
                        _currentPotSize = totalPot;
                        _view.SetPotSize(totalPot);
                        break;
                    }

                    case "PLAYER_CHIPS_UPDATED":
                    {
                        string username = message.Payload?["username"]?.Value<string>();
                        int newBalance = message.Payload?["newBalance"]?.Value<int>() ?? 0;
                        if (!string.IsNullOrEmpty(username))
                        {
                            if (IsLocalPlayer(username))
                            {
                                _myChips = newBalance;
                            }
                            _view.UpdateSeatChips(username, newBalance);
                        }
                        break;
                    }

                    case "COMMUNITY_CARDS":
                    {
                        var cards = CardParser.ParseCardsFromJson(message.Payload?["cards"]);
                        HandleCommunityCardsDelta(cards);
                        break;
                    }

                    case "PLAYER_TURN":
                    {
                        string activeUser = message.Payload?["username"]?.Value<string>();
                        int amountToCall = message.Payload?["amountToCall"]?.Value<int>() ?? 0;
                        HandlePlayerTurn(activeUser, amountToCall);
                        break;
                    }

                    case "PLAYER_ACTION":
                    {
                        var action = message.Payload?.ToObject<HandActionDto>();
                        if (action != null)
                        {
                            HandlePlayerAction(action);
                        }
                        break;
                    }

                    case "GAME_STATE_CHANGED":
                    {
                        string state = message.Payload?["state"]?.Value<string>();
                        if (!string.IsNullOrWhiteSpace(state))
                        {
                            HandleGameStateChanged(state);
                        }
                        break;
                    }

                    case "SEAT_OCCUPIED":
                    {
                        var participant = message.Payload?.ToObject<HandParticipantDto>();
                        if (participant != null && !string.IsNullOrEmpty(participant.PlayerUsername))
                        {
                            _view.AppendActionFeed($"{participant.PlayerUsername} joined Seat {participant.SeatIndex + 1}.");
                        }
                        break;
                    }

                    case "HAND_RESULT":
                    {
                        HandleHandResult(message.Payload);
                        break;
                    }

                    case "ERROR":
                    {
                        string errorMsg = ExtractErrorString(message.Payload);
                        _view.SetGameStatus($"Server Error: {errorMsg}");
                        _view.AppendActionFeed($"[ERROR] {errorMsg}");
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[TableNetworkHandler] Failed handling '{message.Type}': {ex.Message}");
            }
        }

        private void ApplySnapshot(TableSnapshotPayload snapshot)
        {
            string tableId = !string.IsNullOrWhiteSpace(snapshot.TableId)
                ? snapshot.TableId
                : GameContext.CurrentTableId;

            string previousState = _currentGameState;
            if (!string.IsNullOrWhiteSpace(snapshot.GameState))
            {
                _currentGameState = snapshot.GameState;
            }

            _currentPotSize = snapshot.PotSize;
            if (snapshot.SmallBlind > 0) _smallBlind = snapshot.SmallBlind;
            if (snapshot.BigBlind > 0) _bigBlind = snapshot.BigBlind;

            bool isBetweenHands = GameStateConstants.IsBetweenHands(_currentGameState);
            bool enteringActiveHand = GameStateConstants.IsBetweenHands(previousState) && !isBetweenHands;

            if (enteringActiveHand)
            {
                _foldedPlayersThisHand.Clear();
                _view.ResetHandVisuals();
            }

            if (isBetweenHands)
            {
                _foldedPlayersThisHand.Clear();
                _activeTurnUsername = null;
                _lastAmountToCall = 0;
                _myRoundBet = 0;

                // On WAITING_FOR_PLAYERS there are no showdown cards; on HAND_OVER the server snapshot reveals cards.
                if (string.Equals(_currentGameState, GameStateConstants.WaitingForPlayers, StringComparison.OrdinalIgnoreCase))
                {
                    _myCachedHoleCards = null;
                }
            }

            var seats = snapshot.Seats ?? new List<HandParticipantDto>();
            var processedSeats = new List<HandParticipantDto>(seats.Count);

            for (int i = 0; i < seats.Count; i++)
            {
                var seat = seats[i];
                if (seat == null) continue;

                var copy = new HandParticipantDto
                {
                    HandId = seat.HandId,
                    PlayerUsername = seat.PlayerUsername,
                    SeatIndex = seat.SeatIndex,
                    HoleCards = seat.HoleCards,
                    StartChips = seat.StartChips,
                    EndChips = seat.EndChips,
                    NetProfit = seat.NetProfit,
                    HasFolded = seat.HasFolded || (!string.IsNullOrEmpty(seat.PlayerUsername) && _foldedPlayersThisHand.Contains(seat.PlayerUsername))
                };

                if (!string.IsNullOrEmpty(copy.PlayerUsername) && IsLocalPlayer(copy.PlayerUsername))
                {
                    _myChips = copy.StartChips;
                    _myRoundBet = copy.EndChips;

                    if (CardParser.HasVisibleCards(copy.HoleCards))
                    {
                        _myCachedHoleCards = copy.HoleCards;
                    }
                    else if (CardParser.IsHiddenToken(copy.HoleCards) &&
                             !isBetweenHands &&
                             CardParser.HasVisibleCards(_myCachedHoleCards))
                    {
                        // Defensive cache protection against delayed public TABLE_SNAPSHOT frames.
                        copy.HoleCards = _myCachedHoleCards;
                    }
                }

                processedSeats.Add(copy);
            }

            _view.SetTableHeader(tableId, _currentGameState, _currentPotSize, _myChips, _smallBlind, _bigBlind);
            _view.RenderSeats(processedSeats, _activeTurnUsername, _foldedPlayersThisHand);

            var communityCards = snapshot.CommunityCards ?? new List<CardDto>();
            if (communityCards.Count > 0)
            {
                _displayedCommunityTokens.Clear();
                foreach (var card in communityCards)
                {
                    _displayedCommunityTokens.Add(card.ToToken());
                }
                _view.SetCommunityCards(communityCards);
            }
            else if (string.Equals(_currentGameState, GameStateConstants.WaitingForPlayers, StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(_currentGameState, GameStateConstants.PreFlopBetting, StringComparison.OrdinalIgnoreCase))
            {
                _displayedCommunityTokens.Clear();
                _view.ClearCommunityCards();
            }

            _view.SetAdminControlsEnabled(isBetweenHands);
            if (isBetweenHands)
            {
                _view.SetTurnControls(false, 0, _myChips, _myRoundBet, _bigBlind);
            }
            else if (!string.IsNullOrEmpty(_activeTurnUsername))
            {
                // Refresh slider/call bounds if PLAYER_TURN arrived slightly before snapshot.
                _view.SetTurnControls(IsLocalPlayer(_activeTurnUsername), _lastAmountToCall, _myChips, _myRoundBet, _bigBlind);
            }
        }

        private void HandleHoleCardsEvent(string username, string cards)
        {
            if (string.IsNullOrEmpty(username)) return;

            if (IsLocalPlayer(username))
            {
                if (CardParser.HasVisibleCards(cards))
                {
                    _myCachedHoleCards = cards;
                    _view.UpdateSeatHoleCards(username, cards);
                }
                else if (CardParser.IsHiddenToken(cards) &&
                         !GameStateConstants.IsBetweenHands(_currentGameState) &&
                         CardParser.HasVisibleCards(_myCachedHoleCards))
                {
                    // Ignore masked updates for the local player while cards are cached.
                    return;
                }
                else
                {
                    _view.UpdateSeatHoleCards(username, cards);
                }
            }
            else
            {
                _view.UpdateSeatHoleCards(username, cards);
            }
        }

        private void HandleCommunityCardsDelta(List<CardDto> newCards)
        {
            if (newCards == null || newCards.Count == 0) return;

            var uniqueNewCards = new List<CardDto>();
            foreach (var card in newCards)
            {
                string token = card.ToToken();
                if (!_displayedCommunityTokens.Contains(token))
                {
                    _displayedCommunityTokens.Add(token);
                    uniqueNewCards.Add(card);
                }
            }

            if (uniqueNewCards.Count > 0)
            {
                _view.AppendCommunityCards(uniqueNewCards);
            }
        }

        private void HandlePlayerTurn(string activeUser, int amountToCall)
        {
            _activeTurnUsername = activeUser;
            _lastAmountToCall = amountToCall;
            bool isMyTurn = IsLocalPlayer(activeUser);

            _view.SetActiveTurnSeat(activeUser);
            _view.SetTurnControls(isMyTurn, amountToCall, _myChips, _myRoundBet, _bigBlind);

            string callPrompt = amountToCall > 0 ? $"Call ${amountToCall}" : "Check";
            _view.SetGameStatus(isMyTurn
                ? $"YOUR TURN! ({callPrompt})"
                : $"{activeUser}'s turn...");
        }

        private void HandlePlayerAction(HandActionDto action)
        {
            string actor = action.PlayerId ?? "Unknown";
            string type = action.ActionType ?? string.Empty;
            string upperType = type.ToUpperInvariant();

            string amountText = action.Amount > 0 ? $" ${action.Amount}" : string.Empty;
            _view.AppendActionFeed($"[{action.RoundStage}] {actor}: {type}{amountText}");

            bool folded = upperType.Contains("FOLD") || upperType.Contains("LEFT");
            if (folded)
            {
                _foldedPlayersThisHand.Add(actor);
            }

            string badgeText = action.Amount > 0 ? $"{upperType} ${action.Amount}" : upperType;
            _view.UpdateSeatAction(actor, badgeText, folded);

            if (IsLocalPlayer(actor) && (upperType == "FOLD" || upperType == "CALL" || upperType == "RAISE"))
            {
                _view.SetTurnControls(false, 0, _myChips, _myRoundBet, _bigBlind);
            }
        }

        private void HandleGameStateChanged(string newState)
        {
            string previousState = _currentGameState;
            _currentGameState = newState;

            bool isBetweenHands = GameStateConstants.IsBetweenHands(newState);
            bool startingFreshHand = string.Equals(newState, GameStateConstants.PreFlopBetting, StringComparison.OrdinalIgnoreCase) &&
                                     !string.Equals(previousState, GameStateConstants.PreFlopBetting, StringComparison.OrdinalIgnoreCase);

            if (startingFreshHand)
            {
                _foldedPlayersThisHand.Clear();
                _displayedCommunityTokens.Clear();
                _myRoundBet = 0;
                _view.ClearCommunityCards();
                _view.ResetHandVisuals();
                _view.AppendActionFeed("--- New Hand Started ---");
            }

            if (isBetweenHands)
            {
                _myCachedHoleCards = null;
                _activeTurnUsername = null;
                _lastAmountToCall = 0;
                _myRoundBet = 0;
                _view.SetTurnControls(false, 0, _myChips, _myRoundBet, _bigBlind);
            }

            _view.SetAdminControlsEnabled(isBetweenHands);
            _view.SetTableHeader(GameContext.CurrentTableId, newState, _currentPotSize, _myChips, _smallBlind, _bigBlind);
            _view.SetGameStatus($"Phase: {newState.Replace('_', ' ')}");
        }

        private void HandleHandResult(JToken payload)
        {
            if (payload == null) return;

            var winners = payload["winners"]?.ToObject<List<string>>() ?? new List<string>();
            var handResult = payload["hand"]?.ToObject<HandResultDto>();
            int potSize = payload["potSize"]?.Value<int>() ?? 0;

            string winnerNames = winners.Count > 0 ? string.Join(", ", winners) : "Unknown";
            string handName = handResult != null && !string.IsNullOrWhiteSpace(handResult.Type)
                ? handResult.Type.Replace('_', ' ')
                : "Opponents Folded";

            string summary = $"{winnerNames} won ${potSize:N0} ({handName})";
            _view.SetGameStatus(summary);
            _view.AppendActionFeed($"[RESULT] {summary}");
            _view.HighlightWinners(winners);
        }

        private void HandleLocalError(WebSocketErrorEvent errorEvent)
        {
            if (_disposed || errorEvent == null) return;
            _view.SetGameStatus(errorEvent.Message);
            _view.AppendActionFeed($"[CLIENT ERROR] {errorEvent.Message}");
        }

        private void HandleDisconnected(WebSocketDisconnectedEvent disconnectedEvent)
        {
            if (_disposed) return;
            _view.SetGameStatus($"Disconnected from server ({disconnectedEvent?.Reason}).");
            _view.SetTurnControls(false, 0, _myChips, _myRoundBet, _bigBlind);
            _view.SetAdminControlsEnabled(false);
        }

        private static bool IsLocalPlayer(string username)
        {
            return !string.IsNullOrEmpty(username) &&
                   string.Equals(username, GameContext.Username, StringComparison.Ordinal);
        }

        private static string ExtractErrorString(JToken payload)
        {
            if (payload == null || payload.Type == JTokenType.Null)
            {
                return "Unknown server error.";
            }

            if (payload.Type == JTokenType.String)
            {
                return payload.Value<string>();
            }

            return payload["message"]?.Value<string>() ?? payload.ToString();
        }
    }
}
