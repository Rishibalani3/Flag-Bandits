#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using Fusion;
using FlagBandits.Network;
using FlagBandits.UI;

namespace FlagBandits.Editor
{
    /// <summary>
    /// Phase 8b Step 4 setup tool:
    /// Builds Assets/_Project/Prefabs/UI/MainMenuCanvas.prefab (Splash, Main Menu, Matchmaking),
    /// upgrades Lobby.unity with a playful 3D idle bandit showcase + themed uGUI menus,
    /// and rebuilds GameHUD.prefab (with ResultsOverlay) in Map_RuinedTown.unity.
    /// </summary>
    public static class MenuHudSetup
    {
        private const string ThemePath = "Assets/_Project/Settings/UITheme.asset";
        private const string StringsPath = "Assets/_Project/Settings/UIStrings.asset";
        private const string RoomSettingsPath = "Assets/_Project/Settings/RoomSettings.asset";
        private const string RoomStatePrefabPath = "Assets/_Project/Prefabs/RoomState.prefab";
        private const string MenuPrefabPath = "Assets/_Project/Prefabs/UI/MainMenuCanvas.prefab";
        private const string LobbyScenePath = "Assets/_Project/Scenes/Lobby.unity";

        [MenuItem("Flag Bandits/Setup Menus & Results (Phase 8b Step 4)")]
        public static void SetupMenusAndResults()
        {
            UISetup.SetupUIFoundation();

            UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            UIStrings strings = AssetDatabase.LoadAssetAtPath<UIStrings>(StringsPath);
            RoomSettings roomSettings = AssetDatabase.LoadAssetAtPath<RoomSettings>(RoomSettingsPath);
            GameObject roomStatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RoomStatePrefabPath);

            if (theme == null || strings == null || theme.headingFont == null)
            {
                Debug.LogError("[MenuHudSetup] Failed to load UITheme or UIStrings after Step 1 setup.");
                return;
            }

            // 1. Rebuild GameHUD (includes Mobile Controls + ResultsOverlay) and install in Map_RuinedTown
            GameHudSetup.SetupInGameHud();

            // Reload assets after SetupInGameHud() calls AssetDatabase.Refresh()
            theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            strings = AssetDatabase.LoadAssetAtPath<UIStrings>(StringsPath);
            roomSettings = AssetDatabase.LoadAssetAtPath<RoomSettings>(RoomSettingsPath);
            roomStatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RoomStatePrefabPath);

            if (roomSettings == null || roomStatePrefab == null)
            {
                Debug.LogError($"[MenuHudSetup] Missing lobby assets! roomSettings={roomSettings != null}, roomStatePrefab={roomStatePrefab != null}");
                return;
            }

            // 2. Build MainMenuCanvas.prefab
            GameObject menuPrefab = BuildMainMenuPrefab(theme, strings);

            // 3. Upgrade Lobby.unity with 3D idle character + MainMenuCanvas + EventSystem
            BuildLobbyScene(theme, roomSettings, roomStatePrefab, menuPrefab);
            AddLaterAdditions();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MenuHudSetup] Phase 8b Step 4 complete: MainMenuCanvas.prefab, Lobby.unity, and ResultsOverlay in GameHUD.prefab built.");
        }

        [MenuItem("Flag Bandits/Setup Private Room UI (Phase 8b Step 5)")]
        public static void SetupPrivateRoomUI()
        {
            UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            UIStrings strings = AssetDatabase.LoadAssetAtPath<UIStrings>(StringsPath);
            RoomSettings roomSettings = AssetDatabase.LoadAssetAtPath<RoomSettings>(RoomSettingsPath);
            GameObject roomStatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RoomStatePrefabPath);

            if (theme == null || strings == null || roomSettings == null || roomStatePrefab == null)
            {
                SetupMenusAndResults();
                return;
            }

            GameObject menuPrefab = BuildMainMenuPrefab(theme, strings);
            BuildLobbyScene(theme, roomSettings, roomStatePrefab, menuPrefab);
            AddLaterAdditions();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MenuHudSetup] Phase 8b Step 5 complete: Private Room UI built into MainMenuCanvas.prefab and Lobby.unity.");
        }

        // The menu prefab and the lobby were just rebuilt from scratch, so these go back on top.
        private static void AddLaterAdditions()
        {
            AgeGateSetup.SetupAgeQuestion();
            ShopSetup.SetupShop();
        }

        private static GameObject BuildMainMenuPrefab(UITheme theme, UIStrings strings)
        {
            var root = new GameObject("MainMenuCanvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster),
                typeof(CanvasGroup), typeof(MenuController));

            try
            {
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 10;
                theme.ApplyCanvasScaler(root.GetComponent<CanvasScaler>());

                var safe = UISetup.CreateRect("SafeArea", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                safe.gameObject.AddComponent<SafeAreaFitter>().Configure(theme, true);

                // ---- SPLASH / LOADING ----
                var splashPanel = BuildSplashPanel(safe, theme, strings, out Image splashFill, out TMP_Text splashTip);

                // ---- MAIN MENU ----
                var mainPanel = BuildMainMenuPanel(safe, theme, strings,
                    out TMP_InputField nameInput,
                    out UIButtonWidget settingsBtn,
                    out UIButtonWidget playBtn,
                    out UIButtonWidget privateBtn,
                    out UIButtonWidget shopBtn,
                    out UIButtonWidget passBtn,
                    out UIButtonWidget profileBtn,
                    out TMP_Text versionTxt);

                // ---- MATCHMAKING ----
                var mmPanel = BuildMatchmakingPanel(safe, theme, strings,
                    out RectTransform spinnerFlag,
                    out TMP_Text mmStatus,
                    out TMP_Text mmCountdown,
                    out UIPlayerCard[] blueSlots,
                    out UIPlayerCard[] orangeSlots,
                    out UIButtonWidget cancelBtn);

                // ---- PRIVATE ROOM (Phase 8b Step 5) ----
                var privateRoomCtrl = BuildPrivateRoomRoot(safe, theme, strings, out UIToast sharedToast);

                UISetup.WireFields(root.GetComponent<MenuController>(),
                    ("theme", theme),
                    ("strings", strings),
                    ("splashPanel", splashPanel),
                    ("mainMenuPanel", mainPanel),
                    ("matchmakingPanel", mmPanel),
                    ("privateRoomController", privateRoomCtrl),
                    ("menuCanvasGroup", root.GetComponent<CanvasGroup>()),
                    ("splashProgressFill", splashFill),
                    ("splashTipText", splashTip),
                    ("playerNameInput", nameInput),
                    ("settingsButton", settingsBtn),
                    ("playButton", playBtn),
                    ("privateRoomButton", privateBtn),
                    ("shopButton", shopBtn),
                    ("passButton", passBtn),
                    ("profileButton", profileBtn),
                    ("versionText", versionTxt),
                    ("spinnerFlagIcon", spinnerFlag),
                    ("matchmakingStatusText", mmStatus),
                    ("matchmakingCountdownText", mmCountdown),
                    ("cancelMatchmakingButton", cancelBtn),
                    ("menuToast", sharedToast));

                WireObjectArray(root.GetComponent<MenuController>(), "blueSlotCards", blueSlots);
                WireObjectArray(root.GetComponent<MenuController>(), "orangeSlotCards", orangeSlots);

                return UISetup.SavePrefab(root, "MainMenuCanvas");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildSplashPanel(RectTransform safe, UITheme theme, UIStrings strings, out Image fillImg, out TMP_Text tipText)
        {
            var rt = UISetup.CreateRect("SplashPanel", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = theme.bg;

            var logo = UISetup.CreateTmpText("LogoTitle", rt, theme.headingFont, 112f, theme.accent, TextAlignmentOptions.Center, strings.gameTitle, theme.headingOutlineMaterial);
            logo.rectTransform.anchoredPosition = new Vector2(0f, 90f);
            logo.rectTransform.sizeDelta = new Vector2(1100f, 160f);

            var flagIcon = UISetup.CreateHudIcon("SplashFlag", rt, theme.flagSprite, theme.teamBlue, 96f);
            flagIcon.rectTransform.anchoredPosition = new Vector2(0f, 230f);

            var barBgRt = UISetup.CreateRect("LoadingBarBg", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(680f, 38f));
            var barBg = barBgRt.gameObject.AddComponent<Image>();
            barBg.sprite = theme.pillSprite;
            barBg.type = Image.Type.Sliced;
            barBg.color = theme.panel;

            var fillRt = UISetup.CreateRect("Fill", barBgRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fillImg = fillRt.gameObject.AddComponent<Image>();
            fillImg.sprite = theme.pillSprite;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 0.25f;
            fillImg.color = theme.accent;

            tipText = UISetup.CreateTmpText("TipText", rt, theme.bodyFont, theme.minFontSize, theme.textDim, TextAlignmentOptions.Center, strings.GetRandomTip());
            tipText.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            tipText.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            tipText.rectTransform.anchoredPosition = new Vector2(0f, 96f);
            tipText.rectTransform.sizeDelta = new Vector2(1200f, 64f);

            rt.gameObject.SetActive(false);
            return rt.gameObject;
        }

        private static GameObject BuildMainMenuPanel(
            RectTransform safe,
            UITheme theme,
            UIStrings strings,
            out TMP_InputField nameInput,
            out UIButtonWidget settingsBtn,
            out UIButtonWidget playBtn,
            out UIButtonWidget privateBtn,
            out UIButtonWidget shopBtn,
            out UIButtonWidget passBtn,
            out UIButtonWidget profileBtn,
            out TMP_Text versionTxt)
        {
            var rt = UISetup.CreateRect("MainMenuPanel", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Top-left Player Name editable pill
            var nameBoxRt = UISetup.CreateRect("PlayerNameInput", rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(210f, -64f), new Vector2(420f, 96f));
            var nameBg = nameBoxRt.gameObject.AddComponent<Image>();
            nameBg.sprite = theme.pillSprite;
            nameBg.type = Image.Type.Sliced;
            nameBg.color = theme.panelLight;

            var textArea = UISetup.CreateRect("TextArea", nameBoxRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            textArea.offsetMin = new Vector2(28f, 10f);
            textArea.offsetMax = new Vector2(-28f, -10f);
            textArea.gameObject.AddComponent<RectMask2D>();

            var textTmp = UISetup.CreateTmpText("Text", textArea, theme.bodyExtraBoldFont, theme.bodyFontSize, theme.text, TextAlignmentOptions.MidlineLeft, "Bandit");
            UISetup.StretchFull(textTmp.rectTransform, 0f);

            nameInput = nameBoxRt.gameObject.AddComponent<TMP_InputField>();
            nameInput.textViewport = textArea;
            nameInput.textComponent = textTmp;
            nameInput.characterLimit = 14;
            nameInput.text = "Bandit";

            // Top-right Settings icon button
            settingsBtn = UISetup.InstantiateChildWidget<UIButtonWidget>("IconButton", rt, "SettingsButton");
            settingsBtn.SetIcon(theme.gearSprite);
            var setRt = settingsBtn.GetComponent<RectTransform>();
            setRt.anchorMin = new Vector2(1f, 1f);
            setRt.anchorMax = new Vector2(1f, 1f);
            setRt.pivot = new Vector2(1f, 1f);
            setRt.anchoredPosition = Vector2.zero;

            // Right-half brand title + buttons (left half stays clear for 3D idle bandit)
            var rightCol = UISetup.CreateRect("RightColumn", rt, new Vector2(0.54f, 0.18f), new Vector2(0.96f, 0.84f), Vector2.zero, Vector2.zero);

            var titleTxt = UISetup.CreateTmpText("GameTitle", rightCol, theme.headingFont, 96f, theme.text, TextAlignmentOptions.Center, "FLAG\nBANDITS", theme.headingOutlineMaterial);
            titleTxt.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            titleTxt.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            titleTxt.rectTransform.anchoredPosition = new Vector2(0f, -135f);
            titleTxt.rectTransform.sizeDelta = new Vector2(680f, 240f);
            titleTxt.lineSpacing = -18f;

            var blueDia = UISetup.CreateHudIcon("TitleBlueDiamond", rightCol, theme.diamondSprite, theme.teamBlue, 44f);
            blueDia.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            blueDia.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            blueDia.rectTransform.anchoredPosition = new Vector2(-210f, -26f);

            var orangeTri = UISetup.CreateHudIcon("TitleOrangeTriangle", rightCol, theme.triangleSprite, theme.teamOrange, 44f);
            orangeTri.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            orangeTri.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            orangeTri.rectTransform.anchoredPosition = new Vector2(210f, -26f);

            playBtn = UISetup.InstantiateChildWidget<UIButtonWidget>("PrimaryButton", rightCol, "PlayButton");
            playBtn.SetText(strings.playButton);
            var playRt = playBtn.GetComponent<RectTransform>();
            playRt.anchorMin = new Vector2(0.5f, 0.5f);
            playRt.anchorMax = new Vector2(0.5f, 0.5f);
            playRt.anchoredPosition = new Vector2(0f, -38f);
            playRt.sizeDelta = theme.mainButtonSize;

            privateBtn = UISetup.InstantiateChildWidget<UIButtonWidget>("SecondaryButton", rightCol, "PrivateRoomButton");
            privateBtn.SetText(strings.privateRoomButton);
            var privRt = privateBtn.GetComponent<RectTransform>();
            privRt.anchorMin = new Vector2(0.5f, 0.5f);
            privRt.anchorMax = new Vector2(0.5f, 0.5f);
            privRt.anchoredPosition = new Vector2(0f, -206f);
            privRt.sizeDelta = new Vector2(440f, 120f);

            // Bottom-left locked post-MVP buttons
            shopBtn = CreateLockedTabButton("ShopButton", rt, theme, strings.shopLocked, new Vector2(120f, 64f));
            passBtn = CreateLockedTabButton("PassButton", rt, theme, strings.passLocked, new Vector2(360f, 64f));
            profileBtn = CreateLockedTabButton("ProfileButton", rt, theme, strings.profileLocked, new Vector2(600f, 64f));

            // Bottom-right version label
            versionTxt = UISetup.CreateTmpText("VersionLabel", rt, theme.bodyFont, theme.minFontSize, theme.textDim, TextAlignmentOptions.BottomRight, strings.versionLabel);
            versionTxt.rectTransform.anchorMin = new Vector2(1f, 0f);
            versionTxt.rectTransform.anchorMax = new Vector2(1f, 0f);
            versionTxt.rectTransform.pivot = new Vector2(1f, 0f);
            versionTxt.rectTransform.anchoredPosition = new Vector2(-12f, 18f);
            versionTxt.rectTransform.sizeDelta = new Vector2(200f, 52f);

            return rt.gameObject;
        }

        private static UIButtonWidget CreateLockedTabButton(string name, Transform parent, UITheme theme, string label, Vector2 anchoredPos)
        {
            var btn = UISetup.InstantiateChildWidget<UIButtonWidget>("SecondaryButton", parent, name);
            btn.SetText(label);
            var rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(220f, 120f);

            var lockIcon = UISetup.CreateHudIcon("LockIcon", rt, theme.lockSprite, theme.textDim, 30f);
            lockIcon.rectTransform.anchorMin = new Vector2(1f, 1f);
            lockIcon.rectTransform.anchorMax = new Vector2(1f, 1f);
            lockIcon.rectTransform.anchoredPosition = new Vector2(-24f, -24f);
            return btn;
        }

        private static GameObject BuildMatchmakingPanel(
            RectTransform safe,
            UITheme theme,
            UIStrings strings,
            out RectTransform spinnerFlag,
            out TMP_Text statusTxt,
            out TMP_Text countdownTxt,
            out UIPlayerCard[] blueSlots,
            out UIPlayerCard[] orangeSlots,
            out UIButtonWidget cancelBtn)
        {
            var rt = UISetup.CreateRect("MatchmakingPanel", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = theme.bg;

            var flagImg = UISetup.CreateHudIcon("SpinnerFlag", rt, theme.flagSprite, theme.accent, 84f);
            spinnerFlag = flagImg.rectTransform;
            spinnerFlag.anchorMin = new Vector2(0.5f, 1f);
            spinnerFlag.anchorMax = new Vector2(0.5f, 1f);
            spinnerFlag.anchoredPosition = new Vector2(0f, -52f);

            statusTxt = UISetup.CreateTmpText("StatusText", rt, theme.headingFont, 58f, theme.text, TextAlignmentOptions.Center, "Finding players... 0:00", theme.headingOutlineMaterial);
            statusTxt.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            statusTxt.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            statusTxt.rectTransform.anchoredPosition = new Vector2(0f, -140f);
            statusTxt.rectTransform.sizeDelta = new Vector2(900f, 80f);

            countdownTxt = UISetup.CreateTmpText("CountdownText", rt, theme.bodyExtraBoldFont, theme.minFontSize, theme.accent, TextAlignmentOptions.Center, "Connecting...");
            countdownTxt.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            countdownTxt.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            countdownTxt.rectTransform.anchoredPosition = new Vector2(0f, -198f);
            countdownTxt.rectTransform.sizeDelta = new Vector2(700f, 48f);

            // Team slot columns (5 Blue ◆, 5 Orange ▲)
            blueSlots = BuildMatchmakingColumn("BlueSlots", rt, theme, strings.teamBlueName, theme.teamBlue, theme.diamondSprite, new Vector2(-340f, -45f));
            orangeSlots = BuildMatchmakingColumn("OrangeSlots", rt, theme, strings.teamOrangeName, theme.teamOrange, theme.triangleSprite, new Vector2(340f, -45f));

            cancelBtn = UISetup.InstantiateChildWidget<UIButtonWidget>("SecondaryButton", rt, "CancelButton");
            cancelBtn.SetText(strings.cancelButton);
            var cancelRt = cancelBtn.GetComponent<RectTransform>();
            cancelRt.anchorMin = new Vector2(0.5f, 0f);
            cancelRt.anchorMax = new Vector2(0.5f, 0f);
            cancelRt.anchoredPosition = new Vector2(0f, 86f);
            cancelRt.sizeDelta = theme.standardButtonSize;

            rt.gameObject.SetActive(false);
            return rt.gameObject;
        }

        private static UIPlayerCard[] BuildMatchmakingColumn(string name, RectTransform parent, UITheme theme, string teamName, Color color, Sprite shape, Vector2 centerPos)
        {
            var col = UISetup.CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), centerPos, new Vector2(560f, 490f));
            var header = UISetup.CreateTmpText("Header", col, theme.headingFont, 44f, color, TextAlignmentOptions.Center, teamName, theme.headingOutlineMaterial);
            header.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            header.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            header.rectTransform.anchoredPosition = new Vector2(0f, -28f);
            header.rectTransform.sizeDelta = new Vector2(400f, 52f);

            var shapeImg = UISetup.CreateHudIcon("Shape", col, shape, color, 34f);
            shapeImg.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            shapeImg.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            shapeImg.rectTransform.anchoredPosition = new Vector2(-120f, -28f);

            var cards = new UIPlayerCard[5];
            for (int i = 0; i < 5; i++)
            {
                var card = UISetup.InstantiateChildWidget<UIPlayerCard>("PlayerCard", col, $"Slot_{i + 1}");
                var crt = card.GetComponent<RectTransform>();
                crt.anchorMin = new Vector2(0.5f, 1f);
                crt.anchorMax = new Vector2(0.5f, 1f);
                crt.anchoredPosition = new Vector2(0f, -96f - i * 82f);
                crt.sizeDelta = new Vector2(540f, 72f);
                cards[i] = card;
            }
            return cards;
        }

        private static PrivateRoomController BuildPrivateRoomRoot(RectTransform safe, UITheme theme, UIStrings strings, out UIToast sharedToast)
        {
            var rootRt = UISetup.CreateRect("PrivateRoomRoot", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var ctrl = rootRt.gameObject.AddComponent<PrivateRoomController>();

            // ---- CHOICE PANEL ----
            var choiceRt = UISetup.CreateRect("ChoicePanel", rootRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            choiceRt.gameObject.AddComponent<Image>().color = theme.bg;

            var choiceBack = CreateCornerBackButton(choiceRt, theme, "← BACK");
            var choiceTitle = UISetup.CreateTmpText("Title", choiceRt, theme.headingFont, theme.headingFontSize, theme.text, TextAlignmentOptions.Center, strings.privateRoomButton, theme.headingOutlineMaterial);
            choiceTitle.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            choiceTitle.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            choiceTitle.rectTransform.anchoredPosition = new Vector2(0f, -110f);
            choiceTitle.rectTransform.sizeDelta = new Vector2(900f, 100f);

            var createBtn = BuildPrivateChoiceCard(choiceRt, theme, "CreateRoomCard", new Vector2(-340f, 10f),
                strings.createRoomButton, "Get a 5-letter code to share with friends", true);
            var joinCardBtn = BuildPrivateChoiceCard(choiceRt, theme, "JoinRoomCard", new Vector2(340f, 10f),
                strings.joinRoomButton, "Enter a friend's 5-letter room code", false);

            var choiceStatus = UISetup.CreateTmpText("ChoiceStatus", choiceRt, theme.bodyExtraBoldFont, theme.minFontSize, theme.accent, TextAlignmentOptions.Center, string.Empty);
            choiceStatus.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            choiceStatus.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            choiceStatus.rectTransform.anchoredPosition = new Vector2(0f, 110f);
            choiceStatus.rectTransform.sizeDelta = new Vector2(1000f, 56f);
            choiceRt.gameObject.SetActive(false);

            // ---- JOIN CODE PANEL ----
            var joinRt = UISetup.CreateRect("JoinCodePanel", rootRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            joinRt.gameObject.AddComponent<Image>().color = theme.bg;

            var joinBack = CreateCornerBackButton(joinRt, theme, "← BACK");
            var joinTitle = UISetup.CreateTmpText("Title", joinRt, theme.headingFont, theme.headingFontSize, theme.text, TextAlignmentOptions.Center, strings.joinRoomButton, theme.headingOutlineMaterial);
            joinTitle.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            joinTitle.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            joinTitle.rectTransform.anchoredPosition = new Vector2(0f, -130f);
            joinTitle.rectTransform.sizeDelta = new Vector2(800f, 100f);

            var joinErr = UISetup.CreateTmpText("JoinErrorText", joinRt, theme.bodyExtraBoldFont, theme.minFontSize, theme.textDim, TextAlignmentOptions.Center, strings.enterCodePrompt);
            joinErr.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            joinErr.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            joinErr.rectTransform.anchoredPosition = new Vector2(0f, 140f);
            joinErr.rectTransform.sizeDelta = new Vector2(960f, 60f);

            var codeInput = UISetup.InstantiateChildWidget<UICodeInput>("CodeInput", joinRt, "RoomCodeInput");
            var codeInputRt = codeInput.GetComponent<RectTransform>();
            codeInputRt.anchorMin = new Vector2(0.5f, 0.5f);
            codeInputRt.anchorMax = new Vector2(0.5f, 0.5f);
            codeInputRt.anchoredPosition = new Vector2(0f, 20f);

            var joinConfirmBtn = UISetup.InstantiateChildWidget<UIButtonWidget>("PrimaryButton", joinRt, "JoinConfirmButton");
            joinConfirmBtn.SetText(strings.joinButton);
            var joinConfirmRt = joinConfirmBtn.GetComponent<RectTransform>();
            joinConfirmRt.anchorMin = new Vector2(0.5f, 0.5f);
            joinConfirmRt.anchorMax = new Vector2(0.5f, 0.5f);
            joinConfirmRt.anchoredPosition = new Vector2(0f, -170f);
            joinConfirmRt.sizeDelta = new Vector2(420f, 128f);
            joinRt.gameObject.SetActive(false);

            // ---- LOBBY PANEL ----
            var lobbyRt = UISetup.CreateRect("LobbyPanel", rootRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            lobbyRt.gameObject.AddComponent<Image>().color = theme.bg;

            // Header bar (top)
            var headerRt = UISetup.CreateRect("LobbyHeader", lobbyRt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -48f), new Vector2(0f, 92f));
            var headerBg = headerRt.gameObject.AddComponent<Image>();
            headerBg.sprite = theme.roundedPanelSprite;
            headerBg.type = Image.Type.Sliced;
            headerBg.color = theme.panel;

            var roomCodeTxt = UISetup.CreateTmpText("RoomCodeText", headerRt, theme.headingFont, 50f, theme.accent, TextAlignmentOptions.MidlineLeft, $"{strings.roomCodePrefix} -----", theme.headingOutlineMaterial);
            roomCodeTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            roomCodeTxt.rectTransform.anchorMax = new Vector2(0f, 1f);
            roomCodeTxt.rectTransform.pivot = new Vector2(0f, 0.5f);
            roomCodeTxt.rectTransform.anchoredPosition = new Vector2(36f, 0f);
            roomCodeTxt.rectTransform.sizeDelta = new Vector2(560f, 80f);

            var copyBtn = UISetup.InstantiateChildWidget<UIButtonWidget>("SecondaryButton", headerRt, "CopyCodeButton");
            copyBtn.SetText(strings.copyButton);
            var copyRt = copyBtn.GetComponent<RectTransform>();
            copyRt.anchorMin = new Vector2(0f, 0.5f);
            copyRt.anchorMax = new Vector2(0f, 0.5f);
            copyRt.anchoredPosition = new Vector2(700f, 0f);
            copyRt.sizeDelta = new Vector2(180f, 70f);

            var shareBtn = UISetup.InstantiateChildWidget<UIButtonWidget>("SecondaryButton", headerRt, "ShareCodeButton");
            shareBtn.SetText(strings.shareButton);
            var shareRt = shareBtn.GetComponent<RectTransform>();
            shareRt.anchorMin = new Vector2(0f, 0.5f);
            shareRt.anchorMax = new Vector2(0f, 0.5f);
            shareRt.anchoredPosition = new Vector2(900f, 0f);
            shareRt.sizeDelta = new Vector2(180f, 70f);

            var leaveBtn = UISetup.InstantiateChildWidget<UIButtonWidget>("SecondaryButton", headerRt, "LeaveLobbyButton");
            leaveBtn.SetText(strings.leaveButton);
            leaveBtn.SetColors(theme.danger, theme.text);
            var leaveRt = leaveBtn.GetComponent<RectTransform>();
            leaveRt.anchorMin = new Vector2(1f, 0.5f);
            leaveRt.anchorMax = new Vector2(1f, 0.5f);
            leaveRt.pivot = new Vector2(1f, 0.5f);
            leaveRt.anchoredPosition = new Vector2(-24f, 0f);
            leaveRt.sizeDelta = new Vector2(200f, 70f);

            // Team Columns
            var blueSlots = BuildLobbyTeamColumn("BlueTeamColumn", lobbyRt, theme, strings.teamBlueName, theme.teamBlue, theme.diamondSprite, new Vector2(-470f, 178f));
            var orangeSlots = BuildLobbyTeamColumn("OrangeTeamColumn", lobbyRt, theme, strings.teamOrangeName, theme.teamOrange, theme.triangleSprite, new Vector2(470f, 178f));

            var swapBtn = UISetup.InstantiateChildWidget<UIButtonWidget>("SecondaryButton", lobbyRt, "SwapTeamButton");
            swapBtn.SetText($"{strings.swapButton}");
            var swapRt = swapBtn.GetComponent<RectTransform>();
            swapRt.anchorMin = new Vector2(0.5f, 0.5f);
            swapRt.anchorMax = new Vector2(0.5f, 0.5f);
            swapRt.anchoredPosition = new Vector2(0f, 178f);
            swapRt.sizeDelta = new Vector2(210f, 84f);

            // Host Settings Card
            var settingsRt = UISetup.CreateRect("HostSettingsCard", lobbyRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -197f), new Vector2(1740f, 304f));
            var settingsBg = settingsRt.gameObject.AddComponent<Image>();
            settingsBg.sprite = theme.roundedPanelSprite;
            settingsBg.type = Image.Type.Sliced;
            settingsBg.color = theme.panel;

            var settingsTitle = UISetup.CreateTmpText("HostSettingsTitle", settingsRt, theme.bodyExtraBoldFont, theme.minFontSize, theme.textDim, TextAlignmentOptions.MidlineLeft, "Host settings");
            settingsTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            settingsTitle.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            settingsTitle.rectTransform.pivot = new Vector2(0f, 1f);
            settingsTitle.rectTransform.anchoredPosition = new Vector2(28f, -8f);
            settingsTitle.rectTransform.sizeDelta = new Vector2(560f, 40f);

            // Row 1: Map dropdown + Time + Captures
            var mapLbl = UISetup.CreateTmpText("MapLabel", settingsRt, theme.bodyFont, theme.minFontSize, theme.text, TextAlignmentOptions.MidlineLeft, $"{strings.mapLabel}:");
            mapLbl.rectTransform.anchorMin = new Vector2(0f, 1f);
            mapLbl.rectTransform.anchorMax = new Vector2(0f, 1f);
            mapLbl.rectTransform.pivot = new Vector2(0f, 0.5f);
            mapLbl.rectTransform.anchoredPosition = new Vector2(28f, -90f);
            mapLbl.rectTransform.sizeDelta = new Vector2(110f, 48f);

            var mapDropdown = UISetup.InstantiateChildWidget<TMP_Dropdown>("Dropdown", settingsRt, "MapDropdown");
            var mapRt = mapDropdown.GetComponent<RectTransform>();
            mapRt.anchorMin = new Vector2(0f, 1f);
            mapRt.anchorMax = new Vector2(0f, 1f);
            mapRt.pivot = new Vector2(0f, 0.5f);
            mapRt.anchoredPosition = new Vector2(138f, -90f);
            mapRt.localScale = new Vector3(0.64f, 0.64f, 1f);

            var timeStepper = SpawnScaledStepper(settingsRt, "TimeStepper", new Vector2(-10f, 62f), 0.64f);
            var capturesStepper = SpawnScaledStepper(settingsRt, "CapturesStepper", new Vector2(565f, 62f), 0.64f);

            // Row 2: Team Size + Bots toggle. Row 3: Total/Blue/Orange bots
            var teamSizeStepper = SpawnScaledStepper(settingsRt, "TeamSizeStepper", new Vector2(-585f, -22f), 0.64f);
            var botsToggle = UISetup.InstantiateChildWidget<UIToggle>("Toggle", settingsRt, "BotsToggle");
            var botsToggleRt = botsToggle.GetComponent<RectTransform>();
            botsToggleRt.anchorMin = new Vector2(0.5f, 0.5f);
            botsToggleRt.anchorMax = new Vector2(0.5f, 0.5f);
            botsToggleRt.anchoredPosition = new Vector2(-74f, -22f);
            botsToggleRt.localScale = new Vector3(0.64f, 0.64f, 1f);

            var botCountsRowRt = UISetup.CreateRect("BotCountsRow", settingsRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -106f), new Vector2(1740f, 80f));
            var totalBotsTxt = UISetup.CreateTmpText("TotalBotsText", botCountsRowRt, theme.bodyExtraBoldFont, theme.minFontSize, theme.accent, TextAlignmentOptions.MidlineLeft, $"{strings.totalBotsLabel}: 2/8");
            totalBotsTxt.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            totalBotsTxt.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            totalBotsTxt.rectTransform.pivot = new Vector2(0f, 0.5f);
            totalBotsTxt.rectTransform.anchoredPosition = new Vector2(28f, 0f);
            totalBotsTxt.rectTransform.sizeDelta = new Vector2(420f, 52f);

            var blueBotsStepper = SpawnScaledStepper(botCountsRowRt, "BlueBotsStepper", new Vector2(-10f, 0f), 0.64f);
            var orangeBotsStepper = SpawnScaledStepper(botCountsRowRt, "OrangeBotsStepper", new Vector2(565f, 0f), 0.64f);

            // Bottom Actions
            var readyBtn = UISetup.InstantiateChildWidget<UIButtonWidget>("SecondaryButton", lobbyRt, "ReadyButton");
            readyBtn.SetText(strings.readyButton);
            var readyRt = readyBtn.GetComponent<RectTransform>();
            readyRt.anchorMin = new Vector2(0.5f, 0f);
            readyRt.anchorMax = new Vector2(0.5f, 0f);
            readyRt.anchoredPosition = new Vector2(-210f, 74f);
            readyRt.sizeDelta = new Vector2(360f, 108f);

            var startBtn = UISetup.InstantiateChildWidget<UIButtonWidget>("PrimaryButton", lobbyRt, "StartButton");
            startBtn.SetText(strings.startButton);
            var startRt = startBtn.GetComponent<RectTransform>();
            startRt.anchorMin = new Vector2(0.5f, 0f);
            startRt.anchorMax = new Vector2(0.5f, 0f);
            startRt.anchoredPosition = new Vector2(210f, 74f);
            startRt.sizeDelta = new Vector2(360f, 108f);

            var lobbyStatus = UISetup.CreateTmpText("LobbyStatusText", lobbyRt, theme.bodyExtraBoldFont, theme.minFontSize, theme.accent, TextAlignmentOptions.Center, string.Empty);
            lobbyStatus.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            lobbyStatus.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            lobbyStatus.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            lobbyStatus.rectTransform.sizeDelta = new Vector2(1000f, 42f);

            lobbyRt.gameObject.SetActive(false);

            // Shared toast (rendered above both Main Menu and Private Room)
            sharedToast = UISetup.InstantiateChildWidget<UIToast>("Toast", safe, "MenuToast");
            sharedToast.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -84f);
            sharedToast.gameObject.SetActive(false);

            UISetup.WireFields(ctrl,
                ("theme", theme),
                ("strings", strings),
                ("rootPanel", rootRt.gameObject),
                ("choicePanel", choiceRt.gameObject),
                ("joinCodePanel", joinRt.gameObject),
                ("lobbyPanel", lobbyRt.gameObject),
                ("createRoomButton", createBtn),
                ("joinRoomCardButton", joinCardBtn),
                ("choiceBackButton", choiceBack),
                ("choiceStatusText", choiceStatus),
                ("codeInput", codeInput),
                ("joinConfirmButton", joinConfirmBtn),
                ("joinBackButton", joinBack),
                ("joinErrorText", joinErr),
                ("roomCodeText", roomCodeTxt),
                ("copyCodeButton", copyBtn),
                ("shareCodeButton", shareBtn),
                ("leaveLobbyButton", leaveBtn),
                ("swapTeamButton", swapBtn),
                ("hostSettingsTitleText", settingsTitle),
                ("mapDropdown", mapDropdown),
                ("timeStepper", timeStepper),
                ("capturesStepper", capturesStepper),
                ("teamSizeStepper", teamSizeStepper),
                ("botsToggle", botsToggle),
                ("botCountsRow", botCountsRowRt.gameObject),
                ("totalBotsText", totalBotsTxt),
                ("blueBotsStepper", blueBotsStepper),
                ("orangeBotsStepper", orangeBotsStepper),
                ("readyButton", readyBtn),
                ("startButton", startBtn),
                ("lobbyStatusText", lobbyStatus),
                ("toast", sharedToast));

            WireObjectArray(ctrl, "blueSlotCards", blueSlots);
            WireObjectArray(ctrl, "orangeSlotCards", orangeSlots);

            rootRt.gameObject.SetActive(false);
            return ctrl;
        }

        private static UIButtonWidget CreateCornerBackButton(RectTransform parent, UITheme theme, string label)
        {
            var btn = UISetup.InstantiateChildWidget<UIButtonWidget>("SecondaryButton", parent, "BackButton");
            btn.SetText(label);
            var rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(0f, 0f);
            rt.sizeDelta = new Vector2(240f, 100f);
            return btn;
        }

        private static UIButtonWidget BuildPrivateChoiceCard(RectTransform parent, UITheme theme, string name, Vector2 pos, string title, string subtitle, bool primary)
        {
            var cardRt = UISetup.CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(580f, 380f));
            var bg = cardRt.gameObject.AddComponent<Image>();
            bg.sprite = theme.roundedPanelSprite;
            bg.type = Image.Type.Sliced;
            bg.color = theme.panel;

            var titleTxt = UISetup.CreateTmpText("CardTitle", cardRt, theme.headingFont, 54f, primary ? theme.accent : theme.text, TextAlignmentOptions.Center, title, theme.headingOutlineMaterial);
            titleTxt.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            titleTxt.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            titleTxt.rectTransform.anchoredPosition = new Vector2(0f, -86f);
            titleTxt.rectTransform.sizeDelta = new Vector2(520f, 76f);

            var subTxt = UISetup.CreateTmpText("CardSubtitle", cardRt, theme.bodyFont, theme.minFontSize, theme.textDim, TextAlignmentOptions.Center, subtitle);
            subTxt.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            subTxt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            subTxt.rectTransform.anchoredPosition = new Vector2(0f, 20f);
            subTxt.rectTransform.sizeDelta = new Vector2(490f, 88f);

            var btn = UISetup.InstantiateChildWidget<UIButtonWidget>(primary ? "PrimaryButton" : "SecondaryButton", cardRt, "ActionButton");
            btn.SetText(title);
            var btnRt = btn.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.5f, 0f);
            btnRt.anchorMax = new Vector2(0.5f, 0f);
            btnRt.anchoredPosition = new Vector2(0f, 86f);
            btnRt.sizeDelta = new Vector2(440f, 120f);
            return btn;
        }

        private static UIPlayerCard[] BuildLobbyTeamColumn(string name, RectTransform parent, UITheme theme, string teamName, Color color, Sprite shape, Vector2 centerPos)
        {
            var col = UISetup.CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), centerPos, new Vector2(680f, 410f));
            var bg = col.gameObject.AddComponent<Image>();
            bg.sprite = theme.roundedPanelSprite;
            bg.type = Image.Type.Sliced;
            bg.color = theme.panel;

            var header = UISetup.CreateTmpText("Header", col, theme.headingFont, 44f, color, TextAlignmentOptions.Center, teamName, theme.headingOutlineMaterial);
            header.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            header.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            header.rectTransform.anchoredPosition = new Vector2(0f, -30f);
            header.rectTransform.sizeDelta = new Vector2(360f, 52f);

            var shapeImg = UISetup.CreateHudIcon("Shape", col, shape, color, 34f);
            shapeImg.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            shapeImg.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            shapeImg.rectTransform.anchoredPosition = new Vector2(-120f, -30f);

            var cards = new UIPlayerCard[5];
            for (int i = 0; i < 5; i++)
            {
                var card = UISetup.InstantiateChildWidget<UIPlayerCard>("PlayerCard", col, $"Slot_{i + 1}");
                var crt = card.GetComponent<RectTransform>();
                crt.anchorMin = new Vector2(0.5f, 1f);
                crt.anchorMax = new Vector2(0.5f, 1f);
                crt.anchoredPosition = new Vector2(0f, -88f - i * 68f);
                crt.sizeDelta = new Vector2(620f, 60f);
                cards[i] = card;
            }
            return cards;
        }

        private static UIStepper SpawnScaledStepper(RectTransform parent, string name, Vector2 pos, float scale)
        {
            var stepper = UISetup.InstantiateChildWidget<UIStepper>("Stepper", parent, name);
            var rt = stepper.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.localScale = new Vector3(scale, scale, 1f);
            return stepper;
        }

        private static void BuildLobbyScene(UITheme theme, RoomSettings roomSettings, GameObject roomStatePrefab, GameObject menuPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera styled with theme bg (#1B1F3B)
            var camGo = new GameObject("Main Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = theme.bg;
            cam.fieldOfView = 42f;
            camGo.transform.position = new Vector3(0.4f, 1.5f, -4.6f);
            camGo.transform.rotation = Quaternion.Euler(6f, -6f, 0f);
            camGo.AddComponent<AudioListener>();
            camGo.tag = "MainCamera";

            // Lighting for the 3D idle bandit
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.3f;
            light.color = new Color(1f, 0.96f, 0.88f);
            lightGo.transform.rotation = Quaternion.Euler(32f, -35f, 0f);

            // Stylized low-poly idle bandit on the left half of screen
            CreateMenuBanditShowcase(theme);

            // EventSystem using Input System module
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            esGo.name = "EventSystem";

            // RoomManager (persistent across scenes)
            var mgrGo = new GameObject("RoomManager");
            var mgr = mgrGo.AddComponent<RoomManager>();
            var so = new SerializedObject(mgr);
            var settingsProp = so.FindProperty("settings");
            var prefabProp = so.FindProperty("roomStatePrefab");
            if (settingsProp != null) settingsProp.objectReferenceValue = roomSettings;
            if (prefabProp != null && roomStatePrefab != null)
            {
                prefabProp.objectReferenceValue = roomStatePrefab.GetComponent<NetworkObject>();
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(mgr);

            // Legacy Private Room UI bridge (hidden on Main Menu until user clicks PRIVATE ROOM)
            var uiGo = new GameObject("LobbyDebugUI");
            uiGo.AddComponent<LobbyDebugUI>();

            // Themed Main Menu + Splash + Matchmaking Canvas
            var menuInst = (GameObject)PrefabUtility.InstantiatePrefab(menuPrefab);
            menuInst.name = "MainMenuCanvas";

            EditorSceneManager.SaveScene(scene, LobbyScenePath);
        }

        private static void CreateMenuBanditShowcase(UITheme theme)
        {
            var stage = new GameObject("MenuBanditShowcase");
            stage.transform.position = new Vector3(-1.35f, -0.05f, 0f);

            // Pedestal disc
            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "Pedestal";
            Object.DestroyImmediate(pedestal.GetComponent<Collider>());
            pedestal.transform.SetParent(stage.transform, false);
            pedestal.transform.localPosition = new Vector3(0f, -0.08f, 0f);
            pedestal.transform.localScale = new Vector3(1.5f, 0.08f, 1.5f);
            ApplySimpleColor(pedestal, theme.panelLight);

            // Idle character pivot
            var bandit = new GameObject("BanditIdleCharacter");
            bandit.transform.SetParent(stage.transform, false);
            bandit.transform.localPosition = new Vector3(0f, 1.02f, 0f);
            bandit.AddComponent<MenuCharacterIdle>();

            // Body capsule (Blue team)
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(bandit.transform, false);
            body.transform.localScale = new Vector3(0.85f, 0.95f, 0.85f);
            ApplySimpleColor(body, theme.teamBlue);

            // Visor
            var visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visor.name = "Visor";
            Object.DestroyImmediate(visor.GetComponent<Collider>());
            visor.transform.SetParent(bandit.transform, false);
            visor.transform.localPosition = new Vector3(0f, 0.42f, 0.34f);
            visor.transform.localScale = new Vector3(0.58f, 0.22f, 0.24f);
            ApplySimpleColor(visor, theme.accent);

            // Mini flag held on shoulder
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "FlagPole";
            Object.DestroyImmediate(pole.GetComponent<Collider>());
            pole.transform.SetParent(bandit.transform, false);
            pole.transform.localPosition = new Vector3(-0.52f, 0.35f, -0.1f);
            pole.transform.localScale = new Vector3(0.06f, 0.95f, 0.06f);
            ApplySimpleColor(pole, theme.text);

            var cloth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cloth.name = "FlagCloth";
            Object.DestroyImmediate(cloth.GetComponent<Collider>());
            cloth.transform.SetParent(bandit.transform, false);
            cloth.transform.localPosition = new Vector3(-0.82f, 1.05f, -0.1f);
            cloth.transform.localScale = new Vector3(0.58f, 0.34f, 0.06f);
            ApplySimpleColor(cloth, theme.teamOrange);
        }

        private static void WireObjectArray<T>(Object target, string fieldName, T[] values) where T : Object
        {
            if (target == null || values == null) return;
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            if (prop == null) return;
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ApplySimpleColor(GameObject go, Color color)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            r.sharedMaterial = mat;
        }
    }
}
#endif
