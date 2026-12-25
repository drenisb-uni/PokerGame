using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PokerGame.Client.UI
{
    /// <summary>
    /// Handles touch and mouse drag gestures on the player's 2 fanned pocket cards.
    /// Active only during YourTurn:
    ///   Drag Left  -> Fold
    ///   Drag Up    -> Call
    ///   Drag Right -> Raise
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [RequireComponent(typeof(CanvasGroup))]
    public class PocketCardSwipeHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Header("References")]
        [SerializeField] private BottomSwipeActionView bottomZoneView;
        [SerializeField] private RectTransform dragSpaceRect;

        [Header("Gesture Tuning")]
        [SerializeField] private float previewThreshold = 32f;
        [SerializeField] private float commitThreshold = 145f;
        [SerializeField] private float maxVisualOffset = 260f;
        [SerializeField] private float rotationSensitivity = 0.055f;
        [SerializeField] private float maxTiltAngle = 22f;

        private RectTransform _rect;
        private CanvasGroup _canvasGroup;
        private Vector2 _dragStartLocal;
        private Vector2 _restPos;
        private float _restScale = 1f;
        private bool _isInteractable;
        private bool _isDragging;
        private bool _isCommitting;
        private Sequence _activeSequence;

        public bool IsDragging => _isDragging;
        public bool IsInteractable => _isInteractable;

        public event Action<SwipeActionTarget> OnTargetPreviewChanged;
        public event Action<SwipeActionTarget> OnSwipeCommitted;

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
            _canvasGroup = GetComponent<CanvasGroup>();
            if (dragSpaceRect == null && transform.parent != null)
            {
                dragSpaceRect = transform.parent as RectTransform;
            }
        }

        public void SetInteractable(bool interactable)
        {
            _isInteractable = interactable;
            if (!interactable && _isDragging)
            {
                _isDragging = false;
                SpringBackToRest();
            }

            if (_canvasGroup != null)
            {
                _canvasGroup.blocksRaycasts = interactable;
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!_isInteractable || _isCommitting || dragSpaceRect == null) return;

            _activeSequence?.Kill();
            _isDragging = true;

            _restPos = bottomZoneView != null ? bottomZoneView.PocketCardsRestPosition : _rect.anchoredPosition;
            _restScale = bottomZoneView != null ? bottomZoneView.PocketCardsRestScale : 1f;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                dragSpaceRect, eventData.position, eventData.pressEventCamera, out _dragStartLocal);

            _rect.DOScale(_restScale * 1.06f, 0.12f).SetEase(Ease.OutQuad);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isDragging || !_isInteractable || _isCommitting || dragSpaceRect == null) return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                dragSpaceRect, eventData.position, eventData.pressEventCamera, out Vector2 currentLocal);

            Vector2 rawDelta = currentLocal - _dragStartLocal;
            Vector2 clampedDelta = Vector2.ClampMagnitude(rawDelta, maxVisualOffset);

            _rect.anchoredPosition = _restPos + clampedDelta;
            float tiltZ = Mathf.Clamp(-clampedDelta.x * rotationSensitivity, -maxTiltAngle, maxTiltAngle);
            _rect.localRotation = Quaternion.Euler(0f, 0f, tiltZ);

            SwipeActionTarget target = ClassifyDirection(rawDelta, previewThreshold);
            OnTargetPreviewChanged?.Invoke(target);

            if (bottomZoneView != null)
            {
                bottomZoneView.HighlightTargetZone(target);
                bottomZoneView.UpdateSwipeTrail(target, clampedDelta);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_isDragging || dragSpaceRect == null) return;
            _isDragging = false;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                dragSpaceRect, eventData.position, eventData.pressEventCamera, out Vector2 currentLocal);

            Vector2 rawDelta = currentLocal - _dragStartLocal;
            SwipeActionTarget target = ClassifyDirection(rawDelta, commitThreshold);

            if (target != SwipeActionTarget.None && _isInteractable)
            {
                CommitSwipe(target);
            }
            else
            {
                SpringBackToRest();
            }
        }

        private void CommitSwipe(SwipeActionTarget target)
        {
            _isCommitting = true;
            _activeSequence?.Kill();

            Vector2 flyTarget = bottomZoneView != null
                ? bottomZoneView.GetFlyOutTarget(target)
                : _restPos + new Vector2(0f, 450f);

            float flyRot = target switch
            {
                SwipeActionTarget.Fold => 28f,
                SwipeActionTarget.Raise => -28f,
                _ => 0f
            };

            if (bottomZoneView != null)
            {
                bottomZoneView.HighlightTargetZone(target);
            }

            _activeSequence = DOTween.Sequence();
            _activeSequence.Append(_rect.DOAnchorPos(flyTarget, 0.28f).SetEase(Ease.InCubic));
            _activeSequence.Join(_rect.DOLocalRotate(new Vector3(0f, 0f, flyRot), 0.28f).SetEase(Ease.InCubic));
            if (_canvasGroup != null)
            {
                _activeSequence.Join(_canvasGroup.DOFade(0f, 0.24f));
            }
            _activeSequence.AppendCallback(() =>
            {
                if (bottomZoneView != null)
                {
                    bottomZoneView.HideSwipeTrail();
                    bottomZoneView.HighlightTargetZone(SwipeActionTarget.None);
                }
                OnSwipeCommitted?.Invoke(target);
            });
            // Smoothly return cards after brief beat so repeated swipes / previewing work cleanly.
            _activeSequence.AppendInterval(0.32f);
            _activeSequence.AppendCallback(() =>
            {
                _isCommitting = false;
                if (bottomZoneView != null)
                {
                    bottomZoneView.ResetPocketCardsTransform();
                    _rect.localScale = Vector3.one * (bottomZoneView.PocketCardsRestScale * 0.85f);
                    _rect.DOScale(bottomZoneView.PocketCardsRestScale, 0.24f).SetEase(Ease.OutBack);
                }
            });
        }

        private void SpringBackToRest()
        {
            _activeSequence?.Kill();

            if (bottomZoneView != null)
            {
                bottomZoneView.HideSwipeTrail();
                bottomZoneView.HighlightTargetZone(SwipeActionTarget.None);
            }

            OnTargetPreviewChanged?.Invoke(SwipeActionTarget.None);

            _activeSequence = DOTween.Sequence();
            _activeSequence.Append(_rect.DOAnchorPos(_restPos, 0.28f).SetEase(Ease.OutBack));
            _activeSequence.Join(_rect.DOLocalRotate(Vector3.zero, 0.24f).SetEase(Ease.OutBack));
            _activeSequence.Join(_rect.DOScale(_restScale, 0.24f).SetEase(Ease.OutCubic));
            if (_canvasGroup != null)
            {
                _activeSequence.Join(_canvasGroup.DOFade(1f, 0.16f));
            }
        }

        /// <summary>
        /// Classifies pointer delta vector into Fold (Left), Call (Up), Raise (Right), or None.
        /// Downward drags return None safely to prevent accidental folds.
        /// </summary>
        public static SwipeActionTarget ClassifyDirection(Vector2 delta, float minDistance)
        {
            if (delta.magnitude < minDistance)
            {
                return SwipeActionTarget.None;
            }

            float angleDeg = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

            if (angleDeg >= 48f && angleDeg <= 132f)
            {
                return SwipeActionTarget.Call;
            }

            if (angleDeg > 132f || angleDeg < -130f)
            {
                return SwipeActionTarget.Fold;
            }

            if (angleDeg > -50f && angleDeg < 48f)
            {
                return SwipeActionTarget.Raise;
            }

            return SwipeActionTarget.None;
        }

        private void OnDestroy()
        {
            _activeSequence?.Kill();
        }
    }
}
