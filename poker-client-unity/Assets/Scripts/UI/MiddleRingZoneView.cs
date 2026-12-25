using DG.Tweening;
using PokerGame.Client.UI.Graphics;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PokerGame.Client.UI
{
    [System.Serializable]
    public class MinimalPlayerNode
    {
        public RectTransform root;
        public Image avatarCircle;
        public Image turnRing;
        public Image turnGlow;
        public TMP_Text labelText;
        public CanvasGroup canvasGroup;
    }

    /// <summary>
    /// Middle Zone: Crisp procedural faceted geometric hexagon centerpiece surrounded by 6 minimalist
    /// circular player avatars (P1-P6), each with 5 purely decorative colored chip dots below.
    /// </summary>
    public class MiddleRingZoneView : MonoBehaviour
    {
        [Header("Centerpiece")]
        [SerializeField] private RectTransform hexagonContainer;
        [SerializeField] private Image centerGlowImage;

        [Header("6 Player Nodes (P1=TopRight, P2=Top, P3=BotRight, P4=Bottom, P5=BotLeft, P6=TopLeft)")]
        [SerializeField] private MinimalPlayerNode[] playerNodes = new MinimalPlayerNode[6];

        [Header("Layout Tuning")]
        [SerializeField] private Vector2 ringCenterOffset = new Vector2(0f, -24f);
        [SerializeField] private float expandedHexSize = 310f;
        [SerializeField] private float compactHexSize = 152f;
        [SerializeField] private Vector2 expandedRingRadii = new Vector2(330f, 265f);
        [SerializeField] private Vector2 compactRingRadii = new Vector2(248f, 84f);
        [SerializeField] private float expandedNodeScale = 1.0f;
        [SerializeField] private float compactNodeScale = 0.62f;

        // Angles in degrees: P1(30°), P2(90°), P3(-30°), P4(-90°), P5(-150°), P6(150°)
        private static readonly float[] SeatAnglesDeg = { 30f, 90f, -30f, -90f, -150f, 150f };

        private Tween _layoutTween;
        private Tween _ringRotateTween;
        private Tween _turnPulseTween;
        private Tween _centerGlowTween;
        private float _expandProgress;
        private int _activeSeatIndex = 0;

        private void Awake()
        {
            if (centerGlowImage != null && centerGlowImage.sprite == null)
            {
                centerGlowImage.sprite = PokerProceduralSprites.GetSoftGlow();
                centerGlowImage.color = new Color(PokerUITheme.ActiveTurnGlow.r, PokerUITheme.ActiveTurnGlow.g, PokerUITheme.ActiveTurnGlow.b, 0.55f);
            }

            SetActivePlayer(_activeSeatIndex);
        }

        public void SetExpanded(bool expanded, float duration = 0.42f, bool instant = false)
        {
            float target = expanded ? 1f : 0f;
            _layoutTween?.Kill();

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

        /// <summary>
        /// Highlights the active player (0..5 -> P1..P6) with an animated turn ring and soft hexagon glow.
        /// Pass -1 to clear active highlight.
        /// </summary>
        public void SetActivePlayer(int seatIndex)
        {
            _activeSeatIndex = seatIndex;
            _ringRotateTween?.Kill();
            _turnPulseTween?.Kill();
            _centerGlowTween?.Kill();

            for (int i = 0; i < playerNodes.Length; i++)
            {
                MinimalPlayerNode node = playerNodes[i];
                if (node == null) continue;

                bool isActive = i == seatIndex;
                if (node.turnRing != null)
                {
                    node.turnRing.gameObject.SetActive(isActive);
                    node.turnRing.rectTransform.localRotation = Quaternion.identity;
                    node.turnRing.rectTransform.localScale = Vector3.one;
                }

                if (node.turnGlow != null)
                {
                    node.turnGlow.gameObject.SetActive(isActive);
                }

                if (isActive && Application.isPlaying && node.turnRing != null)
                {
                    _ringRotateTween = node.turnRing.rectTransform
                        .DORotate(new Vector3(0f, 0f, -360f), 3.6f, RotateMode.FastBeyond360)
                        .SetEase(Ease.Linear)
                        .SetLoops(-1, LoopType.Restart);

                    _turnPulseTween = node.turnRing.rectTransform
                        .DOScale(1.12f, 0.72f)
                        .SetEase(Ease.InOutSine)
                        .SetLoops(-1, LoopType.Yoyo);
                }
            }

            if (centerGlowImage != null)
            {
                Color baseGlow = PokerUITheme.ActiveTurnGlow;
                bool hasActive = seatIndex >= 0 && seatIndex < playerNodes.Length;
                centerGlowImage.color = new Color(baseGlow.r, baseGlow.g, baseGlow.b, hasActive ? 0.58f : 0.16f);

                if (hasActive && Application.isPlaying)
                {
                    _centerGlowTween = centerGlowImage
                        .DOFade(0.82f, 0.9f)
                        .SetEase(Ease.InOutSine)
                        .SetLoops(-1, LoopType.Yoyo);
                }
            }
        }

        public void SetPlayerFolded(int seatIndex, bool folded)
        {
            if (seatIndex < 0 || seatIndex >= playerNodes.Length) return;
            var node = playerNodes[seatIndex];
            if (node?.canvasGroup != null)
            {
                node.canvasGroup.alpha = folded ? 0.38f : 1f;
            }
        }

        public void SetPlayerLabel(int seatIndex, string label)
        {
            if (seatIndex < 0 || seatIndex >= playerNodes.Length) return;
            var node = playerNodes[seatIndex];
            if (node?.labelText != null)
            {
                node.labelText.text = label;
            }
        }

        public void ResetFoldStates()
        {
            for (int i = 0; i < playerNodes.Length; i++)
            {
                SetPlayerFolded(i, false);
            }
        }

        private void ApplyLayout(float p)
        {
            if (hexagonContainer != null)
            {
                float size = Mathf.LerpUnclamped(compactHexSize, expandedHexSize, p);
                hexagonContainer.anchoredPosition = ringCenterOffset;
                hexagonContainer.sizeDelta = new Vector2(size, size);
            }

            if (centerGlowImage != null)
            {
                float glowSize = Mathf.LerpUnclamped(compactHexSize * 1.38f, expandedHexSize * 1.48f, p);
                centerGlowImage.rectTransform.anchoredPosition = ringCenterOffset;
                centerGlowImage.rectTransform.sizeDelta = new Vector2(glowSize, glowSize);
            }

            Vector2 radii = Vector2.LerpUnclamped(compactRingRadii, expandedRingRadii, p);
            float nodeScale = Mathf.LerpUnclamped(compactNodeScale, expandedNodeScale, p);

            for (int i = 0; i < playerNodes.Length; i++)
            {
                MinimalPlayerNode node = playerNodes[i];
                if (node == null || node.root == null) continue;

                float rad = SeatAnglesDeg[i % SeatAnglesDeg.Length] * Mathf.Deg2Rad;
                node.root.anchoredPosition = ringCenterOffset + new Vector2(Mathf.Cos(rad) * radii.x, Mathf.Sin(rad) * radii.y);
                node.root.localScale = Vector3.one * nodeScale;
            }
        }

        private void OnDestroy()
        {
            _layoutTween?.Kill();
            _ringRotateTween?.Kill();
            _turnPulseTween?.Kill();
            _centerGlowTween?.Kill();
        }
    }
}
