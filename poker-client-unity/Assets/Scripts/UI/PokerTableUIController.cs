using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PokerGame.Client.UI
{
    /// <summary>
    /// Top-level facade coordinating the 3-zone dynamic minimalist poker UI.
    /// Strictly decoupled from core game rules and networking via clean methods and C# events.
    /// </summary>
    public class PokerTableUIController : MonoBehaviour
    {
        [Header("Zone Controllers")]
        [SerializeField] private DynamicZoneLayout zoneLayout;
        [SerializeField] private TopDeckZoneView topDeckZone;
        [SerializeField] private MiddleRingZoneView middleRingZone;
        [SerializeField] private BottomSwipeActionView bottomActionZone;
        [SerializeField] private PocketCardSwipeHandler swipeHandler;

        [Header("Initial & Preview Settings")]
        [SerializeField] private PokerUIPhase initialPhase = PokerUIPhase.Deal;
        [SerializeField] private bool loadMockupSampleCardsOnStart = true;
        [SerializeField] private bool enableDebugHotkeys = true;

        private int _debugActivePlayerIndex;

        public PokerUIPhase CurrentPhase => zoneLayout != null ? zoneLayout.CurrentPhase : initialPhase;

        public event Action OnFoldAction;
        public event Action OnCallAction;
        public event Action OnRaiseAction;

        private void Awake()
        {
            if (swipeHandler != null)
            {
                swipeHandler.OnSwipeCommitted += HandleSwipeCommitted;
            }
        }

        private void Start()
        {
            if (loadMockupSampleCardsOnStart)
            {
                ResetCards();
            }

            SetPhaseInternal(initialPhase, true);
            SetActivePlayer(0);
        }

        private void Update()
        {
            if (!enableDebugHotkeys) return;

            if (WasKeyPressed(1))
            {
                SetPhase(PokerUIPhase.Deal);
                PlayDealAnimation();
            }
            else if (WasKeyPressed(2))
            {
                SetPhase(PokerUIPhase.PlayersTurn);
                _debugActivePlayerIndex = (_debugActivePlayerIndex + 1) % 6;
                SetActivePlayer(_debugActivePlayerIndex);
            }
            else if (WasKeyPressed(3))
            {
                SetPhase(PokerUIPhase.YourTurn);
                if (bottomActionZone != null)
                {
                    bottomActionZone.ResetPocketCardsTransform();
                }
            }
            else if (WasResetKeyPressed())
            {
                ResetCards();
            }
        }

        private void OnDestroy()
        {
            if (swipeHandler != null)
            {
                swipeHandler.OnSwipeCommitted -= HandleSwipeCommitted;
            }
        }

        #region Public Decoupled UI API

        public void SetPhase(PokerUIPhase phase)
        {
            SetPhaseInternal(phase, false);
        }

        public void SetCommunityCards(IReadOnlyList<PokerCardData> cards)
        {
            if (topDeckZone != null)
            {
                topDeckZone.SetCommunityCards(cards);
            }
        }

        public void ClearCommunityCards()
        {
            if (topDeckZone != null)
            {
                topDeckZone.ClearCommunityCards();
            }
        }

        public void SetPocketCards(PokerCardData card1, PokerCardData card2)
        {
            if (bottomActionZone != null)
            {
                bottomActionZone.SetPocketCards(card1, card2);
            }
        }

        public void ClearPocketCards()
        {
            if (bottomActionZone != null)
            {
                bottomActionZone.ClearPocketCards();
            }
        }

        public void SetActivePlayer(int seatIndex)
        {
            _debugActivePlayerIndex = seatIndex;
            if (middleRingZone != null)
            {
                middleRingZone.SetActivePlayer(seatIndex);
            }
        }

        public void SetPlayerFolded(int seatIndex, bool folded)
        {
            if (middleRingZone != null)
            {
                middleRingZone.SetPlayerFolded(seatIndex, folded);
            }
        }

        public void SetPlayerLabel(int seatIndex, string label)
        {
            if (middleRingZone != null)
            {
                middleRingZone.SetPlayerLabel(seatIndex, label);
            }
        }

        public void ResetPlayerFoldStates()
        {
            if (middleRingZone != null)
            {
                middleRingZone.ResetFoldStates();
            }
        }

        public void PlayDealAnimation()
        {
            if (topDeckZone != null)
            {
                topDeckZone.PlayDealAnimation();
            }
        }

        /// <summary>
        /// Restores the sample cards shown in the reference mockup (J♥ Q♣ K♠ A♦ 2♥ and A♠ K♥).
        /// </summary>
        [ContextMenu("Reset Demo Cards")]
        public void ResetCards()
        {
            var sampleCommunity = new List<PokerCardData>
            {
                new PokerCardData(11, PokerSuit.Hearts),
                new PokerCardData(12, PokerSuit.Clubs),
                new PokerCardData(13, PokerSuit.Spades),
                new PokerCardData(14, PokerSuit.Diamonds),
                new PokerCardData(2, PokerSuit.Hearts)
            };

            SetCommunityCards(sampleCommunity);
            SetPocketCards(
                new PokerCardData(14, PokerSuit.Spades),
                new PokerCardData(13, PokerSuit.Hearts));
            ResetPlayerFoldStates();

            if (bottomActionZone != null)
            {
                bottomActionZone.ResetPocketCardsTransform();
            }
        }

        [ContextMenu("Phase: Deal")]
        private void ContextDeal() => SetPhase(PokerUIPhase.Deal);

        [ContextMenu("Phase: PlayersTurn")]
        private void ContextPlayersTurn() => SetPhase(PokerUIPhase.PlayersTurn);

        [ContextMenu("Phase: YourTurn")]
        private void ContextYourTurn() => SetPhase(PokerUIPhase.YourTurn);

        #endregion

        private void SetPhaseInternal(PokerUIPhase phase, bool instant)
        {
            float duration = zoneLayout != null ? zoneLayout.TransitionDuration : 0.42f;

            if (zoneLayout != null)
            {
                zoneLayout.SetPhase(phase, instant);
            }

            if (topDeckZone != null)
            {
                topDeckZone.SetExpanded(phase == PokerUIPhase.Deal, duration, instant);
            }

            if (middleRingZone != null)
            {
                middleRingZone.SetExpanded(phase == PokerUIPhase.PlayersTurn, duration, instant);
            }

            if (bottomActionZone != null)
            {
                bottomActionZone.SetExpanded(phase == PokerUIPhase.YourTurn, duration, instant);
            }
        }

        private void HandleSwipeCommitted(SwipeActionTarget target)
        {
            switch (target)
            {
                case SwipeActionTarget.Fold:
                    Debug.Log("[PokerTableUI] Swipe committed: FOLD");
                    OnFoldAction?.Invoke();
                    break;
                case SwipeActionTarget.Call:
                    Debug.Log("[PokerTableUI] Swipe committed: CALL");
                    OnCallAction?.Invoke();
                    break;
                case SwipeActionTarget.Raise:
                    Debug.Log("[PokerTableUI] Swipe committed: RAISE");
                    OnRaiseAction?.Invoke();
                    break;
            }
        }

        private static bool WasKeyPressed(int digit)
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current == null) return false;
            return digit switch
            {
                1 => Keyboard.current.digit1Key.wasPressedThisFrame,
                2 => Keyboard.current.digit2Key.wasPressedThisFrame,
                3 => Keyboard.current.digit3Key.wasPressedThisFrame,
                _ => false
            };
#else
            return digit switch
            {
                1 => Input.GetKeyDown(KeyCode.Alpha1),
                2 => Input.GetKeyDown(KeyCode.Alpha2),
                3 => Input.GetKeyDown(KeyCode.Alpha3),
                _ => false
            };
#endif
        }

        private static bool WasResetKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.R);
#endif
        }
    }
}
