using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace PokerGame.Client.UI
{
    /// <summary>
    /// Smoothly animates the vertical height ratios of the 3 stacked zones using LayoutElement.flexibleHeight
    /// and DOTween Ease.OutCubic interpolation.
    /// </summary>
    public class DynamicZoneLayout : MonoBehaviour
    {
        [Header("Zone Layout Elements")]
        [SerializeField] private RectTransform zonesContainer;
        [SerializeField] private LayoutElement topZoneLayout;
        [SerializeField] private LayoutElement middleZoneLayout;
        [SerializeField] private LayoutElement bottomZoneLayout;

        [Header("Height Ratios (Active ~54-58%, Inactive ~20-24%)")]
        [SerializeField] private Vector3 dealRatios = new Vector3(0.54f, 0.23f, 0.23f);
        [SerializeField] private Vector3 playersTurnRatios = new Vector3(0.20f, 0.56f, 0.24f);
        [SerializeField] private Vector3 yourTurnRatios = new Vector3(0.20f, 0.22f, 0.58f);

        [Header("Transition Timing")]
        [SerializeField] private float transitionDuration = 0.42f;
        [SerializeField] private Ease transitionEase = Ease.OutCubic;

        private Tween _activeTween;
        private PokerUIPhase _currentPhase = PokerUIPhase.Deal;

        public PokerUIPhase CurrentPhase => _currentPhase;
        public float TransitionDuration => transitionDuration;

        public event Action<PokerUIPhase> OnPhaseChanged;

        public void SetPhase(PokerUIPhase phase, bool instant = false)
        {
            _currentPhase = phase;
            Vector3 target = GetTargetRatios(phase);

            _activeTween?.Kill();

            if (instant || !Application.isPlaying)
            {
                ApplyRatios(target);
                OnPhaseChanged?.Invoke(phase);
                return;
            }

            Vector3 start = new Vector3(
                topZoneLayout != null ? topZoneLayout.flexibleHeight : target.x,
                middleZoneLayout != null ? middleZoneLayout.flexibleHeight : target.y,
                bottomZoneLayout != null ? bottomZoneLayout.flexibleHeight : target.z);

            float t = 0f;
            _activeTween = DOTween.To(() => t, val =>
            {
                t = val;
                ApplyRatios(Vector3.LerpUnclamped(start, target, val));
            }, 1f, transitionDuration)
            .SetEase(transitionEase);

            OnPhaseChanged?.Invoke(phase);
        }

        private Vector3 GetTargetRatios(PokerUIPhase phase)
        {
            return phase switch
            {
                PokerUIPhase.Deal => dealRatios,
                PokerUIPhase.PlayersTurn => playersTurnRatios,
                PokerUIPhase.YourTurn => yourTurnRatios,
                _ => dealRatios
            };
        }

        private void ApplyRatios(Vector3 ratios)
        {
            if (topZoneLayout != null) topZoneLayout.flexibleHeight = Mathf.Max(0.05f, ratios.x);
            if (middleZoneLayout != null) middleZoneLayout.flexibleHeight = Mathf.Max(0.05f, ratios.y);
            if (bottomZoneLayout != null) bottomZoneLayout.flexibleHeight = Mathf.Max(0.05f, ratios.z);

            if (zonesContainer != null)
            {
                LayoutRebuilder.MarkLayoutForRebuild(zonesContainer);
            }
        }

        private void OnDestroy()
        {
            _activeTween?.Kill();
        }
    }
}
