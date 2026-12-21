using System;
using System.Collections.Generic;
using PokerGame.Client.Core.Models;
using PokerGame.Client.Core.Utils;

namespace PokerGame.Client.Core.Services
{
    /// <summary>
    /// Client session state shared across Login, Lobby, and GameTable scenes.
    /// </summary>
    public static class GameContext
    {
        public const int DefaultBuyIn = 1000;

        public static PlayerProfileDto PlayerProfile { get; private set; }
        public static string JwtToken { get; set; }
        public static string CurrentTableId { get; set; }
        public static TableSnapshotPayload LastTableSnapshot { get; private set; }

        public static string Username => PlayerProfile?.Username;
        public static string PlayerId => PlayerProfile?.Id;
        public static bool IsAuthenticated => PlayerProfile != null && !string.IsNullOrWhiteSpace(JwtToken);

        public static void SetPlayerProfile(PlayerProfileDto profile)
        {
            PlayerProfile = profile ?? throw new ArgumentNullException(nameof(profile));
        }

        /// <summary>
        /// Caches incoming table snapshots while protecting already-received local hole cards
        /// against delayed spectator TABLE_SNAPSHOT frames containing "HIDDEN".
        /// </summary>
        public static void CacheTableSnapshot(TableSnapshotPayload incoming)
        {
            if (incoming == null) return;

            if (!string.IsNullOrWhiteSpace(incoming.TableId))
            {
                CurrentTableId = incoming.TableId;
            }

            string localUsername = Username;
            bool isBetweenHands = GameStateConstants.IsBetweenHands(incoming.GameState);

            if (!isBetweenHands &&
                !string.IsNullOrEmpty(localUsername) &&
                LastTableSnapshot?.Seats != null &&
                incoming.Seats != null)
            {
                string previousCards = FindSeatCards(LastTableSnapshot.Seats, localUsername);
                if (CardParser.HasVisibleCards(previousCards))
                {
                    foreach (var seat in incoming.Seats)
                    {
                        if (seat != null &&
                            string.Equals(seat.PlayerUsername, localUsername, StringComparison.Ordinal) &&
                            CardParser.IsHiddenToken(seat.HoleCards))
                        {
                            seat.HoleCards = previousCards;
                        }
                    }
                }
            }

            LastTableSnapshot = incoming;
        }

        public static void ClearCurrentTable()
        {
            CurrentTableId = null;
            LastTableSnapshot = null;
        }

        public static void ClearSession()
        {
            PlayerProfile = null;
            JwtToken = null;
            ClearCurrentTable();
        }

        private static string FindSeatCards(List<HandParticipantDto> seats, string username)
        {
            for (int i = 0; i < seats.Count; i++)
            {
                var seat = seats[i];
                if (seat != null && string.Equals(seat.PlayerUsername, username, StringComparison.Ordinal))
                {
                    return seat.HoleCards;
                }
            }

            return null;
        }
    }
}
