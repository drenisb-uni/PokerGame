using DG.Tweening;
using PokerGame.Client.UI.Graphics;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PokerGame.Client.UI
{
    /// <summary>
    /// Minimalist Swiss-modern rounded playing card displaying crisp Rank + procedural Suit sprites,
    /// or the 4-quadrant geometric card back when face down.
    /// </summary>
    public class PokerCardView : MonoBehaviour
    {
        [SerializeField] private Image cardBackground;
        [SerializeField] private Image cardBorder;
        [SerializeField] private Image cardBackImage;
        [SerializeField] private GameObject faceGroup;
        [SerializeField] private TMP_Text rankText;
        [SerializeField] private Image smallSuitIcon;
        [SerializeField] private Image centerSuitIcon;

        private bool _hasCard;
        private bool _isFaceDown;
        private PokerCardData _cardData;
        private RectTransform _rect;

        public RectTransform RectTransform
        {
            get
            {
                if (_rect == null) _rect = GetComponent<RectTransform>();
                return _rect;
            }
        }

        public bool HasCard => _hasCard;
        public PokerCardData CardData => _cardData;

        private void Awake()
        {
            EnsureSpritesAssigned();
        }

        public void EnsureSpritesAssigned()
        {
            if (cardBackground != null && cardBackground.sprite == null)
            {
                cardBackground.sprite = PokerProceduralSprites.GetRoundedRect();
                cardBackground.type = Image.Type.Sliced;
            }

            if (cardBorder != null && cardBorder.sprite == null)
            {
                cardBorder.sprite = PokerProceduralSprites.GetRoundedRectOutline();
                cardBorder.type = Image.Type.Sliced;
            }

            if (cardBackImage != null && cardBackImage.sprite == null)
            {
                cardBackImage.sprite = PokerProceduralSprites.GetGeometricCardBack();
                cardBackImage.preserveAspect = false;
            }
        }

        public void SetCard(PokerCardData data, bool faceDown = false)
        {
            EnsureSpritesAssigned();
            _hasCard = true;
            _cardData = data;
            _isFaceDown = faceDown;

            if (cardBackground != null) cardBackground.color = PokerUITheme.CardWhite;
            if (cardBorder != null)
            {
                cardBorder.color = new Color(PokerUITheme.CardBorder.r, PokerUITheme.CardBorder.g, PokerUITheme.CardBorder.b, 0.75f);
            }

            Color suitColor = data.IsRed ? PokerUITheme.SuitRed : PokerUITheme.SuitDark;
            Sprite suitSprite = PokerProceduralSprites.GetSuitSprite(data.Suit);

            if (rankText != null)
            {
                rankText.text = data.RankLabel;
                rankText.color = suitColor;
            }

            if (smallSuitIcon != null)
            {
                smallSuitIcon.sprite = suitSprite;
                smallSuitIcon.color = suitColor;
            }

            if (centerSuitIcon != null)
            {
                centerSuitIcon.sprite = suitSprite;
                centerSuitIcon.color = suitColor;
            }

            ApplyFaceVisibility();
        }

        public void SetFaceDown(bool faceDown)
        {
            _isFaceDown = faceDown;
            ApplyFaceVisibility();
        }

        public void SetEmpty()
        {
            EnsureSpritesAssigned();
            _hasCard = false;
            _isFaceDown = false;

            if (cardBackground != null)
            {
                cardBackground.color = new Color(1f, 1f, 1f, 0.45f);
            }

            if (cardBorder != null)
            {
                cardBorder.color = new Color(PokerUITheme.CardBorder.r, PokerUITheme.CardBorder.g, PokerUITheme.CardBorder.b, 0.45f);
            }

            if (faceGroup != null) faceGroup.SetActive(false);
            if (cardBackImage != null) cardBackImage.gameObject.SetActive(false);
        }

        /// <summary>
        /// Performs a crisp horizontal flip reveal using DOTween.
        /// </summary>
        public Sequence PlayFlipReveal(float duration = 0.24f)
        {
            RectTransform rt = RectTransform;
            rt.DOKill();

            Sequence seq = DOTween.Sequence();
            seq.Append(rt.DOScaleX(0.04f, duration * 0.45f).SetEase(Ease.InQuad));
            seq.AppendCallback(() => SetFaceDown(false));
            seq.Append(rt.DOScaleX(rt.localScale.y > 0.01f ? rt.localScale.y : 1f, duration * 0.55f).SetEase(Ease.OutBack));
            return seq;
        }

        private void ApplyFaceVisibility()
        {
            if (faceGroup != null) faceGroup.SetActive(!_isFaceDown && _hasCard);
            if (cardBackImage != null) cardBackImage.gameObject.SetActive(_isFaceDown);
        }
    }
}
