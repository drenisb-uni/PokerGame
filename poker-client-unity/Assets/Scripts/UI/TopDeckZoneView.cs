using System.Collections.Generic;
using DG.Tweening;
using PokerGame.Client.UI.Graphics;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PokerGame.Client.UI
{
    /// <summary>
    /// Top Zone: Deck &amp; 5 community cards.
    /// Smoothly transitions between Expanded (Deal active: big deck top-center + arrow + 5 cards below + "DEALING...")
    /// and Compact (single tight horizontal row with deck + 5 cards).
    /// </summary>
    public class TopDeckZoneView : MonoBehaviour
    {
        [Header("Elements")]
        [SerializeField] private RectTransform contentRoot;
        [SerializeField] private RectTransform deckGroup;
        [SerializeField] private Image deckTopCardImage;
        [SerializeField] private Image dealArrowImage;
        [SerializeField] private TMP_Text dealingStatusText;
        [SerializeField] private CanvasGroup dealingExtrasGroup;
        [SerializeField] private PokerCardView[] communityCards = new PokerCardView[5];

        [Header("Layout Tuning (Base Card 180x252)")]
        [SerializeField] private Vector2 expandedDeckPos = new Vector2(0f, 195f);
        [SerializeField] private float expandedDeckScale = 1.15f;
        [SerializeField] private float expandedCardsY = -125f;
        [SerializeField] private float expandedCardSpacing = 186f;
        [SerializeField] private float expandedCardScale = 0.94f;

        [SerializeField] private Vector2 compactDeckPos = new Vector2(-395f, -20f);
        [SerializeField] private float compactDeckScale = 0.68f;
        [SerializeField] private float compactCardsStartX = -238f;
        [SerializeField] private float compactCardsY = -20f;
        [SerializeField] private float compactCardSpacing = 158f;
        [SerializeField] private float compactCardScale = 0.72f;

        private Tween _layoutTween;
        private Tween _pulseTween;
        private Sequence _dealSequence;
        private float _expandProgress = 1f;

        private void Awake()
        {
            if (deckTopCardImage != null && deckTopCardImage.sprite == null)
            {
                deckTopCardImage.sprite = PokerProceduralSprites.GetGeometricCardBack();
            }

            if (dealArrowImage != null && dealArrowImage.sprite == null)
            {
                dealArrowImage.sprite = PokerProceduralSprites.GetArrowSprite(UIArrowDirection.CurvedDeal);
                dealArrowImage.color = PokerUITheme.AccentBlue;
            }
        }

        public void SetExpanded(bool expanded, float duration = 0.42f, bool instant = false)
        {
            float target = expanded ? 1f : 0f;
            _layoutTween?.Kill();
            _pulseTween?.Kill();

            if (instant || !Application.isPlaying)
            {
                _expandProgress = target;
                ApplyLayout(_expandProgress);
                UpdateStatusPulse(expanded);
                return;
            }

            float start = _expandProgress;
            _layoutTween = DOTween.To(() => start, val =>
            {
                start = val;
                _expandProgress = val;
                ApplyLayout(val);
            }, target, duration)
            .SetEase(Ease.OutCubic)
            .OnComplete(() => UpdateStatusPulse(expanded));
        }

        public void SetCommunityCards(IReadOnlyList<PokerCardData> cards)
        {
            for (int i = 0; i < communityCards.Length; i++)
            {
                if (communityCards[i] == null) continue;
                if (cards != null && i < cards.Count)
                {
                    communityCards[i].SetCard(cards[i], false);
                }
                else
                {
                    communityCards[i].SetEmpty();
                }
            }
        }

        public void ClearCommunityCards()
        {
            for (int i = 0; i < communityCards.Length; i++)
            {
                if (communityCards[i] != null)
                {
                    communityCards[i].SetEmpty();
                }
            }
        }

        /// <summary>
        /// Animates dealt cards flying sequentially from the geometric deck into the 5 community slots.
        /// </summary>
        public void PlayDealAnimation()
        {
            if (deckGroup == null) return;
            _dealSequence?.Kill();

            if (dealingStatusText != null) dealingStatusText.text = "DEALING...";

            _dealSequence = DOTween.Sequence();
            Vector2 deckPos = deckGroup.anchoredPosition;

            for (int i = 0; i < communityCards.Length; i++)
            {
                PokerCardView card = communityCards[i];
                if (card == null || !card.HasCard) continue;

                RectTransform rt = card.RectTransform;
                Vector2 slotPos = GetCardPosition(i, _expandProgress);
                float slotScale = Mathf.Lerp(compactCardScale, expandedCardScale, _expandProgress);

                int index = i;
                card.SetFaceDown(true);
                rt.anchoredPosition = deckPos;
                rt.localScale = Vector3.one * (slotScale * 0.65f);
                rt.localRotation = Quaternion.Euler(0f, 0f, -10f);

                float delay = index * 0.11f;
                _dealSequence.Insert(delay, rt.DOAnchorPos(slotPos, 0.32f).SetEase(Ease.OutCubic));
                _dealSequence.Insert(delay, rt.DOLocalRotate(Vector3.zero, 0.28f).SetEase(Ease.OutCubic));
                _dealSequence.Insert(delay, rt.DOScale(slotScale, 0.32f).SetEase(Ease.OutBack));
                _dealSequence.InsertCallback(delay + 0.18f, () => card.SetFaceDown(false));
            }
        }

        private void ApplyLayout(float p)
        {
            if (deckGroup != null)
            {
                deckGroup.anchoredPosition = Vector2.LerpUnclamped(compactDeckPos, expandedDeckPos, p);
                float dScale = Mathf.LerpUnclamped(compactDeckScale, expandedDeckScale, p);
                deckGroup.localScale = Vector3.one * dScale;
            }

            for (int i = 0; i < communityCards.Length; i++)
            {
                if (communityCards[i] == null) continue;
                RectTransform rt = communityCards[i].RectTransform;
                rt.anchoredPosition = GetCardPosition(i, p);
                float cScale = Mathf.LerpUnclamped(compactCardScale, expandedCardScale, p);
                rt.localScale = Vector3.one * cScale;
            }

            if (dealingExtrasGroup != null)
            {
                dealingExtrasGroup.alpha = Mathf.Clamp01((p - 0.3f) / 0.7f);
            }
        }

        private Vector2 GetCardPosition(int index, float p)
        {
            float expX = (index - 2) * expandedCardSpacing;
            Vector2 expPos = new Vector2(expX, expandedCardsY);

            float cmpX = compactCardsStartX + index * compactCardSpacing;
            Vector2 cmpPos = new Vector2(cmpX, compactCardsY);

            return Vector2.LerpUnclamped(cmpPos, expPos, p);
        }

        private void UpdateStatusPulse(bool expanded)
        {
            _pulseTween?.Kill();
            if (!expanded || dealingStatusText == null || !Application.isPlaying) return;

            _pulseTween = DOTween.To(
                () => dealingStatusText.alpha,
                a => dealingStatusText.alpha = a,
                0.45f,
                0.75f)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine);
        }

        private void OnDestroy()
        {
            _layoutTween?.Kill();
            _pulseTween?.Kill();
            _dealSequence?.Kill();
        }
    }
}
