using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using PokerGame.Client.Core.Models;

namespace PokerGame.Client.Core.Utils
{
    /// <summary>
    /// Parses all card representations produced by poker-server and poker-client:
    /// - JSON arrays of Card objects ({"value": 14, "suit": "Spades", "color": "Black"})
    /// - Dash tokens from snapshots ("14-S,10-H") or HOLE_CARDS_DEALT ("A-S,10-H"), optionally wrapped in brackets
    /// - Compact 2-char tokens ("As,Kh,Td")
    /// </summary>
    public static class CardParser
    {
        public static bool IsHiddenToken(string token)
        {
            return string.Equals(token?.Trim(), "HIDDEN", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsEmptyToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return true;
            string trimmed = token.Trim();
            return trimmed == "[]" || trimmed == "null";
        }

        public static bool HasVisibleCards(string token)
        {
            return !IsEmptyToken(token) && !IsHiddenToken(token) && ParseCardsString(token).Count > 0;
        }

        public static List<CardDto> ParseCardsFromJson(JToken cardsArray)
        {
            var cards = new List<CardDto>();
            if (cardsArray == null || cardsArray.Type != JTokenType.Array)
            {
                return cards;
            }

            foreach (var cardNode in cardsArray)
            {
                if (cardNode is not JObject obj) continue;

                JToken valueToken = obj["value"];
                JToken suitToken = obj["suit"];
                if (valueToken == null || suitToken == null) continue;

                int value = valueToken.Value<int>();
                string suit = suitToken.Value<string>();
                if (value >= 2 && value <= 14 && !string.IsNullOrWhiteSpace(suit))
                {
                    cards.Add(new CardDto(value, suit));
                }
            }

            return cards;
        }

        public static List<CardDto> ParseCardsString(string cardsStr)
        {
            var cards = new List<CardDto>();
            if (IsEmptyToken(cardsStr) || IsHiddenToken(cardsStr))
            {
                return cards;
            }

            string clean = cardsStr.Replace("[", string.Empty).Replace("]", string.Empty);
            string[] tokens = clean.Split(',', StringSplitOptions.RemoveEmptyEntries);

            foreach (string rawToken in tokens)
            {
                string token = rawToken.Trim();
                if (string.IsNullOrEmpty(token)) continue;

                CardDto parsed = token.Contains("-")
                    ? ParseDashToken(token)
                    : ParseCompactToken(token);

                if (parsed != null)
                {
                    cards.Add(parsed);
                }
            }

            return cards;
        }

        /// <summary>
        /// Formats a card into TMP-safe ASCII with rich text colors so glyphs always render in LiberationSans SDF.
        /// </summary>
        public static string FormatRichCardLabel(CardDto card)
        {
            if (card == null) return string.Empty;
            string hexColor = card.IsRed ? "#FF6B6B" : "#F8FAFC";
            return $"<color={hexColor}>{card.RankShort}-{card.SuitLetter}</color>";
        }

        private static CardDto ParseDashToken(string token)
        {
            string[] parts = token.Split('-');
            if (parts.Length != 2) return null;

            int value = ParseRank(parts[0].Trim());
            string suit = ParseSuit(parts[1].Trim());
            if (value == -1 || suit == null) return null;

            return new CardDto(value, suit);
        }

        private static CardDto ParseCompactToken(string token)
        {
            if (token.Length < 2) return null;

            string suitPart = token.Substring(token.Length - 1, 1);
            string rankPart = token.Substring(0, token.Length - 1);

            int value = ParseRank(rankPart);
            string suit = ParseSuit(suitPart);
            if (value == -1 || suit == null) return null;

            return new CardDto(value, suit);
        }

        private static int ParseRank(string rankToken)
        {
            if (string.IsNullOrWhiteSpace(rankToken)) return -1;

            switch (rankToken.ToUpperInvariant())
            {
                case "A": return 14;
                case "K": return 13;
                case "Q": return 12;
                case "J": return 11;
                case "T": return 10;
            }

            if (int.TryParse(rankToken, out int numeric) && numeric >= 2 && numeric <= 14)
            {
                return numeric;
            }

            return -1;
        }

        private static string ParseSuit(string suitToken)
        {
            if (string.IsNullOrWhiteSpace(suitToken)) return null;

            return char.ToUpperInvariant(suitToken[0]) switch
            {
                'H' => "Hearts",
                'D' => "Diamonds",
                'C' => "Clubs",
                'S' => "Spades",
                _ => null
            };
        }
    }
}
