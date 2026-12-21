using System.Collections.Generic;
using PokerGame.Client.Core.Models;
using PokerGame.Client.Core.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PokerGame.Client.View
{
    /// <summary>
    /// Controls a single physical seat widget (0..5) on the poker table.
    /// </summary>
    public class PlayerSeatUI : MonoBehaviour
    {
        private static readonly Color EmptySeatBg = new Color(0.11f, 0.14f, 0.19f, 0.72f);
        private static readonly Color OccupiedSeatBg = new Color(0.15f, 0.21f, 0.28f, 0.96f);
        private static readonly Color LocalSeatBg = new Color(0.14f, 0.27f, 0.24f, 0.98f);
        private static readonly Color CardFaceBg = new Color(0.12f, 0.15f, 0.20f, 1f);
        private static readonly Color CardBackBg = new Color(0.45f, 0.14f, 0.18f, 1f);
        private static readonly Color CardEmptyBg = new Color(0.08f, 0.10f, 0.13f, 0.45f);
        private static readonly Color TurnBorderColor = new Color(0.98f, 0.76f, 0.22f, 1f);
        private static readonly Color WinnerBorderColor = new Color(0.24f, 0.86f, 0.48f, 1f);

        [Header("Seat Panel")]
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image highlightBorder;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text seatLabelText;
        [SerializeField] private TMP_Text usernameText;
        [SerializeField] private TMP_Text chipsText;
        [SerializeField] private TMP_Text betText;
        [SerializeField] private TMP_Text actionText;

        [Header("Hole Cards")]
        [SerializeField] private Image card1Background;
        [SerializeField] private TMP_Text card1Text;
        [SerializeField] private Image card2Background;
        [SerializeField] private TMP_Text card2Text;

        public string CurrentUsername { get; private set; }
        public int SeatIndex { get; private set; }

        public void SetEmpty(int seatIndex)
        {
            SeatIndex = seatIndex;
            CurrentUsername = null;

            if (seatLabelText != null) seatLabelText.text = $"Seat {seatIndex + 1}";
            if (usernameText != null) usernameText.text = "Empty Seat";
            if (chipsText != null) chipsText.text = "-";
            if (betText != null) betText.text = string.Empty;
            if (actionText != null) actionText.text = string.Empty;
            if (backgroundImage != null) backgroundImage.color = EmptySeatBg;
            if (canvasGroup != null) canvasGroup.alpha = 0.75f;
            if (highlightBorder != null) highlightBorder.enabled = false;

            ClearHoleCards();
        }

        public void SetOccupied(HandParticipantDto dto, bool isLocalPlayer, bool isTurn, bool isFolded)
        {
            SeatIndex = dto.SeatIndex;
            CurrentUsername = dto.PlayerUsername;

            if (seatLabelText != null)
            {
                seatLabelText.text = isLocalPlayer ? $"Seat {dto.SeatIndex + 1} (YOU)" : $"Seat {dto.SeatIndex + 1}";
            }

            if (usernameText != null) usernameText.text = dto.PlayerUsername;
            if (backgroundImage != null) backgroundImage.color = isLocalPlayer ? LocalSeatBg : OccupiedSeatBg;

            UpdateChips(dto.StartChips, dto.EndChips);
            UpdateHoleCards(dto.HoleCards);
            SetTurnHighlight(isTurn);

            if (isFolded)
            {
                SetAction("FOLD", true);
            }
            else
            {
                if (canvasGroup != null) canvasGroup.alpha = 1f;
                if (actionText != null && actionText.text == "FOLD")
                {
                    actionText.text = string.Empty;
                }
            }
        }

        public void UpdateChips(int chips, int roundBet)
        {
            if (chipsText != null) chipsText.text = $"${chips:N0}";
            if (betText != null) betText.text = roundBet > 0 ? $"Bet: ${roundBet:N0}" : string.Empty;
        }

        public void UpdateHoleCards(string cardsToken)
        {
            if (CardParser.IsEmptyToken(cardsToken))
            {
                ClearHoleCards();
                return;
            }

            if (CardParser.IsHiddenToken(cardsToken))
            {
                SetCardSlot(card1Background, card1Text, CardBackBg, "??");
                SetCardSlot(card2Background, card2Text, CardBackBg, "??");
                return;
            }

            List<CardDto> parsed = CardParser.ParseCardsString(cardsToken);
            if (parsed.Count == 0)
            {
                ClearHoleCards();
                return;
            }

            if (parsed.Count >= 1)
            {
                SetCardSlot(card1Background, card1Text, CardFaceBg, CardParser.FormatRichCardLabel(parsed[0]));
            }
            else
            {
                SetCardSlot(card1Background, card1Text, CardEmptyBg, string.Empty);
            }

            if (parsed.Count >= 2)
            {
                SetCardSlot(card2Background, card2Text, CardFaceBg, CardParser.FormatRichCardLabel(parsed[1]));
            }
            else
            {
                SetCardSlot(card2Background, card2Text, CardEmptyBg, string.Empty);
            }
        }

        public void SetAction(string action, bool folded)
        {
            if (actionText != null)
            {
                actionText.text = string.IsNullOrWhiteSpace(action) ? string.Empty : action.ToUpperInvariant();
                actionText.color = folded ? new Color(1f, 0.45f, 0.45f) : new Color(0.95f, 0.85f, 0.45f);
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = folded ? 0.45f : 1f;
            }
        }

        public void SetTurnHighlight(bool isTurn)
        {
            if (highlightBorder == null) return;
            highlightBorder.enabled = isTurn;
            if (isTurn)
            {
                highlightBorder.color = TurnBorderColor;
            }
        }

        public void SetWinnerHighlight(bool isWinner)
        {
            if (highlightBorder == null) return;
            highlightBorder.enabled = isWinner;
            if (isWinner)
            {
                highlightBorder.color = WinnerBorderColor;
            }

            if (isWinner && actionText != null)
            {
                actionText.text = "WINNER";
                actionText.color = WinnerBorderColor;
            }
        }

        public void ResetForNewHand()
        {
            if (canvasGroup != null) canvasGroup.alpha = string.IsNullOrEmpty(CurrentUsername) ? 0.75f : 1f;
            if (actionText != null) actionText.text = string.Empty;
            if (betText != null) betText.text = string.Empty;
            if (highlightBorder != null) highlightBorder.enabled = false;
        }

        private void ClearHoleCards()
        {
            SetCardSlot(card1Background, card1Text, CardEmptyBg, string.Empty);
            SetCardSlot(card2Background, card2Text, CardEmptyBg, string.Empty);
        }

        private static void SetCardSlot(Image bg, TMP_Text label, Color bgColor, string text)
        {
            if (bg != null) bg.color = bgColor;
            if (label != null) label.text = text;
        }
    }
}
