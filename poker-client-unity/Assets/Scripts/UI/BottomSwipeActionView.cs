using DG.Tweening;
using PokerGame.Client.UI.Graphics;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PokerGame.Client.UI
{
    /// <summary>
    /// Bottom Zone: 3 angled trapezoid color-blocked action regions (Coral Fold, Marigold Call, Cobalt Raise)
    /// framing the 2 fanned draggable pocket cards with directional ghost trail and zone pulse feedback.
    /// </summary>
    public class BottomSwipeActionView : MonoBehaviour
    {
        [Header("Action Regions")]
        [SerializeField] private RectTransform actionCanvasRect;
        [SerializeField] private AngledRegionGraphic foldRegion;
        [SerializeField] private AngledRegionGraphic callRegion;
        [SerializeField] private AngledRegionGraphic raiseRegion;

        [Header("Region Labels & Arrows")]
        [SerializeField] private RectTransform foldLabelGroup;
        [SerializeField] private RectTransform callLabelGroup;
        [SerializeField] private RectTransform raiseLabelGroup;
        [SerializeField] private TMP_Text foldLabelText;
        [SerializeField] private TMP_Text callLabelText;
        [SerializeField] private TMP_Text raiseLabelText;
        [SerializeField] private Image foldArrow;
        [SerializeField] private Image callArrow;
        [SerializeField] private Image raiseArrow;

        [Header("Pocket Cards & Swipe Feedback")]
        [SerializeField] private RectTransform pocketCardsGroup;
        [SerializeField] private PokerCardView pocketCard1;
        [SerializeField] private PokerCardView pocketCard2;
        [SerializeField] private PocketCardSwipeHandler swipeHandler;
        [SerializeField] private Image ghostCardImage;
        [SerializeField] private Image swipeTrailArrowImage;

        [Header("Layout Tuning")]
        [SerializeField] private Vector2 expandedCardsPos = new Vector2(0f, -110f);
        [SerializeField] private float expandedCardsScale = 1.0f;
        [SerializeField] private Vector2 compactCardsPos = new Vector2(0f, -55f);
        [SerializeField] private float compactCardsScale = 0.62f;

        private Tween _layoutTween;
        private Tween _trailTween;
        private float _expandProgress;
        private SwipeActionTarget _highlightedTarget = SwipeActionTarget.None;

        public Vector2 PocketCardsRestPosition =>
            Vector2.Lerp(compactCardsPos, expandedCardsPos, _expandProgress);

        public float PocketCardsRestScale =>
            Mathf.Lerp(compactCardsScale, expandedCardsScale, _expandProgress);

        public RectTransform PocketCardsGroup => pocketCardsGroup;

        private void Awake()
        {
            if (foldArrow != null && foldArrow.sprite == null) foldArrow.sprite = PokerProceduralSprites.GetArrowSprite(UIArrowDirection.Left);
            if (callArrow != null && callArrow.sprite == null) callArrow.sprite = PokerProceduralSprites.GetArrowSprite(UIArrowDirection.Up);
            if (raiseArrow != null && raiseArrow.sprite == null) raiseArrow.sprite = PokerProceduralSprites.GetArrowSprite(UIArrowDirection.Right);

            if (ghostCardImage != null)
            {
                ghostCardImage.sprite = PokerProceduralSprites.GetRoundedRect();
                ghostCardImage.type = Image.Type.Sliced;
                SetGhostVisible(false);
            }

            if (swipeTrailArrowImage != null)
            {
                swipeTrailArrowImage.sprite = PokerProceduralSprites.GetArrowSprite(UIArrowDirection.CurvedDeal);
                swipeTrailArrowImage.gameObject.SetActive(false);
            }

            ApplyRegionColors(SwipeActionTarget.None, true);
        }

        public void SetExpanded(bool expanded, float duration = 0.42f, bool instant = false)
        {
            float target = expanded ? 1f : 0f;
            _layoutTween?.Kill();

            if (swipeHandler != null)
            {
                swipeHandler.SetInteractable(expanded);
            }

            if (!expanded)
            {
                HighlightTargetZone(SwipeActionTarget.None);
                HideSwipeTrail();
            }

            if (instant || !Application.isPlaying)
            {
                _expandProgress = target;
                ApplyLayout(_expandProgress);
                return;
            }

            float start = _expandProgress;
            _layoutTween = DOTween.To(() => start, val =>
            {
                start = val;
                _expandProgress = val;
                ApplyLayout(val);
            }, target, duration)
            .SetEase(Ease.OutCubic);
        }

        public void SetPocketCards(PokerCardData c1, PokerCardData c2)
        {
            if (pocketCard1 != null) pocketCard1.SetCard(c1, false);
            if (pocketCard2 != null) pocketCard2.SetCard(c2, false);
        }

        public void ClearPocketCards()
        {
            if (pocketCard1 != null) pocketCard1.SetEmpty();
            if (pocketCard2 != null) pocketCard2.SetEmpty();
        }

        public void ResetPocketCardsTransform()
        {
            if (pocketCardsGroup == null) return;
            pocketCardsGroup.DOKill();
            pocketCardsGroup.anchoredPosition = PocketCardsRestPosition;
            pocketCardsGroup.localRotation = Quaternion.identity;
            pocketCardsGroup.localScale = Vector3.one * PocketCardsRestScale;

            var cg = pocketCardsGroup.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = 1f;

            HideSwipeTrail();
            HighlightTargetZone(SwipeActionTarget.None);
        }

        public void HighlightTargetZone(SwipeActionTarget target)
        {
            if (_highlightedTarget == target) return;
            _highlightedTarget = target;
            ApplyRegionColors(target, false);
        }

        public void UpdateSwipeTrail(SwipeActionTarget target, Vector2 cardOffset)
        {
            if (target == SwipeActionTarget.None || cardOffset.magnitude < 38f)
            {
                HideSwipeTrail();
                return;
            }

            Color glowColor = target switch
            {
                SwipeActionTarget.Fold => PokerUITheme.FoldRedBright,
                SwipeActionTarget.Call => PokerUITheme.CallYellowBright,
                SwipeActionTarget.Raise => PokerUITheme.RaiseBlueBright,
                _ => Color.white
            };

            if (ghostCardImage != null)
            {
                SetGhostVisible(true);
                ghostCardImage.rectTransform.anchoredPosition = PocketCardsRestPosition + cardOffset * 1.28f;
                ghostCardImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(-cardOffset.x * 0.055f, -24f, 24f));
                ghostCardImage.color = new Color(glowColor.r, glowColor.g, glowColor.b, 0.34f);
            }

            if (swipeTrailArrowImage != null)
            {
                swipeTrailArrowImage.gameObject.SetActive(true);
                float angle = Mathf.Atan2(cardOffset.y, cardOffset.x) * Mathf.Rad2Deg;
                swipeTrailArrowImage.rectTransform.anchoredPosition = PocketCardsRestPosition + cardOffset.normalized * 175f;
                swipeTrailArrowImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle - 22f);
                swipeTrailArrowImage.color = new Color(1f, 1f, 1f, 0.85f);
            }
        }

        public void HideSwipeTrail()
        {
            _trailTween?.Kill();
            SetGhostVisible(false);
            if (swipeTrailArrowImage != null) swipeTrailArrowImage.gameObject.SetActive(false);
        }

        public Vector2 GetFlyOutTarget(SwipeActionTarget target)
        {
            return target switch
            {
                SwipeActionTarget.Fold => new Vector2(-680f, 20f),
                SwipeActionTarget.Call => new Vector2(0f, 640f),
                SwipeActionTarget.Raise => new Vector2(680f, 20f),
                _ => PocketCardsRestPosition
            };
        }

        private void ApplyLayout(float p)
        {
            if (pocketCardsGroup != null && (swipeHandler == null || !swipeHandler.IsDragging))
            {
                pocketCardsGroup.anchoredPosition = Vector2.LerpUnclamped(compactCardsPos, expandedCardsPos, p);
                float scale = Mathf.LerpUnclamped(compactCardsScale, expandedCardsScale, p);
                pocketCardsGroup.localScale = Vector3.one * scale;
            }

            bool showExpandedText = p > 0.45f;
            if (foldLabelText != null) foldLabelText.text = showExpandedText ? "SWIPE TO\nFOLD" : "FOLD";
            if (callLabelText != null) callLabelText.text = showExpandedText ? "SWIPE TO\nCALL" : "CALL";
            if (raiseLabelText != null) raiseLabelText.text = showExpandedText ? "SWIPE TO\nRAISE" : "RAISE";

            if (foldLabelGroup != null)
            {
                foldLabelGroup.anchoredPosition = Vector2.LerpUnclamped(new Vector2(-375f, 0f), new Vector2(-385f, -30f), p);
                foldLabelGroup.localScale = Vector3.one * Mathf.LerpUnclamped(0.88f, 1.0f, p);
            }

            if (callLabelGroup != null)
            {
                callLabelGroup.anchoredPosition = Vector2.LerpUnclamped(new Vector2(0f, 62f), new Vector2(0f, 235f), p);
                callLabelGroup.localScale = Vector3.one * Mathf.LerpUnclamped(0.88f, 1.0f, p);
            }

            if (raiseLabelGroup != null)
            {
                raiseLabelGroup.anchoredPosition = Vector2.LerpUnclamped(new Vector2(375f, 0f), new Vector2(385f, -30f), p);
                raiseLabelGroup.localScale = Vector3.one * Mathf.LerpUnclamped(0.88f, 1.0f, p);
            }
        }

        private void ApplyRegionColors(SwipeActionTarget target, bool instant)
        {
            Color foldCol = target == SwipeActionTarget.Fold ? PokerUITheme.FoldRedBright : PokerUITheme.FoldRed;
            Color callCol = target == SwipeActionTarget.Call ? PokerUITheme.CallYellowBright : PokerUITheme.CallYellow;
            Color raiseCol = target == SwipeActionTarget.Raise ? PokerUITheme.RaiseBlueBright : PokerUITheme.RaiseBlue;

            TweenGraphic(foldRegion, foldCol, foldLabelGroup, target == SwipeActionTarget.Fold, instant);
            TweenGraphic(callRegion, callCol, callLabelGroup, target == SwipeActionTarget.Call, instant);
            TweenGraphic(raiseRegion, raiseCol, raiseLabelGroup, target == SwipeActionTarget.Raise, instant);
        }

        private static void TweenGraphic(Graphic region, Color targetColor, RectTransform labelGroup, bool pulse, bool instant)
        {
            if (region != null)
            {
                region.DOKill();
                if (instant || !Application.isPlaying)
                {
                    region.color = targetColor;
                }
                else
                {
                    region.DOColor(targetColor, 0.16f).SetEase(Ease.OutQuad);
                }
            }

            if (labelGroup != null && Application.isPlaying)
            {
                float targetScale = pulse ? 1.12f : 1.0f;
                labelGroup.DOScale(targetScale, 0.16f).SetEase(Ease.OutBack);
            }
        }

        private void SetGhostVisible(bool visible)
        {
            if (ghostCardImage != null) ghostCardImage.gameObject.SetActive(visible);
        }

        private void OnDestroy()
        {
            _layoutTween?.Kill();
            _trailTween?.Kill();
        }
    }
}
