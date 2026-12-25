using UnityEngine;

namespace PokerGame.Client.UI
{
    public enum PokerUIPhase
    {
        Deal,
        PlayersTurn,
        YourTurn
    }

    public enum SwipeActionTarget
    {
        None,
        Fold,
        Call,
        Raise
    }

    public enum PokerSuit
    {
        Hearts,
        Diamonds,
        Clubs,
        Spades
    }

    [System.Serializable]
    public struct PokerCardData
    {
        public int Rank; // 2..14 (11=J, 12=Q, 13=K, 14=A)
        public PokerSuit Suit;

        public PokerCardData(int rank, PokerSuit suit)
        {
            Rank = rank;
            Suit = suit;
        }

        public bool IsRed => Suit == PokerSuit.Hearts || Suit == PokerSuit.Diamonds;

        public string RankLabel => Rank switch
        {
            14 => "A",
            13 => "K",
            12 => "Q",
            11 => "J",
            _ => Rank.ToString()
        };
    }

    /// <summary>
    /// Swiss-modern minimalist light-mode color palette and layout constants for the 3-zone poker UI.
    /// </summary>
    public static class PokerUITheme
    {
        // Surfaces & Typography
        public static readonly Color CanvasBackground = Hex("#FFFFFF");
        public static readonly Color ZoneCardBackground = Hex("#E6F6F5");
        public static readonly Color ZoneCardBorder = Hex("#D1ECEA");
        public static readonly Color CardWhite = Hex("#FFFFFF");
        public static readonly Color CardBorder = Hex("#CBD5E1");
        public static readonly Color TextDark = Hex("#141B24");
        public static readonly Color TextMuted = Hex("#475569");
        public static readonly Color SuitRed = Hex("#FF3B5C");
        public static readonly Color SuitDark = Hex("#1E293B");

        // Bottom Action Regions
        public static readonly Color FoldRed = Hex("#FF3B5C");
        public static readonly Color FoldRedBright = Hex("#FF5976");
        public static readonly Color CallYellow = Hex("#FFB800");
        public static readonly Color CallYellowBright = Hex("#FFC933");
        public static readonly Color RaiseBlue = Hex("#2563EB");
        public static readonly Color RaiseBlueBright = Hex("#4079F6");

        // Player Accent Palette
        public static readonly Color AccentBlue = Hex("#2563EB");
        public static readonly Color AccentYellow = Hex("#FFB800");
        public static readonly Color AccentViolet = Hex("#7C3AED");
        public static readonly Color AccentCoral = Hex("#FF3B5C");
        public static readonly Color AccentMint = Hex("#10B981");
        public static readonly Color ActiveTurnGlow = Hex("#FFD166");

        // Clockwise ring mapping: P1 (top-right), P2 (top), P3 (bottom-right), P4 (bottom), P5 (bottom-left), P6 (top-left)
        public static readonly Color[] PlayerAvatarColors =
        {
            AccentYellow, // P1
            AccentBlue,   // P2
            AccentViolet, // P3
            AccentCoral,  // P4
            AccentMint,   // P5
            AccentBlue    // P6
        };

        // 5 purely decorative flat chip dots beneath each player (no numeric values)
        public static readonly Color[] DecorativeChipColors =
        {
            Hex("#FFFFFF"), // White (paired with subtle grey border)
            AccentCoral,    // Coral Red
            AccentBlue,     // Cobalt Blue
            AccentMint,     // Mint Green
            AccentYellow    // Sunny Yellow
        };

        public static readonly Color WhiteChipBorder = Hex("#94A3B8");

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color color) ? color : Color.white;
        }
    }
}
