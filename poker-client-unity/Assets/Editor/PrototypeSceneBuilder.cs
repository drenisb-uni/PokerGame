using System;
using System.IO;
using PokerGame.Client.Core.Services;
using PokerGame.Client.Core.Utils;
using PokerGame.Client.Networking;
using PokerGame.Client.View;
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
    /// Programmatically builds LoginScene, LobbyScene, and GameTableScene with uGUI + TextMeshPro,
    /// wires all serialized controller references, and registers the scenes in Unity Build Settings.
    /// </summary>
    public static class PrototypeSceneBuilder
    {
        private const string ScenesFolder = "Assets/Scenes";
        private const string LoginScenePath = ScenesFolder + "/LoginScene.unity";
        private const string LobbyScenePath = ScenesFolder + "/LobbyScene.unity";
        private const string GameTableScenePath = ScenesFolder + "/GameTableScene.unity";

        private static TMP_FontAsset _defaultFont;
        private static DefaultControls.Resources _uiResources;
        private static TMP_DefaultControls.Resources _tmpResources;

        [MenuItem("Poker/Build Prototype Scenes")]
        public static void BuildPrototypeScenes()
        {
            EnsureScenesDirectory();
            EnsureTmpEssentialResources();
            InitResources();

            BuildLoginScene();
            BuildLobbyScene();
            BuildGameTableScene();
            ConfigureBuildSettings();

            EditorSceneManager.OpenScene(LoginScenePath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[PrototypeSceneBuilder] Built LoginScene, LobbyScene, and GameTableScene and updated Build Settings.");
        }

        private static void EnsureScenesDirectory()
        {
            if (!AssetDatabase.IsValidFolder(ScenesFolder))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }
        }

        private static void EnsureTmpEssentialResources()
        {
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length == 0)
            {
                var uguiPkg = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui/package.json");
                string packageAsset = uguiPkg != null
                    ? Path.Combine(uguiPkg.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage")
                    : Path.GetFullPath("Library/PackageCache/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");

                if (File.Exists(packageAsset))
                {
                    AssetDatabase.ImportPackage(packageAsset, false);
                    AssetDatabase.Refresh();
                    Debug.Log("[PrototypeSceneBuilder] Imported TMP Essential Resources automatically.");
                }
                else
                {
                    Debug.LogWarning($"[PrototypeSceneBuilder] TMP Essential Resources package not found at: {packageAsset}");
                }
            }

            _defaultFont = TMP_Settings.GetFontAsset();
            if (_defaultFont == null)
            {
                string[] fontGuids = AssetDatabase.FindAssets("LiberationSans SDF t:TMP_FontAsset");
                if (fontGuids.Length == 0)
                {
                    fontGuids = AssetDatabase.FindAssets("t:TMP_FontAsset");
                }

                if (fontGuids.Length > 0)
                {
                    string path = AssetDatabase.GUIDToAssetPath(fontGuids[0]);
                    _defaultFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                }
            }
        }

        private static void InitResources()
        {
            Sprite standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            Sprite background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
            Sprite inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd");
            Sprite knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            Sprite checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
            Sprite dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd");
            Sprite mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd");

            _uiResources = new DefaultControls.Resources
            {
                standard = standard,
                background = background,
                inputField = inputField,
                knob = knob,
                checkmark = checkmark,
                dropdown = dropdown,
                mask = mask
            };

            _tmpResources = new TMP_DefaultControls.Resources
            {
                standard = standard,
                background = background,
                inputField = inputField,
                knob = knob,
                checkmark = checkmark,
                dropdown = dropdown,
                mask = mask
            };
        }

        private static void BuildLoginScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            CreateEventSystem();

            var bootstrapGo = new GameObject("[AppBootstrap]");
            bootstrapGo.AddComponent<AppBootstrap>();
            bootstrapGo.AddComponent<UnityMainThreadDispatcher>();
            bootstrapGo.AddComponent<WebSocketClientApi>();

            Canvas canvas = CreateRootCanvas("LoginCanvas");
            CreateFullScreenBackground(canvas.transform, new Color(0.06f, 0.09f, 0.14f, 1f));

            RectTransform card = CreatePanel("AuthCard", canvas.transform, new Color(0.10f, 0.14f, 0.21f, 1f), new Vector2(560f, 680f));
            var controller = canvas.gameObject.AddComponent<LoginControllerUI>();

            TMP_Text title = CreateText("TitleText", card, "TEXAS HOLD'EM POKER", 32, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            SetAnchoredRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -45f), new Vector2(500f, 52f));

            // Mode Tabs
            RectTransform tabsRow = CreatePanel("TabsRow", card, Color.clear, new Vector2(480f, 48f));
            SetAnchoredRect(tabsRow, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -108f), new Vector2(480f, 48f));
            var tabsLayout = tabsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabsLayout.spacing = 12f;
            tabsLayout.childControlWidth = true;
            tabsLayout.childControlHeight = true;
            tabsLayout.childForceExpandWidth = true;
            tabsLayout.childForceExpandHeight = true;

            Button showLoginBtn = CreateButton("LoginTabButton", tabsRow, "Sign In", new Color(0.15f, 0.45f, 0.80f, 1f), 20, out _);
            Button showRegisterBtn = CreateButton("RegisterTabButton", tabsRow, "Register", new Color(0.20f, 0.27f, 0.37f, 1f), 20, out _);

            // Login Panel
            RectTransform loginPanel = CreatePanel("LoginPanel", card, Color.clear, new Vector2(480f, 400f));
            SetAnchoredRect(loginPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(480f, 400f));
            var loginLayout = loginPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            loginLayout.spacing = 16f;
            loginLayout.childControlWidth = true;
            loginLayout.childControlHeight = false;
            loginLayout.childForceExpandWidth = true;

            TMP_InputField loginUser = CreateInputField("LoginUsernameInput", loginPanel, "Username", 54, false);
            TMP_InputField loginPass = CreateInputField("LoginPasswordInput", loginPanel, "Password", 54, true);
            Button loginBtn = CreateButton("LoginButton", loginPanel, "Sign In & Connect", new Color(0.13f, 0.53f, 0.90f, 1f), 22, out _);
            SetPreferredHeight(loginBtn.gameObject, 58f);

            // Register Panel
            RectTransform registerPanel = CreatePanel("RegisterPanel", card, Color.clear, new Vector2(480f, 420f));
            SetAnchoredRect(registerPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -25f), new Vector2(480f, 420f));
            var regLayout = registerPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            regLayout.spacing = 14f;
            regLayout.childControlWidth = true;
            regLayout.childControlHeight = false;
            regLayout.childForceExpandWidth = true;

            TMP_InputField regUser = CreateInputField("RegUsernameInput", registerPanel, "Username", 50, false);
            TMP_InputField regEmail = CreateInputField("RegEmailInput", registerPanel, "Email", 50, false);
            TMP_InputField regPass = CreateInputField("RegPasswordInput", registerPanel, "Password (min 6 chars)", 50, true);
            TMP_InputField regRepeat = CreateInputField("RegRepeatPasswordInput", registerPanel, "Repeat Password", 50, true);
            Button regBtn = CreateButton("RegisterButton", registerPanel, "Create Account", new Color(0.16f, 0.62f, 0.42f, 1f), 22, out _);
            SetPreferredHeight(regBtn.gameObject, 54f);
            registerPanel.gameObject.SetActive(false);

            TMP_Text statusText = CreateText("StatusText", card, "Sign in or create an account to play.", 18, FontStyles.Normal, TextAlignmentOptions.Center, new Color(0.86f, 0.92f, 0.98f));
            SetAnchoredRect(statusText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 42f), new Vector2(500f, 64f));

            var so = new SerializedObject(controller);
            so.FindProperty("loginPanel").objectReferenceValue = loginPanel.gameObject;
            so.FindProperty("registerPanel").objectReferenceValue = registerPanel.gameObject;
            so.FindProperty("showLoginTabButton").objectReferenceValue = showLoginBtn;
            so.FindProperty("showRegisterTabButton").objectReferenceValue = showRegisterBtn;
            so.FindProperty("loginUsernameInput").objectReferenceValue = loginUser;
            so.FindProperty("loginPasswordInput").objectReferenceValue = loginPass;
            so.FindProperty("loginButton").objectReferenceValue = loginBtn;
            so.FindProperty("regUsernameInput").objectReferenceValue = regUser;
            so.FindProperty("regEmailInput").objectReferenceValue = regEmail;
            so.FindProperty("regPasswordInput").objectReferenceValue = regPass;
            so.FindProperty("regRepeatPasswordInput").objectReferenceValue = regRepeat;
            so.FindProperty("registerButton").objectReferenceValue = regBtn;
            so.FindProperty("statusText").objectReferenceValue = statusText;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, LoginScenePath);
        }

        private static void BuildLobbyScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            CreateEventSystem();

            Canvas canvas = CreateRootCanvas("LobbyCanvas");
            CreateFullScreenBackground(canvas.transform, new Color(0.06f, 0.09f, 0.14f, 1f));
            var controller = canvas.gameObject.AddComponent<LobbyControllerUI>();

            // Top Header Bar
            RectTransform header = CreatePanel("HeaderBar", canvas.transform, new Color(0.09f, 0.13f, 0.20f, 1f), Vector2.zero);
            SetStretchTop(header, 90f);

            TMP_Text playerInfo = CreateText("PlayerInfoText", header, "Player: -   |   Bankroll: $0", 24, FontStyles.Bold, TextAlignmentOptions.Left, Color.white);
            SetAnchoredRect(playerInfo.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(360f, 0f), new Vector2(660f, 50f));

            Button reconnectBtn = CreateButton("ReconnectButton", header, "Reconnect", new Color(0.85f, 0.53f, 0.12f, 1f), 18, out _);
            SetAnchoredRect(reconnectBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-280f, 0f), new Vector2(160f, 48f));

            Button logoutBtn = CreateButton("LogoutButton", header, "Logout", new Color(0.75f, 0.20f, 0.22f, 1f), 18, out _);
            SetAnchoredRect(logoutBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-100f, 0f), new Vector2(140f, 48f));

            // Center Mode Cards Row
            RectTransform cardsRow = CreatePanel("LobbyCardsRow", canvas.transform, Color.clear, new Vector2(1440f, 420f));
            SetAnchoredRect(cardsRow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 15f), new Vector2(1440f, 420f));
            var rowLayout = cardsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 36f;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true;
            rowLayout.childForceExpandHeight = true;

            // Card 1: Play Now
            RectTransform pnCard = CreateLobbyCard(cardsRow, "PlayNowCard", "PLAY NOW (VS BOTS)");
            CreateFieldLabel(pnCard, "Buy-In ($):");
            TMP_InputField pnBuyIn = CreateInputField("PlayNowBuyInInput", pnCard, "1000", 52, false);
            CreateFieldLabel(pnCard, "Bot Count (0-5):");
            TMP_InputField pnBots = CreateInputField("PlayNowBotsInput", pnCard, "1", 52, false);
            Button pnBtn = CreateButton("PlayNowButton", pnCard, "Play Now", new Color(0.16f, 0.62f, 0.42f, 1f), 22, out _);
            SetPreferredHeight(pnBtn.gameObject, 58f);

            // Card 2: Host Table
            RectTransform hostCard = CreateLobbyCard(cardsRow, "HostTableCard", "HOST TABLE");
            CreateFieldLabel(hostCard, "Buy-In ($):");
            TMP_InputField hostBuyIn = CreateInputField("HostBuyInInput", hostCard, "1000", 52, false);
            Button hostBtn = CreateButton("HostTableButton", hostCard, "Host Table", new Color(0.13f, 0.53f, 0.90f, 1f), 22, out _);
            SetPreferredHeight(hostBtn.gameObject, 58f);

            // Card 3: Join Table
            RectTransform joinCard = CreateLobbyCard(cardsRow, "JoinTableCard", "JOIN TABLE");
            CreateFieldLabel(joinCard, "6-Character Table ID:");
            TMP_InputField joinTableId = CreateInputField("JoinTableIdInput", joinCard, "e.g. A1B2C3", 52, false);
            CreateFieldLabel(joinCard, "Buy-In ($):");
            TMP_InputField joinBuyIn = CreateInputField("JoinBuyInInput", joinCard, "1000", 52, false);
            Button joinBtn = CreateButton("JoinTableButton", joinCard, "Join Table", new Color(0.85f, 0.48f, 0.10f, 1f), 22, out _);
            SetPreferredHeight(joinBtn.gameObject, 58f);

            TMP_Text statusText = CreateText("StatusText", canvas.transform, "Select a table option.", 20, FontStyles.Normal, TextAlignmentOptions.Center, new Color(0.86f, 0.92f, 0.98f));
            SetAnchoredRect(statusText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(1200f, 64f));

            var so = new SerializedObject(controller);
            so.FindProperty("playerInfoText").objectReferenceValue = playerInfo;
            so.FindProperty("statusText").objectReferenceValue = statusText;
            so.FindProperty("reconnectButton").objectReferenceValue = reconnectBtn;
            so.FindProperty("logoutButton").objectReferenceValue = logoutBtn;
            so.FindProperty("playNowBuyInInput").objectReferenceValue = pnBuyIn;
            so.FindProperty("playNowBotCountInput").objectReferenceValue = pnBots;
            so.FindProperty("playNowButton").objectReferenceValue = pnBtn;
            so.FindProperty("hostBuyInInput").objectReferenceValue = hostBuyIn;
            so.FindProperty("hostTableButton").objectReferenceValue = hostBtn;
            so.FindProperty("joinTableIdInput").objectReferenceValue = joinTableId;
            so.FindProperty("joinBuyInInput").objectReferenceValue = joinBuyIn;
            so.FindProperty("joinTableButton").objectReferenceValue = joinBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, LobbyScenePath);
        }

        private static void BuildGameTableScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            CreateEventSystem();

            Canvas canvas = CreateRootCanvas("GameTableCanvas");
            CreateFullScreenBackground(canvas.transform, new Color(0.05f, 0.08f, 0.12f, 1f));
            var controller = canvas.gameObject.AddComponent<GameTableControllerUI>();

            // 1. Top Header Bar
            RectTransform header = CreatePanel("TopHeaderBar", canvas.transform, new Color(0.08f, 0.12f, 0.18f, 1f), Vector2.zero);
            SetStretchTop(header, 76f);

            TMP_Text tableIdText = CreateText("TableIdText", header, "Table: -", 22, FontStyles.Bold, TextAlignmentOptions.Left, Color.white);
            SetAnchoredRect(tableIdText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(130f, 0f), new Vector2(220f, 44f));

            TMP_Text gameStateText = CreateText("GameStateText", header, "WAITING FOR PLAYERS", 18, FontStyles.Normal, TextAlignmentOptions.Left, new Color(0.75f, 0.85f, 0.95f));
            SetAnchoredRect(gameStateText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(470f, 0f), new Vector2(420f, 44f));

            TMP_Text potText = CreateText("PotText", header, "Pot: $0", 28, FontStyles.Bold, TextAlignmentOptions.Center, new Color(0.98f, 0.78f, 0.22f));
            SetAnchoredRect(potText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(40f, 0f), new Vector2(300f, 50f));

            TMP_Text myChipsText = CreateText("MyChipsText", header, "Your Chips: $0", 22, FontStyles.Bold, TextAlignmentOptions.Right, new Color(0.45f, 0.92f, 0.62f));
            SetAnchoredRect(myChipsText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-340f, 0f), new Vector2(300f, 44f));

            Button leaveBtn = CreateButton("LeaveTableButton", header, "Leave Table", new Color(0.75f, 0.18f, 0.20f, 1f), 18, out _);
            SetAnchoredRect(leaveBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-95f, 0f), new Vector2(150f, 46f));

            // 2. Center Poker Table Felt Area
            RectTransform tableZone = CreatePanel("PokerTableZone", canvas.transform, Color.clear, new Vector2(1460f, 840f));
            SetAnchoredRect(tableZone, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(760f, -15f), new Vector2(1460f, 840f));

            RectTransform rail = CreatePanel("TableRail", tableZone, new Color(0.18f, 0.12f, 0.09f, 1f), new Vector2(1040f, 500f));
            RectTransform felt = CreatePanel("TableFelt", rail, new Color(0.08f, 0.34f, 0.24f, 1f), new Vector2(990f, 450f));

            TMP_Text statusBanner = CreateText("StatusBannerText", felt, "Waiting for players...", 24, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            SetAnchoredRect(statusBanner.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -85f), new Vector2(820f, 54f));

            // Community Cards Row (5 slots)
            RectTransform commRow = CreatePanel("CommunityCardsRow", felt, Color.clear, new Vector2(540f, 140f));
            SetAnchoredRect(commRow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(540f, 140f));
            var commLayout = commRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            commLayout.spacing = 14f;
            commLayout.childAlignment = TextAnchor.MiddleCenter;
            commLayout.childControlWidth = false;
            commLayout.childControlHeight = false;

            var commBgs = new Image[5];
            var commTexts = new TMP_Text[5];
            for (int i = 0; i < 5; i++)
            {
                RectTransform slot = CreatePanel($"CommunityCard_{i + 1}", commRow, new Color(0.08f, 0.14f, 0.11f, 0.55f), new Vector2(92f, 130f));
                commBgs[i] = slot.GetComponent<Image>();
                TMP_Text cardTxt = CreateText("CardText", slot, string.Empty, 24, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
                SetStretchFull(cardTxt.rectTransform, 4f);
                commTexts[i] = cardTxt;
            }

            // 6 Seats around the table
            Vector2[] seatPositions =
            {
                new Vector2(0f, -315f),     // Seat 0: Bottom Center
                new Vector2(-490f, -150f),  // Seat 1: Bottom Left
                new Vector2(-490f, 160f),   // Seat 2: Top Left
                new Vector2(0f, 315f),      // Seat 3: Top Center
                new Vector2(490f, 160f),    // Seat 4: Top Right
                new Vector2(490f, -150f)    // Seat 5: Bottom Right
            };

            var seatComponents = new PlayerSeatUI[6];
            for (int i = 0; i < 6; i++)
            {
                seatComponents[i] = CreateSeatWidget(tableZone, i, seatPositions[i]);
            }

            // 3. Right Side Action Feed Panel
            RectTransform feedPanel = CreatePanel("ActionFeedPanel", canvas.transform, new Color(0.08f, 0.11f, 0.16f, 0.96f), Vector2.zero);
            SetAnchoredRect(feedPanel, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-195f, 15f), new Vector2(360f, 820f));

            TMP_Text feedHeader = CreateText("FeedHeader", feedPanel, "ACTION FEED", 20, FontStyles.Bold, TextAlignmentOptions.Center, new Color(0.82f, 0.88f, 0.96f));
            SetAnchoredRect(feedHeader.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(330f, 36f));

            ScrollRect scrollRect = CreateActionFeedScrollView(feedPanel, out TMP_Text feedText);

            // 4. Bottom Action Controls Bar
            RectTransform bottomBar = CreatePanel("BottomControlsBar", canvas.transform, new Color(0.08f, 0.12f, 0.18f, 1f), Vector2.zero);
            SetStretchBottom(bottomBar, 108f);

            // Admin Buttons (Left)
            Button startHandBtn = CreateButton("StartHandButton", bottomBar, "Start Hand", new Color(0.14f, 0.62f, 0.36f, 1f), 20, out _);
            SetAnchoredRect(startHandBtn.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(115f, 0f), new Vector2(170f, 58f));

            Button addBotBtn = CreateButton("AddBotButton", bottomBar, "Add Bot", new Color(0.18f, 0.48f, 0.82f, 1f), 20, out _);
            SetAnchoredRect(addBotBtn.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(300f, 0f), new Vector2(160f, 58f));

            // Turn Buttons + Raise Slider (Right)
            Button foldBtn = CreateButton("FoldButton", bottomBar, "Fold", new Color(0.82f, 0.20f, 0.22f, 1f), 22, out _);
            SetAnchoredRect(foldBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-930f, 0f), new Vector2(150f, 60f));

            Button callBtn = CreateButton("CallButton", bottomBar, "Call", new Color(0.08f, 0.52f, 0.78f, 1f), 22, out TMP_Text callBtnText);
            SetAnchoredRect(callBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-745f, 0f), new Vector2(190f, 60f));

            Slider raiseSlider = CreateSlider("RaiseSlider", bottomBar);
            SetAnchoredRect(raiseSlider.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-495f, 0f), new Vector2(260f, 34f));

            TMP_InputField raiseInput = CreateInputField("RaiseAmountInput", bottomBar, "40", 52, false);
            SetAnchoredRect(raiseInput.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-290f, 0f), new Vector2(115f, 52f));

            Button raiseBtn = CreateButton("RaiseButton", bottomBar, "Raise to $40", new Color(0.85f, 0.50f, 0.08f, 1f), 20, out TMP_Text raiseBtnText);
            SetAnchoredRect(raiseBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-120f, 0f), new Vector2(200f, 60f));

            // Wire GameTableControllerUI via SerializedObject
            var so = new SerializedObject(controller);
            so.FindProperty("tableIdText").objectReferenceValue = tableIdText;
            so.FindProperty("gameStateText").objectReferenceValue = gameStateText;
            so.FindProperty("potText").objectReferenceValue = potText;
            so.FindProperty("myChipsText").objectReferenceValue = myChipsText;
            so.FindProperty("statusBannerText").objectReferenceValue = statusBanner;
            so.FindProperty("actionFeedText").objectReferenceValue = feedText;
            so.FindProperty("actionFeedScrollRect").objectReferenceValue = scrollRect;
            so.FindProperty("foldButton").objectReferenceValue = foldBtn;
            so.FindProperty("callButton").objectReferenceValue = callBtn;
            so.FindProperty("callButtonText").objectReferenceValue = callBtnText;
            so.FindProperty("raiseButton").objectReferenceValue = raiseBtn;
            so.FindProperty("raiseButtonText").objectReferenceValue = raiseBtnText;
            so.FindProperty("raiseSlider").objectReferenceValue = raiseSlider;
            so.FindProperty("raiseAmountInput").objectReferenceValue = raiseInput;
            so.FindProperty("startHandButton").objectReferenceValue = startHandBtn;
            so.FindProperty("addBotButton").objectReferenceValue = addBotBtn;
            so.FindProperty("leaveTableButton").objectReferenceValue = leaveBtn;

            SerializedProperty commBgArray = so.FindProperty("communityCardBackgrounds");
            SerializedProperty commTxtArray = so.FindProperty("communityCardTexts");
            commBgArray.arraySize = 5;
            commTxtArray.arraySize = 5;
            for (int i = 0; i < 5; i++)
            {
                commBgArray.GetArrayElementAtIndex(i).objectReferenceValue = commBgs[i];
                commTxtArray.GetArrayElementAtIndex(i).objectReferenceValue = commTexts[i];
            }

            SerializedProperty seatsArray = so.FindProperty("seats");
            seatsArray.arraySize = 6;
            for (int i = 0; i < 6; i++)
            {
                seatsArray.GetArrayElementAtIndex(i).objectReferenceValue = seatComponents[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, GameTableScenePath);
        }

        private static PlayerSeatUI CreateSeatWidget(Transform parent, int index, Vector2 anchoredPos)
        {
            RectTransform root = CreatePanel($"Seat_{index + 1}", parent, Color.clear, new Vector2(290f, 152f));
            SetAnchoredRect(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, new Vector2(290f, 152f));

            RectTransform borderRect = CreatePanel("HighlightBorder", root, new Color(0.98f, 0.76f, 0.22f, 1f), Vector2.zero);
            SetStretchFull(borderRect, 0f);
            Image borderImg = borderRect.GetComponent<Image>();
            borderImg.enabled = false;

            RectTransform bodyRect = CreatePanel("Body", root, new Color(0.11f, 0.14f, 0.19f, 0.90f), Vector2.zero);
            SetStretchFull(bodyRect, 4f);
            Image bgImg = bodyRect.GetComponent<Image>();
            CanvasGroup cg = bodyRect.gameObject.AddComponent<CanvasGroup>();

            TMP_Text seatLabel = CreateText("SeatLabelText", bodyRect, $"Seat {index + 1}", 14, FontStyles.Bold, TextAlignmentOptions.Left, new Color(0.62f, 0.72f, 0.85f));
            SetAnchoredRect(seatLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(82f, -18f), new Vector2(146f, 22f));

            TMP_Text username = CreateText("UsernameText", bodyRect, "Empty Seat", 19, FontStyles.Bold, TextAlignmentOptions.Left, Color.white);
            SetAnchoredRect(username.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(82f, -44f), new Vector2(146f, 28f));

            TMP_Text chips = CreateText("ChipsText", bodyRect, "-", 18, FontStyles.Bold, TextAlignmentOptions.Left, new Color(0.45f, 0.92f, 0.62f));
            SetAnchoredRect(chips.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(82f, -72f), new Vector2(146f, 24f));

            TMP_Text bet = CreateText("BetText", bodyRect, string.Empty, 15, FontStyles.Normal, TextAlignmentOptions.Left, new Color(0.98f, 0.82f, 0.35f));
            SetAnchoredRect(bet.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(82f, -98f), new Vector2(146f, 22f));

            TMP_Text action = CreateText("ActionText", bodyRect, string.Empty, 16, FontStyles.Bold, TextAlignmentOptions.Left, new Color(0.95f, 0.85f, 0.45f));
            SetAnchoredRect(action.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(82f, -124f), new Vector2(146f, 24f));

            RectTransform card1Rect = CreatePanel("HoleCard1", bodyRect, new Color(0.08f, 0.10f, 0.13f, 0.45f), new Vector2(54f, 78f));
            SetAnchoredRect(card1Rect, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-94f, 0f), new Vector2(54f, 78f));
            TMP_Text card1Txt = CreateText("Card1Text", card1Rect, string.Empty, 17, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            SetStretchFull(card1Txt.rectTransform, 2f);

            RectTransform card2Rect = CreatePanel("HoleCard2", bodyRect, new Color(0.08f, 0.10f, 0.13f, 0.45f), new Vector2(54f, 78f));
            SetAnchoredRect(card2Rect, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-34f, 0f), new Vector2(54f, 78f));
            TMP_Text card2Txt = CreateText("Card2Text", card2Rect, string.Empty, 17, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            SetStretchFull(card2Txt.rectTransform, 2f);

            var seatUi = root.gameObject.AddComponent<PlayerSeatUI>();
            var so = new SerializedObject(seatUi);
            so.FindProperty("backgroundImage").objectReferenceValue = bgImg;
            so.FindProperty("highlightBorder").objectReferenceValue = borderImg;
            so.FindProperty("canvasGroup").objectReferenceValue = cg;
            so.FindProperty("seatLabelText").objectReferenceValue = seatLabel;
            so.FindProperty("usernameText").objectReferenceValue = username;
            so.FindProperty("chipsText").objectReferenceValue = chips;
            so.FindProperty("betText").objectReferenceValue = bet;
            so.FindProperty("actionText").objectReferenceValue = action;
            so.FindProperty("card1Background").objectReferenceValue = card1Rect.GetComponent<Image>();
            so.FindProperty("card1Text").objectReferenceValue = card1Txt;
            so.FindProperty("card2Background").objectReferenceValue = card2Rect.GetComponent<Image>();
            so.FindProperty("card2Text").objectReferenceValue = card2Txt;
            so.ApplyModifiedPropertiesWithoutUndo();

            return seatUi;
        }

        private static ScrollRect CreateActionFeedScrollView(Transform parent, out TMP_Text feedText)
        {
            GameObject scrollGo = DefaultControls.CreateScrollView(_uiResources);
            scrollGo.name = "ActionFeedScrollView";
            scrollGo.transform.SetParent(parent, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            SetStretchFull(scrollRt, 12f);
            scrollRt.offsetMax = new Vector2(-12f, -52f);

            Image scrollBg = scrollGo.GetComponent<Image>();
            if (scrollBg != null) scrollBg.color = new Color(0.05f, 0.08f, 0.12f, 0.85f);

            ScrollRect scrollRect = scrollGo.GetComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            if (scrollRect.horizontalScrollbar != null)
            {
                scrollRect.horizontalScrollbar.gameObject.SetActive(false);
                scrollRect.horizontalScrollbar = null;
            }

            RectTransform content = scrollRect.content;
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, 0f);

            var vLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vLayout.padding = new RectOffset(8, 8, 8, 8);
            vLayout.childControlWidth = true;
            vLayout.childControlHeight = true;
            vLayout.childForceExpandWidth = true;
            vLayout.childForceExpandHeight = false;

            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            feedText = CreateText("FeedText", content, "Table initialized.\n", 15, FontStyles.Normal, TextAlignmentOptions.TopLeft, new Color(0.84f, 0.90f, 0.96f));
            feedText.textWrappingMode = TextWrappingModes.Normal;

            return scrollRect;
        }

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(LoginScenePath, true),
                new EditorBuildSettingsScene(LobbyScenePath, true),
                new EditorBuildSettingsScene(GameTableScenePath, true)
            };
        }

        #region UI Factory Helpers

        private static void CreateEventSystem()
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();

            Type inputSystemModuleType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSystemModuleType != null)
            {
                esGo.AddComponent(inputSystemModuleType);
            }
            else
            {
                esGo.AddComponent<StandaloneInputModule>();
            }
        }

        private static Canvas CreateRootCanvas(string name)
        {
            var canvasGo = new GameObject(name);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static void CreateFullScreenBackground(Transform canvasTransform, Color color)
        {
            RectTransform bg = CreatePanel("Background", canvasTransform, color, Vector2.zero);
            SetStretchFull(bg, 0f);
        }

        private static RectTransform CreateLobbyCard(Transform parent, string name, string titleText)
        {
            RectTransform card = CreatePanel(name, parent, new Color(0.10f, 0.14f, 0.21f, 1f), Vector2.zero);
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(28, 28, 28, 28);
            layout.spacing = 14f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;

            TMP_Text header = CreateText("Title", card, titleText, 24, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            SetPreferredHeight(header.gameObject, 40f);
            return card;
        }

        private static void CreateFieldLabel(Transform parent, string label)
        {
            TMP_Text txt = CreateText("FieldLabel", parent, label, 16, FontStyles.Normal, TextAlignmentOptions.Left, new Color(0.75f, 0.84f, 0.94f));
            SetPreferredHeight(txt.gameObject, 24f);
        }

        private static RectTransform CreatePanel(string name, Transform parent, Color color, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);

            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;

            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = color.a > 0.01f;
            return rt;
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
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (_defaultFont != null) tmp.font = _defaultFont;
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.alignment = alignment;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateButton(string name, Transform parent, string label, Color bgColor, float fontSize, out TMP_Text buttonText)
        {
            GameObject go = TMP_DefaultControls.CreateButton(_tmpResources);
            go.name = name;
            go.transform.SetParent(parent, false);

            Image img = go.GetComponent<Image>();
            if (img != null) img.color = bgColor;

            Button btn = go.GetComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.7f);
            btn.colors = colors;

            buttonText = go.GetComponentInChildren<TextMeshProUGUI>();
            if (buttonText != null)
            {
                if (_defaultFont != null) buttonText.font = _defaultFont;
                buttonText.text = label;
                buttonText.fontSize = fontSize;
                buttonText.fontStyle = FontStyles.Bold;
                buttonText.color = Color.white;
            }

            return btn;
        }

        private static TMP_InputField CreateInputField(string name, Transform parent, string placeholderText, float height, bool isPassword)
        {
            GameObject go = TMP_DefaultControls.CreateInputField(_tmpResources);
            go.name = name;
            go.transform.SetParent(parent, false);
            SetPreferredHeight(go, height);

            Image bg = go.GetComponent<Image>();
            if (bg != null) bg.color = new Color(0.15f, 0.21f, 0.30f, 1f);

            TMP_InputField input = go.GetComponent<TMP_InputField>();
            input.contentType = isPassword ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Standard;
            if (_defaultFont != null) input.fontAsset = _defaultFont;

            if (input.textComponent is TextMeshProUGUI textTmp)
            {
                if (_defaultFont != null) textTmp.font = _defaultFont;
                textTmp.fontSize = 20;
                textTmp.color = Color.white;
            }

            if (input.placeholder is TextMeshProUGUI phTmp)
            {
                if (_defaultFont != null) phTmp.font = _defaultFont;
                phTmp.text = placeholderText;
                phTmp.fontSize = 18;
                phTmp.color = new Color(0.65f, 0.74f, 0.84f, 0.6f);
            }

            return input;
        }

        private static Slider CreateSlider(string name, Transform parent)
        {
            GameObject go = DefaultControls.CreateSlider(_uiResources);
            go.name = name;
            go.transform.SetParent(parent, false);

            Slider slider = go.GetComponent<Slider>();
            slider.wholeNumbers = true;
            slider.minValue = 1;
            slider.maxValue = 1000;
            slider.value = 40;

            Transform bg = go.transform.Find("Background");
            if (bg != null && bg.TryGetComponent<Image>(out var bgImg))
            {
                bgImg.color = new Color(0.18f, 0.24f, 0.33f, 1f);
            }

            if (slider.fillRect != null && slider.fillRect.TryGetComponent<Image>(out var fillImg))
            {
                fillImg.color = new Color(0.85f, 0.50f, 0.08f, 1f);
            }

            if (slider.handleRect != null && slider.handleRect.TryGetComponent<Image>(out var handleImg))
            {
                handleImg.color = Color.white;
            }

            return slider;
        }

        private static void SetPreferredHeight(GameObject go, float height)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt != null) rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);

            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
        }

        private static void SetAnchoredRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
        }

        private static void SetStretchFull(RectTransform rt, float padding)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }

        private static void SetStretchTop(RectTransform rt, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, height);
        }

        private static void SetStretchBottom(RectTransform rt, float height)
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, height);
        }

        #endregion
    }
}
