using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace PokerGame.Client.Core.Models
{
    /// <summary>
    /// Wire-level WebSocket envelope matching pokergame.domain.dto.GameMessageDTO.
    /// Payload uses JToken because server frames may send objects, arrays, or raw strings (e.g., ERROR).
    /// </summary>
    [Serializable]
    public class GameMessageDto
    {
        [JsonProperty("type")]
        public string Type { get; set; }

        [JsonProperty("payload")]
        public JToken Payload { get; set; }
    }

    /// <summary>
    /// Request payload for POST /api/auth/login matching pokergame.domain.dto.LoginRequestDTO.
    /// </summary>
    [Serializable]
    public class LoginRequestDto
    {
        [JsonProperty("username")]
        public string Username { get; set; }

        [JsonProperty("password")]
        public string Password { get; set; }

        public LoginRequestDto() { }

        public LoginRequestDto(string username, string password)
        {
            Username = username;
            Password = password;
        }
    }

    /// <summary>
    /// Request payload for POST /api/auth/register matching pokergame.domain.dto.RegisterRequestDTO.
    /// </summary>
    [Serializable]
    public class RegisterRequestDto
    {
        [JsonProperty("username")]
        public string Username { get; set; }

        [JsonProperty("email")]
        public string Email { get; set; }

        [JsonProperty("password")]
        public string Password { get; set; }

        public RegisterRequestDto() { }

        public RegisterRequestDto(string username, string email, string password)
        {
            Username = username;
            Email = email;
            Password = password;
        }
    }

    /// <summary>
    /// Request payload for POST /api/auth/forgot-password.
    /// </summary>
    [Serializable]
    public class ForgotPasswordRequestDto
    {
        [JsonProperty("username")]
        public string Username { get; set; }

        public ForgotPasswordRequestDto() { }

        public ForgotPasswordRequestDto(string username)
        {
            Username = username;
        }
    }

    /// <summary>
    /// Player account profile matching pokergame.domain.dto.PlayerProfileDTO.
    /// CreatedAt uses JToken to tolerate Jackson JavaTime array [yyyy,M,d,H,m,s,ns] or ISO-8601 strings.
    /// </summary>
    [Serializable]
    public class PlayerProfileDto
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("username")]
        public string Username { get; set; }

        [JsonProperty("email")]
        public string Email { get; set; }

        [JsonProperty("passwordHash")]
        public string PasswordHash { get; set; }

        [JsonProperty("totalBankroll")]
        public int TotalBankroll { get; set; }

        [JsonProperty("createdAt")]
        public JToken CreatedAt { get; set; }

        /// <summary>
        /// Formats CreatedAt regardless of whether Jackson serialized it as an ISO string or integer array.
        /// </summary>
        public string GetFormattedCreatedAt()
        {
            if (CreatedAt == null || CreatedAt.Type == JTokenType.Null)
            {
                return "Unknown";
            }

            if (CreatedAt.Type == JTokenType.Array)
            {
                var parts = CreatedAt as JArray;
                if (parts != null && parts.Count >= 3)
                {
                    int year = parts[0].Value<int>();
                    int month = parts[1].Value<int>();
                    int day = parts[2].Value<int>();
                    return $"{year:D4}-{month:D2}-{day:D2}";
                }
            }

            return CreatedAt.ToString();
        }
    }

    /// <summary>
    /// Seat / hand participant matching pokergame.domain.dto.HandParticipantDTO.
    /// In server snapshots (GameEventBroadcaster), StartChips holds chipsOnTable and EndChips holds currentRoundBet.
    /// </summary>
    [Serializable]
    public class HandParticipantDto
    {
        [JsonProperty("handId")]
        public string HandId { get; set; }

        [JsonProperty("playerUsername")]
        public string PlayerUsername { get; set; }

        [JsonProperty("seatIndex")]
        public int SeatIndex { get; set; }

        [JsonProperty("holeCards")]
        public string HoleCards { get; set; }

        [JsonProperty("startChips")]
        public int StartChips { get; set; }

        [JsonProperty("endChips")]
        public int EndChips { get; set; }

        [JsonProperty("netProfit")]
        public int NetProfit { get; set; }

        [JsonProperty("hasFolded")]
        public bool HasFolded { get; set; }
    }

    /// <summary>
    /// Action delta matching pokergame.domain.dto.HandActionDTO.
    /// Note: GameEventBroadcaster sets PlayerId to the acting player's username.
    /// </summary>
    [Serializable]
    public class HandActionDto
    {
        [JsonProperty("id")]
        public int Id { get; set; }

        [JsonProperty("handId")]
        public string HandId { get; set; }

        [JsonProperty("playerId")]
        public string PlayerId { get; set; }

        [JsonProperty("roundStage")]
        public string RoundStage { get; set; }

        [JsonProperty("sequenceNumber")]
        public int SequenceNumber { get; set; }

        [JsonProperty("actionType")]
        public string ActionType { get; set; }

        [JsonProperty("amount")]
        public int Amount { get; set; }
    }

    /// <summary>
    /// Recent hand summary matching pokergame.domain.dto.PlayerHandResultDTO.
    /// </summary>
    [Serializable]
    public class PlayerHandResultDto
    {
        [JsonProperty("handId")]
        public string HandId { get; set; }

        [JsonProperty("tableName")]
        public string TableName { get; set; }

        [JsonProperty("playedAt")]
        public JToken PlayedAt { get; set; }

        [JsonProperty("totalPot")]
        public int TotalPot { get; set; }

        [JsonProperty("winningHandRank")]
        public string WinningHandRank { get; set; }

        [JsonProperty("netProfit")]
        public int NetProfit { get; set; }

        [JsonProperty("winner")]
        public bool Winner { get; set; }
    }

    /// <summary>
    /// Table metadata matching pokergame.domain.dto.PokerTableDTO.
    /// </summary>
    [Serializable]
    public class PokerTableDto
    {
        [JsonProperty("id")]
        public int Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("hosterId")]
        public string HosterId { get; set; }
    }

    /// <summary>
    /// Playing card model matching pokergame.domain.model.Card.
    /// </summary>
    [Serializable]
    public class CardDto
    {
        [JsonProperty("value")]
        public int Value { get; set; }

        [JsonProperty("suit")]
        public string Suit { get; set; }

        [JsonProperty("color")]
        public string Color { get; set; }

        public CardDto() { }

        public CardDto(int value, string suit)
        {
            Value = value;
            Suit = suit;
            Color = string.Equals(suit, "Hearts", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(suit, "Diamonds", StringComparison.OrdinalIgnoreCase)
                ? "Red"
                : "Black";
        }

        public string RankShort => Value switch
        {
            14 => "A",
            13 => "K",
            12 => "Q",
            11 => "J",
            _ => Value.ToString()
        };

        public string SuitLetter => string.IsNullOrWhiteSpace(Suit)
            ? "?"
            : Suit.Trim().Substring(0, 1).ToUpperInvariant();

        public bool IsRed => string.Equals(Color, "Red", StringComparison.OrdinalIgnoreCase) ||
                             SuitLetter == "H" || SuitLetter == "D";

        public string ToToken() => $"{RankShort}-{SuitLetter}";
    }

    /// <summary>
    /// Evaluated hand result matching pokergame.domain.rules.HandResult.
    /// </summary>
    [Serializable]
    public class HandResultDto
    {
        [JsonProperty("type")]
        public string Type { get; set; }

        [JsonProperty("kickers")]
        public List<int> Kickers { get; set; }
    }

    /// <summary>
    /// Full table state payload emitted in TABLE_SNAPSHOT and TARGETED_SNAPSHOT.
    /// </summary>
    [Serializable]
    public class TableSnapshotPayload
    {
        [JsonProperty("tableId")]
        public string TableId { get; set; }

        [JsonProperty("gameState")]
        public string GameState { get; set; }

        [JsonProperty("communityCards")]
        public List<CardDto> CommunityCards { get; set; } = new List<CardDto>();

        [JsonProperty("potSize")]
        public int PotSize { get; set; }

        [JsonProperty("smallBlind")]
        public int SmallBlind { get; set; }

        [JsonProperty("bigBlind")]
        public int BigBlind { get; set; }

        [JsonProperty("seats")]
        public List<HandParticipantDto> Seats { get; set; } = new List<HandParticipantDto>();
    }

    /// <summary>
    /// Outbound WebSocket JSON action schema expected by PokerWebSocketServer.onMessage.
    /// </summary>
    [Serializable]
    public class OutboundActionPayload
    {
        [JsonProperty("action")]
        public string Action { get; set; }

        [JsonProperty("amount")]
        public int Amount { get; set; }

        [JsonProperty("tableId", NullValueHandling = NullValueHandling.Ignore)]
        public string TableId { get; set; }

        [JsonProperty("buyIn", NullValueHandling = NullValueHandling.Ignore)]
        public int? BuyIn { get; set; }

        [JsonProperty("botCount", NullValueHandling = NullValueHandling.Ignore)]
        public int? BotCount { get; set; }
    }

    /// <summary>
    /// Exact enum string names from pokergame.engine.GameState.
    /// </summary>
    public static class GameStateConstants
    {
        public const string WaitingForPlayers = "WAITING_FOR_PLAYERS";
        public const string PreFlopBetting = "PRE_FLOP_BETTING";
        public const string FlopDealing = "FLOP_DEALING";
        public const string FlopBetting = "FLOP_BETTING";
        public const string TurnDealing = "TURN_DEALING";
        public const string TurnBetting = "TURN_BETTING";
        public const string RiverDealing = "RIVER_DEALING";
        public const string RiverBetting = "RIVER_BETTING";
        public const string Showdown = "SHOWDOWN";
        public const string HandOver = "HAND_OVER";

        public static bool IsBetweenHands(string state)
        {
            return string.Equals(state, WaitingForPlayers, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(state, HandOver, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(state, Showdown, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// Local EventBus notification published when the WebSocket connection drops.
    /// </summary>
    public class WebSocketDisconnectedEvent
    {
        public int CloseCode { get; }
        public string Reason { get; }

        public WebSocketDisconnectedEvent(int closeCode, string reason)
        {
            CloseCode = closeCode;
            Reason = reason;
        }
    }

    /// <summary>
    /// Local EventBus notification published on local client validation or transport errors.
    /// </summary>
    public class WebSocketErrorEvent
    {
        public string Message { get; }

        public WebSocketErrorEvent(string message)
        {
            Message = message;
        }
    }
}
