using System;
using System.IO;
using PokerGame.Client.UI;
using PokerGame.Client.UI.Adapters;
using PokerGame.Client.UI.Graphics;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PokerGame.Client.Editor
{
    /// <summary>
    /// Builds procedural Swiss-modern UI sprites under Assets/UI/Sprites/, creates the reusable
    /// PokerTable3ZoneUI prefab under Assets/UI/Prefabs/, and saves the standalone sandbox preview
    /// scene Assets/Scenes/PokerUIPreview.unity without touching ProjectSettings or existing scenes.
    /// </summary>
    public static class Poker3ZoneUIBuilder
    {
        private const string UIRootFolder = "Assets/UI";
        private const string SpritesFolder = UIRootFolder + "/Sprites";
        private const string PrefabsFolder = UIRootFolder + "/Prefabs";
        private const string PrefabPath = PrefabsFolder + "/PokerTable3ZoneUI.prefab";
        private const string PreviewScenePath = "Assets/Scenes/PokerUIPreview.unity";

        private static TMP_FontAsset _font;
        private static Sprite _roundedRect;
        private static Sprite _roundedRectOutline;
        private static Sprite _circle;
        private static Sprite _circleOutline;
        private static Sprite _turnRing;
        private static Sprite _softGlow;
        private static Sprite _cardBack;
        private static Sprite _heart;
        private static Sprite _diamond;
        private static Sprite _club;
        private static Sprite _spade;
        private static Sprite _arrowLeft;
        private static Sprite _arrowUp;
        private static Sprite _arrowRight;
        private static Sprite _arrowCurved;

        [MenuItem("Poker/Build 3-Zone Mobile UI Preview")]
        public static void BuildPreviewSceneAndPrefab()
        {
            EnsureFolders();
            LoadTmpFont();
            GenerateAndImportSprites();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            if (Camera.main != null)
            {
                Camera.main.backgroundColor = PokerUITheme.CanvasBackground;
            }
            CreateEventSystem();

            Canvas canvas = CreateMobilePortraitCanvas("Poker3ZoneCanvas");
            PokerTableUIController controller = BuildPokerTableRoot(canvas.transform);

            // Attach thin decoupled network adapter (disabled by default for offline preview)
            var adapter = controller.gameObject.AddComponent<PokerTableNetworkAdapter>();
            var adapterSo = new SerializedObject(adapter);
            adapterSo.FindProperty("tableUI").objectReferenceValue = controller;
            adapterSo.FindProperty("connectToLiveNetwork").boolValue = false;
            adapterSo.ApplyModifiedPropertiesWithoutUndo();

            // Save modular reusable prefab
            PrefabUtility.SaveAsPrefabAssetAndConnect(controller.gameObject, PrefabPath, InteractionMode.AutomatedAction);

            // Save standalone preview scene
            EditorSceneManager.SaveScene(scene, PreviewScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[Poker3ZoneUIBuilder] Created prefab '{PrefabPath}' and preview scene '{PreviewScenePath}'.");
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(UIRootFolder)) AssetDatabase.CreateFolder("Assets", "UI");
            if (!AssetDatabase.IsValidFolder(SpritesFolder)) AssetDatabase.CreateFolder(UIRootFolder, "Sprites");
            if (!AssetDatabase.IsValidFolder(PrefabsFolder)) AssetDatabase.CreateFolder(UIRootFolder, "Prefabs");
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
        }

        private static void LoadTmpFont()
        {
            _font = TMP_Settings.GetFontAsset();
            if (_font == null)
            {
                string[] guids = AssetDatabase.FindAssets("LiberationSans SDF t:TMP_FontAsset");
                if (guids.Length > 0)
                {
                    _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
                }
            }
        }

        private static void GenerateAndImportSprites()
        {
            _roundedRect = SaveSpriteAsset("RoundedRect", PokerProceduralSprites.GetRoundedRect(), true);
            _roundedRectOutline = SaveSpriteAsset("RoundedRectOutline", PokerProceduralSprites.GetRoundedRectOutline(), true);
            _circle = SaveSpriteAsset("Circle", PokerProceduralSprites.GetCircle(), false);
            _circleOutline = SaveSpriteAsset("CircleOutline", PokerProceduralSprites.GetCircleOutline(), false);
            _turnRing = SaveSpriteAsset("TurnRing", PokerProceduralSprites.GetTurnRing(), false);
            _softGlow = SaveSpriteAsset("SoftGlow", PokerProceduralSprites.GetSoftGlow(), false);
            _cardBack = SaveSpriteAsset("GeometricCardBack", PokerProceduralSprites.GetGeometricCardBack(), false);

            _heart = SaveSpriteAsset("Suit_Heart", PokerProceduralSprites.GetSuitSprite(PokerSuit.Hearts), false);
            _diamond = SaveSpriteAsset("Suit_Diamond", PokerProceduralSprites.GetSuitSprite(PokerSuit.Diamonds), false);
            _club = SaveSpriteAsset("Suit_Club", PokerProceduralSprites.GetSuitSprite(PokerSuit.Clubs), false);
            _spade = SaveSpriteAsset("Suit_Spade", PokerProceduralSprites.GetSuitSprite(PokerSuit.Spades), false);

            _arrowLeft = SaveSpriteAsset("Arrow_Left", PokerProceduralSprites.GetArrowSprite(UIArrowDirection.Left), false);
            _arrowUp = SaveSpriteAsset("Arrow_Up", PokerProceduralSprites.GetArrowSprite(UIArrowDirection.Up), false);
            _arrowRight = SaveSpriteAsset("Arrow_Right", PokerProceduralSprites.GetArrowSprite(UIArrowDirection.Right), false);
            _arrowCurved = SaveSpriteAsset("Arrow_CurvedDeal", PokerProceduralSprites.GetArrowSprite(UIArrowDirection.CurvedDeal), false);
        }

        private static Sprite SaveSpriteAsset(string name, Sprite runtimeSprite, bool nineSliced)
        {
            string path = $"{SpritesFolder}/{name}.png";
            byte[] pngBytes = runtimeSprite.texture.EncodeToPNG();
            File.WriteAllBytes(path, pngBytes);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.spriteBorder = nineSliced ? runtimeSprite.border : Vector4.zero;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Canvas CreateMobilePortraitCanvas(string name)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static void CreateEventSystem()
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            Type inputSystemType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSystemType != null)
            {
                esGo.AddComponent(inputSystemType);
            }
            else
            {
                esGo.AddComponent<StandaloneInputModule>();
            }
        }

        private static PokerTableUIController BuildPokerTableRoot(Transform canvasTransform)
        {
            // Full-screen crisp white backdrop
            RectTransform root = CreateRect("PokerTable3ZoneUI", canvasTransform);
            StretchFull(root, 0f);
            var bg = root.gameObject.AddComponent<Image>();
            bg.color = PokerUITheme.CanvasBackground;

            // Padded vertical stack holding the 3 rounded zones
            RectTransform stack = CreateRect("ZonesStack", root);
            StretchFull(stack, 0f);
            var vlg = stack.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(36, 36, 40, 40);
            vlg.spacing = 24f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            TopDeckZoneView topView = BuildTopZone(stack, out LayoutElement topLayout);
            MiddleRingZoneView midView = BuildMiddleZone(stack, out LayoutElement midLayout);
            BottomSwipeActionView botView = BuildBottomZone(stack, out LayoutElement botLayout, out PocketCardSwipeHandler swipeHandler);

            var dynamicLayout = root.gameObject.AddComponent<DynamicZoneLayout>();
            var layoutSo = new SerializedObject(dynamicLayout);
            layoutSo.FindProperty("zonesContainer").objectReferenceValue = stack;
            layoutSo.FindProperty("topZoneLayout").objectReferenceValue = topLayout;
            layoutSo.FindProperty("middleZoneLayout").objectReferenceValue = midLayout;
            layoutSo.FindProperty("bottomZoneLayout").objectReferenceValue = botLayout;
            layoutSo.ApplyModifiedPropertiesWithoutUndo();

            var controller = root.gameObject.AddComponent<PokerTableUIController>();
            var ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("zoneLayout").objectReferenceValue = dynamicLayout;
            ctrlSo.FindProperty("topDeckZone").objectReferenceValue = topView;
            ctrlSo.FindProperty("middleRingZone").objectReferenceValue = midView;
            ctrlSo.FindProperty("bottomActionZone").objectReferenceValue = botView;
            ctrlSo.FindProperty("swipeHandler").objectReferenceValue = swipeHandler;
            ctrlSo.FindProperty("initialPhase").enumValueIndex = (int)PokerUIPhase.Deal;
            ctrlSo.FindProperty("loadMockupSampleCardsOnStart").boolValue = true;
            ctrlSo.FindProperty("enableDebugHotkeys").boolValue = true;
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            // Apply crisp Edit-Mode preview state matching Screen 1 (Deal)
            topView.SetCommunityCards(new[]
            {
                new PokerCardData(11, PokerSuit.Hearts),
                new PokerCardData(12, PokerSuit.Clubs),
                new PokerCardData(13, PokerSuit.Spades),
                new PokerCardData(14, PokerSuit.Diamonds),
                new PokerCardData(2, PokerSuit.Hearts)
            });
            botView.SetPocketCards(
                new PokerCardData(14, PokerSuit.Spades),
                new PokerCardData(13, PokerSuit.Hearts));
            dynamicLayout.SetPhase(PokerUIPhase.Deal, true);
            topView.SetExpanded(true, 0f, true);
            midView.SetExpanded(false, 0f, true);
            botView.SetExpanded(false, 0f, true);
            midView.SetActivePlayer(0);

            return controller;
        }

        private static TopDeckZoneView BuildTopZone(Transform parent, out LayoutElement layoutElement)
        {
            RectTransform zone = CreateZoneContainer("TopZone", parent, out layoutElement, 0.54f);
            CreateZoneHeader(zone, "TOP ZONE");

            RectTransform content = CreateRect("TopContent", zone);
            StretchFull(content, 0f);
            content.gameObject.AddComponent<RectMask2D>();

            // Extras visible only when expanded (Deal arrow + "DEALING...")
            RectTransform extrasRt = CreateRect("DealingExtras", content);
            StretchFull(extrasRt, 0f);
            var extrasGroup = extrasRt.gameObject.AddComponent<CanvasGroup>();

            Image dealArrow = CreateSpriteImage("DealArrow", extrasRt, _arrowCurved, PokerUITheme.AccentBlue);
            SetCentered(dealArrow.rectTransform, new Vector2(-230f, 185f), new Vector2(140f, 110f));

            TMP_Text dealingLabel = CreateText("DealingStatusText", extrasRt, "DEALING...", 32, FontStyles.Bold, TextAlignmentOptions.Center, PokerUITheme.TextDark);
            SetCentered(dealingLabel.rectTransform, new Vector2(0f, -315f), new Vector2(460f, 52f));

            // Colorful Stacked Geometric Deck
            RectTransform deckGroup = CreateRect("DeckGroup", content);
            SetCentered(deckGroup, new Vector2(0f, 195f), new Vector2(180f, 252f));

            Image stackShadow2 = CreateSpriteImage("StackCard2", deckGroup, _roundedRect, new Color(0.88f, 0.92f, 0.95f, 1f), true);
            SetCentered(stackShadow2.rectTransform, new Vector2(0f, -12f), new Vector2(180f, 252f));
            Image stackShadow1 = CreateSpriteImage("StackCard1", deckGroup, _roundedRect, new Color(0.95f, 0.97f, 0.99f, 1f), true);
            SetCentered(stackShadow1.rectTransform, new Vector2(0f, -6f), new Vector2(180f, 252f));
            Image deckTop = CreateSpriteImage("DeckTopCard", deckGroup, _cardBack, Color.white);
            StretchFull(deckTop.rectTransform, 0f);

            // 5 Community Card Views
            var communityCards = new PokerCardView[5];
            for (int i = 0; i < 5; i++)
            {
                communityCards[i] = CreateCardWidget($"CommunityCard_{i + 1}", content, Vector2.zero, new Vector2(180f, 252f));
            }

            var view = zone.gameObject.AddComponent<TopDeckZoneView>();
            var so = new SerializedObject(view);
            so.FindProperty("contentRoot").objectReferenceValue = content;
            so.FindProperty("deckGroup").objectReferenceValue = deckGroup;
            so.FindProperty("deckTopCardImage").objectReferenceValue = deckTop;
            so.FindProperty("dealArrowImage").objectReferenceValue = dealArrow;
            so.FindProperty("dealingStatusText").objectReferenceValue = dealingLabel;
            so.FindProperty("dealingExtrasGroup").objectReferenceValue = extrasGroup;

            SerializedProperty arr = so.FindProperty("communityCards");
            arr.arraySize = 5;
            for (int i = 0; i < 5; i++)
            {
                arr.GetArrayElementAtIndex(i).objectReferenceValue = communityCards[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            return view;
        }

        private static MiddleRingZoneView BuildMiddleZone(Transform parent, out LayoutElement layoutElement)
        {
            RectTransform zone = CreateZoneContainer("MiddleZone", parent, out layoutElement, 0.23f);
            CreateZoneHeader(zone, "MIDDLE ZONE");

            RectTransform content = CreateRect("MiddleContent", zone);
            StretchFull(content, 0f);
            content.gameObject.AddComponent<RectMask2D>();

            // Soft golden radial glow behind centerpiece hexagon
            Image centerGlow = CreateSpriteImage(
                "CenterHexGlow",
                content,
                _softGlow,
                new Color(PokerUITheme.ActiveTurnGlow.r, PokerUITheme.ActiveTurnGlow.g, PokerUITheme.ActiveTurnGlow.b, 0.58f));
            SetCentered(centerGlow.rectTransform, new Vector2(0f, -24f), new Vector2(450f, 450f));

            // Crisp procedural faceted hexagon centerpiece
            RectTransform hexRt = CreateRect("FacetedHexagon", content);
            SetCentered(hexRt, new Vector2(0f, -24f), new Vector2(310f, 310f));
            var hexGraphic = hexRt.gameObject.AddComponent<FacetedHexagonGraphic>();
            hexGraphic.raycastTarget = false;

            // 6 Minimalist Player Nodes (P1-P6) with 5 purely decorative colored chip dots each
            var view = zone.gameObject.AddComponent<MiddleRingZoneView>();
            var so = new SerializedObject(view);
            so.FindProperty("hexagonContainer").objectReferenceValue = hexRt;
            so.FindProperty("centerGlowImage").objectReferenceValue = centerGlow;

            SerializedProperty nodesProp = so.FindProperty("playerNodes");
            nodesProp.arraySize = 6;

            for (int i = 0; i < 6; i++)
            {
                RectTransform nodeRoot = CreateRect($"PlayerNode_P{i + 1}", content);
                SetCentered(nodeRoot, Vector2.zero, new Vector2(140f, 152f));
                var cg = nodeRoot.gameObject.AddComponent<CanvasGroup>();

                Image turnGlow = CreateSpriteImage(
                    "TurnGlow",
                    nodeRoot,
                    _softGlow,
                    new Color(PokerUITheme.ActiveTurnGlow.r, PokerUITheme.ActiveTurnGlow.g, PokerUITheme.ActiveTurnGlow.b, 0.72f));
                SetCentered(turnGlow.rectTransform, new Vector2(0f, 18f), new Vector2(175f, 175f));

                Image turnRing = CreateSpriteImage("TurnRing", nodeRoot, _turnRing, PokerUITheme.AccentYellow);
                SetCentered(turnRing.rectTransform, new Vector2(0f, 18f), new Vector2(138f, 138f));

                Image avatar = CreateSpriteImage("AvatarCircle", nodeRoot, _circle, PokerUITheme.PlayerAvatarColors[i]);
                SetCentered(avatar.rectTransform, new Vector2(0f, 18f), new Vector2(106f, 106f));

                TMP_Text label = CreateText("Label", avatar.transform, $"P{i + 1}", 34, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
                StretchFull(label.rectTransform, 0f);

                // Row of 5 tiny purely decorative flat chip dots directly beneath avatar (NO numbers!)
                RectTransform dotsRow = CreateRect("DecorativeChipDots", nodeRoot);
                SetCentered(dotsRow, new Vector2(0f, -52f), new Vector2(126f, 22f));
                var hlg = dotsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 6f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;

                for (int d = 0; d < PokerUITheme.DecorativeChipColors.Length; d++)
                {
                    Image dot = CreateSpriteImage($"Dot_{d + 1}", dotsRow, _circle, PokerUITheme.DecorativeChipColors[d]);
                    dot.rectTransform.sizeDelta = new Vector2(19f, 19f);

                    // White chip dot gets a subtle grey border for crisp visibility on #E6F6F5
                    if (d == 0)
                    {
                        Image outline = CreateSpriteImage("Border", dot.transform, _circleOutline, PokerUITheme.WhiteChipBorder);
                        StretchFull(outline.rectTransform, 0f);
                    }
                }

                SerializedProperty nodeEl = nodesProp.GetArrayElementAtIndex(i);
                nodeEl.FindPropertyRelative("root").objectReferenceValue = nodeRoot;
                nodeEl.FindPropertyRelative("avatarCircle").objectReferenceValue = avatar;
                nodeEl.FindPropertyRelative("turnRing").objectReferenceValue = turnRing;
                nodeEl.FindPropertyRelative("turnGlow").objectReferenceValue = turnGlow;
                nodeEl.FindPropertyRelative("labelText").objectReferenceValue = label;
                nodeEl.FindPropertyRelative("canvasGroup").objectReferenceValue = cg;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static BottomSwipeActionView BuildBottomZone(
            Transform parent,
            out LayoutElement layoutElement,
            out PocketCardSwipeHandler swipeHandler)
        {
            RectTransform zone = CreateZoneContainer("BottomZone", parent, out layoutElement, 0.23f);
            CreateZoneHeader(zone, "BOTTOM ZONE");

            // Rounded action panel inset below the "BOTTOM ZONE" header
            RectTransform actionArea = CreateRect("ActionPanelMask", zone);
            StretchFull(actionArea, 18f);
            actionArea.offsetMax = new Vector2(-18f, -72f);

            var maskBg = actionArea.gameObject.AddComponent<Image>();
            maskBg.sprite = _roundedRect;
            maskBg.type = Image.Type.Sliced;
            maskBg.color = PokerUITheme.CardWhite; // crisp white diagonal divider lines peek through!
            var mask = actionArea.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;

            // 3 Angled trapezoid color-blocked regions
            AngledRegionGraphic foldRegion = CreateAngledRegion(
                "FoldRegion_Red",
                actionArea,
                PokerUITheme.FoldRed,
                new Vector2(0.00f, 0.00f), new Vector2(0.37f, 0.00f), new Vector2(0.24f, 1.00f), new Vector2(0.00f, 1.00f));

            AngledRegionGraphic callRegion = CreateAngledRegion(
                "CallRegion_Yellow",
                actionArea,
                PokerUITheme.CallYellow,
                new Vector2(0.388f, 0.00f), new Vector2(0.612f, 0.00f), new Vector2(0.742f, 1.00f), new Vector2(0.258f, 1.00f));

            AngledRegionGraphic raiseRegion = CreateAngledRegion(
                "RaiseRegion_Blue",
                actionArea,
                PokerUITheme.RaiseBlue,
                new Vector2(0.63f, 0.00f), new Vector2(1.00f, 0.00f), new Vector2(1.00f, 1.00f), new Vector2(0.76f, 1.00f));

            // Labels & crisp procedural arrows inside each region
            RectTransform foldGroup = CreateActionLabelGroup("FoldLabelGroup", actionArea, _arrowLeft, "FOLD", out TMP_Text foldText, out Image foldArrow);
            RectTransform callGroup = CreateActionLabelGroup("CallLabelGroup", actionArea, _arrowUp, "CALL", out TMP_Text callText, out Image callArrow);
            RectTransform raiseGroup = CreateActionLabelGroup("RaiseLabelGroup", actionArea, _arrowRight, "RAISE", out TMP_Text raiseText, out Image raiseArrow);

            // Drag feedback overlay (ghost card & curved glow arrow)
            Image ghostCard = CreateSpriteImage("SwipeGhostCard", actionArea, _roundedRect, new Color(1f, 1f, 1f, 0.35f), true);
            SetCentered(ghostCard.rectTransform, Vector2.zero, new Vector2(215f, 300f));
            ghostCard.gameObject.SetActive(false);

            Image trailArrow = CreateSpriteImage("SwipeTrailArrow", actionArea, _arrowCurved, Color.white);
            SetCentered(trailArrow.rectTransform, Vector2.zero, new Vector2(130f, 130f));
            trailArrow.gameObject.SetActive(false);

            // Draggable fanned pocket cards group (placed outside Mask so fly-out animation glides freely)
            RectTransform dragSpace = CreateRect("PocketCardsDragSpace", zone);
            StretchFull(dragSpace, 0f);

            RectTransform pocketGroup = CreateRect("PocketCardsGroup", dragSpace);
            SetCentered(pocketGroup, new Vector2(0f, -55f), new Vector2(360f, 310f));
            pocketGroup.gameObject.AddComponent<CanvasGroup>();

            // Invisible raycast target covering the fanned cards for smooth dragging
            var hitArea = pocketGroup.gameObject.AddComponent<Image>();
            hitArea.color = new Color(1f, 1f, 1f, 0.001f);
            hitArea.raycastTarget = true;

            PokerCardView pCard1 = CreateCardWidget("PocketCard_Left", pocketGroup, new Vector2(-68f, 8f), new Vector2(204f, 286f));
            pCard1.RectTransform.localRotation = Quaternion.Euler(0f, 0f, 11f);

            PokerCardView pCard2 = CreateCardWidget("PocketCard_Right", pocketGroup, new Vector2(68f, -10f), new Vector2(204f, 286f));
            pCard2.RectTransform.localRotation = Quaternion.Euler(0f, 0f, -10f);

            var view = zone.gameObject.AddComponent<BottomSwipeActionView>();
            swipeHandler = pocketGroup.gameObject.AddComponent<PocketCardSwipeHandler>();

            var handlerSo = new SerializedObject(swipeHandler);
            handlerSo.FindProperty("bottomZoneView").objectReferenceValue = view;
            handlerSo.FindProperty("dragSpaceRect").objectReferenceValue = dragSpace;
            handlerSo.ApplyModifiedPropertiesWithoutUndo();

            var so = new SerializedObject(view);
            so.FindProperty("actionCanvasRect").objectReferenceValue = actionArea;
            so.FindProperty("foldRegion").objectReferenceValue = foldRegion;
            so.FindProperty("callRegion").objectReferenceValue = callRegion;
            so.FindProperty("raiseRegion").objectReferenceValue = raiseRegion;
            so.FindProperty("foldLabelGroup").objectReferenceValue = foldGroup;
            so.FindProperty("callLabelGroup").objectReferenceValue = callGroup;
            so.FindProperty("raiseLabelGroup").objectReferenceValue = raiseGroup;
            so.FindProperty("foldLabelText").objectReferenceValue = foldText;
            so.FindProperty("callLabelText").objectReferenceValue = callText;
            so.FindProperty("raiseLabelText").objectReferenceValue = raiseText;
            so.FindProperty("foldArrow").objectReferenceValue = foldArrow;
            so.FindProperty("callArrow").objectReferenceValue = callArrow;
            so.FindProperty("raiseArrow").objectReferenceValue = raiseArrow;
            so.FindProperty("pocketCardsGroup").objectReferenceValue = pocketGroup;
            so.FindProperty("pocketCard1").objectReferenceValue = pCard1;
            so.FindProperty("pocketCard2").objectReferenceValue = pCard2;
            so.FindProperty("swipeHandler").objectReferenceValue = swipeHandler;
            so.FindProperty("ghostCardImage").objectReferenceValue = ghostCard;
            so.FindProperty("swipeTrailArrowImage").objectReferenceValue = trailArrow;
            so.ApplyModifiedPropertiesWithoutUndo();

            return view;
        }

        #region Builder Helpers

        private static RectTransform CreateZoneContainer(string name, Transform parent, out LayoutElement layout, float flexHeight)
        {
            RectTransform rt = CreateRect(name, parent);
            Image bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = _roundedRect;
            bg.type = Image.Type.Sliced;
            bg.color = PokerUITheme.ZoneCardBackground;
            bg.raycastTarget = false;

            Image border = CreateSpriteImage("Border", rt, _roundedRectOutline, PokerUITheme.ZoneCardBorder, true);
            StretchFull(border.rectTransform, 0f);

            layout = rt.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = 0f;
            layout.preferredHeight = 0f;
            layout.flexibleHeight = flexHeight;
            return rt;
        }

        private static void CreateZoneHeader(Transform zone, string title)
        {
            TMP_Text header = CreateText("ZoneHeader", zone, title, 28, FontStyles.Bold, TextAlignmentOptions.Left, PokerUITheme.TextDark);
            RectTransform rt = header.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(34f, -20f);
            rt.sizeDelta = new Vector2(-68f, 44f);
        }

        private static PokerCardView CreateCardWidget(string name, Transform parent, Vector2 anchoredPos, Vector2 size)
        {
            RectTransform rt = CreateRect(name, parent);
            SetCentered(rt, anchoredPos, size);

            Image bg = CreateSpriteImage("CardBg", rt, _roundedRect, PokerUITheme.CardWhite, true);
            StretchFull(bg.rectTransform, 0f);

            Image border = CreateSpriteImage("CardBorder", rt, _roundedRectOutline, new Color(PokerUITheme.CardBorder.r, PokerUITheme.CardBorder.g, PokerUITheme.CardBorder.b, 0.75f), true);
            StretchFull(border.rectTransform, 0f);

            RectTransform faceGroup = CreateRect("FaceGroup", rt);
            StretchFull(faceGroup, 0f);

            TMP_Text rank = CreateText("RankText", faceGroup, "A", 48, FontStyles.Bold, TextAlignmentOptions.TopLeft, PokerUITheme.SuitDark);
            rank.rectTransform.anchorMin = new Vector2(0f, 1f);
            rank.rectTransform.anchorMax = new Vector2(0.6f, 1f);
            rank.rectTransform.pivot = new Vector2(0f, 1f);
            rank.rectTransform.anchoredPosition = new Vector2(16f, -12f);
            rank.rectTransform.sizeDelta = new Vector2(0f, 60f);

            Image smallSuit = CreateSpriteImage("SmallSuitIcon", faceGroup, _spade, PokerUITheme.SuitDark);
            smallSuit.rectTransform.anchorMin = new Vector2(0f, 1f);
            smallSuit.rectTransform.anchorMax = new Vector2(0f, 1f);
            smallSuit.rectTransform.pivot = new Vector2(0f, 1f);
            smallSuit.rectTransform.anchoredPosition = new Vector2(18f, -68f);
            smallSuit.rectTransform.sizeDelta = new Vector2(32f, 32f);

            Image centerSuit = CreateSpriteImage("CenterSuitIcon", faceGroup, _spade, PokerUITheme.SuitDark);
            centerSuit.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            centerSuit.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            centerSuit.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            centerSuit.rectTransform.anchoredPosition = new Vector2(0f, -24f);
            centerSuit.rectTransform.sizeDelta = new Vector2(96f, 96f);

            Image backImg = CreateSpriteImage("CardBackImage", rt, _cardBack, Color.white);
            StretchFull(backImg.rectTransform, 0f);
            backImg.gameObject.SetActive(false);

            var cardView = rt.gameObject.AddComponent<PokerCardView>();
            var so = new SerializedObject(cardView);
            so.FindProperty("cardBackground").objectReferenceValue = bg;
            so.FindProperty("cardBorder").objectReferenceValue = border;
            so.FindProperty("cardBackImage").objectReferenceValue = backImg;
            so.FindProperty("faceGroup").objectReferenceValue = faceGroup.gameObject;
            so.FindProperty("rankText").objectReferenceValue = rank;
            so.FindProperty("smallSuitIcon").objectReferenceValue = smallSuit;
            so.FindProperty("centerSuitIcon").objectReferenceValue = centerSuit;
            so.ApplyModifiedPropertiesWithoutUndo();

            return cardView;
        }

        private static AngledRegionGraphic CreateAngledRegion(
            string name,
            Transform parent,
            Color color,
            Vector2 bl,
            Vector2 br,
            Vector2 tr,
            Vector2 tl)
        {
            RectTransform rt = CreateRect(name, parent);
            StretchFull(rt, 0f);
            var g = rt.gameObject.AddComponent<AngledRegionGraphic>();
            g.color = color;
            g.raycastTarget = false;
            g.SetNormalizedCorners(bl, br, tr, tl);
            return g;
        }

        private static RectTransform CreateActionLabelGroup(
            string name,
            Transform parent,
            Sprite arrowSprite,
            string text,
            out TMP_Text labelText,
            out Image arrowImg)
        {
            RectTransform group = CreateRect(name, parent);
            SetCentered(group, Vector2.zero, new Vector2(210f, 128f));

            var vlg = group.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;

            arrowImg = CreateSpriteImage("Arrow", group, arrowSprite, Color.white);
            arrowImg.rectTransform.sizeDelta = new Vector2(46f, 46f);

            labelText = CreateText("Label", group, text, 26, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            labelText.rectTransform.sizeDelta = new Vector2(200f, 70f);
            labelText.lineSpacing = -8f;
            return group;
        }

        private static Image CreateSpriteImage(string name, Transform parent, Sprite sprite, Color color, bool sliced = false)
        {
            RectTransform rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        private static TMP_Text CreateText(
            string name,
            Transform parent,
            string content,
            float fontSize,
            FontStyles style,
            TextAlignmentOptions alignment,
            Color color)
        {
            RectTransform rt = CreateRect(name, parent);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (_font != null) tmp.font = _font;
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.alignment = alignment;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static void SetCentered(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void StretchFull(RectTransform rt, float padding)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }

        #endregion
    }
}
