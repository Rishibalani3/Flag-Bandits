#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;
using FlagBandits.UI;

namespace FlagBandits.Editor
{
    /// <summary>
    /// Phase 8b Step 6 setup tool:
    /// Safely upgrades MainMenuCanvas.prefab (SettingsPanel) and GameHUD.prefab
    /// (Respawn, Mortar View, Scoreboard, Pause/ConfirmLeave Popups) without disturbing Steps 1-5 layouts.
    /// </summary>
    public static class Step6UiSetup
    {
        private const string ThemePath = "Assets/_Project/Settings/UITheme.asset";
        private const string StringsPath = "Assets/_Project/Settings/UIStrings.asset";
        private const string MenuPrefabPath = "Assets/_Project/Prefabs/UI/MainMenuCanvas.prefab";
        private const string HudPrefabPath = "Assets/_Project/Prefabs/UI/GameHUD.prefab";

        [MenuItem("Flag Bandits/Setup Step 6 UI (Settings, Scoreboard, Respawn, Mortar, Popups)")]
        public static void SetupStep6()
        {
            UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            UIStrings strings = AssetDatabase.LoadAssetAtPath<UIStrings>(StringsPath);
            if (theme == null || strings == null)
            {
                Debug.LogError("[Step6UiSetup] Missing UITheme or UIStrings. Run Step 1 setup first.");
                return;
            }

            PatchMainMenuPrefab(theme, strings);
            PatchGameHudPrefab(theme, strings);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Step6UiSetup] Phase 8b Step 6 complete: Settings, Scoreboard, Respawn, Mortar View, and Popups wired into prefabs.");
        }

        private static void PatchMainMenuPrefab(UITheme theme, UIStrings strings)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(MenuPrefabPath);
            try
            {
                Transform safe = root.transform.Find("SafeArea") ?? root.transform;
                RemoveIfExists(safe, "SettingsPanel");

                UIToast toast = root.GetComponentInChildren<UIToast>(true);
                SettingsPanelUI settingsPanel = BuildSettingsPanel(safe as RectTransform, theme, strings, toast);

                MenuController menuCtrl = root.GetComponent<MenuController>();
                if (menuCtrl != null)
                {
                    UISetup.WireFields(menuCtrl, ("settingsPanel", settingsPanel));
                }

                PrefabUtility.SaveAsPrefabAsset(root, MenuPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void PatchGameHudPrefab(UITheme theme, UIStrings strings)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(HudPrefabPath);
            try
            {
                Transform safe = root.transform.Find("SafeArea") ?? root.transform;
                RemoveIfExists(safe, "MortarOverlay");
                RemoveIfExists(safe, "RespawnOverlay");
                RemoveIfExists(safe, "ScoreboardOverlay");
                RemoveIfExists(safe, "PausePopup");
                RemoveIfExists(safe, "ConfirmLeavePopup");

                MortarOverlayUI mortar = BuildMortarOverlay(safe as RectTransform, theme, strings);
                RespawnOverlayUI respawn = BuildRespawnOverlay(safe as RectTransform, theme, strings);
                ScoreboardOverlayUI scoreboard = BuildScoreboardOverlay(safe as RectTransform, theme);

                UIPopup pausePopup = UISetup.InstantiateChildWidget<UIPopup>("Popup", safe, "PausePopup");
                pausePopup.gameObject.SetActive(false);

                UIPopup confirmLeavePopup = UISetup.InstantiateChildWidget<UIPopup>("Popup", safe, "ConfirmLeavePopup");
                confirmLeavePopup.gameObject.SetActive(false);

                GameHudUI hudUi = root.GetComponent<GameHudUI>();
                if (hudUi != null)
                {
                    UISetup.WireFields(hudUi,
                        ("pausePopup", pausePopup),
                        ("confirmLeavePopup", confirmLeavePopup),
                        ("scoreboardOverlay", scoreboard));
                }

                // Keep references alive cleanly (avoid unused warning)
                if (mortar != null && respawn != null) { }

                PrefabUtility.SaveAsPrefabAsset(root, HudPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static SettingsPanelUI BuildSettingsPanel(RectTransform parent, UITheme theme, UIStrings strings, UIToast toast)
        {
            var rootRt = UISetup.CreateRect("SettingsPanel", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var scrim = rootRt.gameObject.AddComponent<Image>();
            scrim.color = theme.scrimColor;

            var cardRt = UISetup.CreateRect("Card", rootRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1180f, 760f));
            var cardBg = cardRt.gameObject.AddComponent<Image>();
            cardBg.sprite = theme.roundedPanelSprite;
            cardBg.type = Image.Type.Sliced;
            cardBg.color = theme.panel;

            var title = UISetup.CreateTmpText("Title", cardRt, theme.headingFont, 58f, theme.text, TextAlignmentOptions.MidlineLeft, strings.settingsButton, theme.headingOutlineMaterial);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            title.rectTransform.pivot = new Vector2(0f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(40f, -24f);
            title.rectTransform.sizeDelta = new Vector2(480f, 72f);

            var closeBtn = UISetup.InstantiateChildWidget<UIButtonWidget>("SecondaryButton", cardRt, "CloseButton");
            closeBtn.SetText("✕");
            var closeRt = closeBtn.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 1f);
            closeRt.anchorMax = new Vector2(1f, 1f);
            closeRt.pivot = new Vector2(1f, 1f);
            closeRt.anchoredPosition = new Vector2(-24f, -20f);
            closeRt.sizeDelta = new Vector2(88f, 80f);

            // Tabs
            var controlsTab = CreateTabBtn(cardRt, strings.controlsTab, new Vector2(-390f, 232f));
            var audioTab = CreateTabBtn(cardRt, strings.audioTab, new Vector2(-130f, 232f));
            var graphicsTab = CreateTabBtn(cardRt, strings.graphicsTab, new Vector2(130f, 232f));
            var accountTab = CreateTabBtn(cardRt, strings.accountTab, new Vector2(390f, 232f));

            // Controls page
            var controlsPage = UISetup.CreateRect("ControlsPage", cardRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var (sensSlider, sensVal) = CreateSliderRow(controlsPage, theme, "Sensitivity", 0.2f, 3.0f, 1.0f, new Vector2(0f, 52f));
            var invertToggle = UISetup.InstantiateChildWidget<UIToggle>("Toggle", controlsPage, "InvertYToggle");
            var invRt = invertToggle.GetComponent<RectTransform>();
            invRt.anchorMin = new Vector2(0.5f, 0.5f);
            invRt.anchorMax = new Vector2(0.5f, 0.5f);
            invRt.anchoredPosition = new Vector2(0f, -86f);
            invRt.localScale = new Vector3(0.88f, 0.88f, 1f);

            // Audio page
            var audioPage = UISetup.CreateRect("AudioPage", cardRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var (masterSlider, masterVal) = CreateSliderRow(audioPage, theme, "Master", 0f, 1f, 1f, new Vector2(0f, 80f));
            var (musicSlider, musicVal) = CreateSliderRow(audioPage, theme, "Music", 0f, 1f, 0.7f, new Vector2(0f, -34f));
            var (sfxSlider, sfxVal) = CreateSliderRow(audioPage, theme, "SFX", 0f, 1f, 1f, new Vector2(0f, -148f));
            audioPage.gameObject.SetActive(false);

            // Graphics page
            var graphicsPage = UISetup.CreateRect("GraphicsPage", cardRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var qLabel = UISetup.CreateTmpText("QualityLabel", graphicsPage, theme.bodyExtraBoldFont, theme.bodyFontSize, theme.text, TextAlignmentOptions.Center, "Quality");
            qLabel.rectTransform.anchoredPosition = new Vector2(0f, 92f);
            qLabel.rectTransform.sizeDelta = new Vector2(400f, 52f);
            var qLow = CreateOptionBtn(graphicsPage, "Low", new Vector2(-240f, 16f), 200f);
            var qMed = CreateOptionBtn(graphicsPage, "Medium", new Vector2(0f, 16f), 220f);
            var qHigh = CreateOptionBtn(graphicsPage, "High", new Vector2(240f, 16f), 200f);

            var fLabel = UISetup.CreateTmpText("FpsLabel", graphicsPage, theme.bodyExtraBoldFont, theme.bodyFontSize, theme.text, TextAlignmentOptions.Center, "Frame Rate");
            fLabel.rectTransform.anchoredPosition = new Vector2(0f, -84f);
            fLabel.rectTransform.sizeDelta = new Vector2(400f, 52f);
            var fps30 = CreateOptionBtn(graphicsPage, "30 FPS", new Vector2(-140f, -160f), 220f);
            var fps60 = CreateOptionBtn(graphicsPage, "60 FPS", new Vector2(140f, -160f), 220f);
            graphicsPage.gameObject.SetActive(false);

            // Account page
            var accountPage = UISetup.CreateRect("AccountPage", cardRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var accLbl = UISetup.CreateTmpText("NameLabel", accountPage, theme.bodyExtraBoldFont, theme.bodyFontSize, theme.text, TextAlignmentOptions.Center, "Player Name");
            accLbl.rectTransform.anchoredPosition = new Vector2(0f, 76f);
            accLbl.rectTransform.sizeDelta = new Vector2(420f, 52f);

            var inputRt = UISetup.CreateRect("NameInput", accountPage, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(520f, 92f));
            var inputBg = inputRt.gameObject.AddComponent<Image>();
            inputBg.sprite = theme.pillSprite;
            inputBg.type = Image.Type.Sliced;
            inputBg.color = theme.panelLight;
            var ta = UISetup.CreateRect("TextArea", inputRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            ta.offsetMin = new Vector2(28f, 8f);
            ta.offsetMax = new Vector2(-28f, -8f);
            ta.gameObject.AddComponent<RectMask2D>();
            var tTmp = UISetup.CreateTmpText("Text", ta, theme.bodyExtraBoldFont, theme.bodyFontSize, theme.text, TextAlignmentOptions.MidlineLeft, "Bandit");
            UISetup.StretchFull(tTmp.rectTransform, 0f);
            var nameInput = inputRt.gameObject.AddComponent<TMP_InputField>();
            nameInput.textViewport = ta;
            nameInput.textComponent = tTmp;
            nameInput.characterLimit = 14;

            var saveNameBtn = UISetup.InstantiateChildWidget<UIButtonWidget>("PrimaryButton", accountPage, "SaveNameButton");
            saveNameBtn.SetText("SAVE NAME");
            var snRt = saveNameBtn.GetComponent<RectTransform>();
            snRt.anchorMin = new Vector2(0.5f, 0.5f);
            snRt.anchorMax = new Vector2(0.5f, 0.5f);
            snRt.anchoredPosition = new Vector2(0f, -138f);
            snRt.sizeDelta = new Vector2(360f, 100f);
            accountPage.gameObject.SetActive(false);

            var ctrl = rootRt.gameObject.AddComponent<SettingsPanelUI>();
            UISetup.WireFields(ctrl,
                ("theme", theme),
                ("strings", strings),
                ("card", cardRt),
                ("closeButton", closeBtn),
                ("controlsTabButton", controlsTab),
                ("audioTabButton", audioTab),
                ("graphicsTabButton", graphicsTab),
                ("accountTabButton", accountTab),
                ("controlsPage", controlsPage.gameObject),
                ("audioPage", audioPage.gameObject),
                ("graphicsPage", graphicsPage.gameObject),
                ("accountPage", accountPage.gameObject),
                ("sensitivitySlider", sensSlider),
                ("sensitivityValueText", sensVal),
                ("invertYToggle", invertToggle),
                ("masterVolumeSlider", masterSlider),
                ("masterValueText", masterVal),
                ("musicVolumeSlider", musicSlider),
                ("musicValueText", musicVal),
                ("sfxVolumeSlider", sfxSlider),
                ("sfxValueText", sfxVal),
                ("qualityLowButton", qLow),
                ("qualityMedButton", qMed),
                ("qualityHighButton", qHigh),
                ("fps30Button", fps30),
                ("fps60Button", fps60),
                ("nameInput", nameInput),
                ("saveNameButton", saveNameBtn),
                ("toast", toast));

            rootRt.gameObject.SetActive(false);
            return ctrl;
        }

        private static UIButtonWidget CreateTabBtn(RectTransform parent, string label, Vector2 pos)
        {
            var btn = UISetup.InstantiateChildWidget<UIButtonWidget>("SecondaryButton", parent, $"{label}Tab");
            btn.SetText(label);
            var rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(236f, 76f);
            return btn;
        }

        private static UIButtonWidget CreateOptionBtn(RectTransform parent, string label, Vector2 pos, float width)
        {
            var btn = UISetup.InstantiateChildWidget<UIButtonWidget>("SecondaryButton", parent, $"{label}Btn");
            btn.SetText(label);
            var rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(width, 84f);
            return btn;
        }

        private static (Slider, TMP_Text) CreateSliderRow(RectTransform parent, UITheme theme, string label, float min, float max, float val, Vector2 pos)
        {
            var row = UISetup.CreateRect($"{label}Row", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(880f, 72f));
            var lbl = UISetup.CreateTmpText("Label", row, theme.bodyFont, theme.bodyFontSize, theme.text, TextAlignmentOptions.MidlineLeft, label);
            lbl.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            lbl.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            lbl.rectTransform.pivot = new Vector2(0f, 0.5f);
            lbl.rectTransform.anchoredPosition = Vector2.zero;
            lbl.rectTransform.sizeDelta = new Vector2(240f, 60f);

            var sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(row, false);
            var sRt = sliderGo.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.5f, 0.5f);
            sRt.anchorMax = new Vector2(0.5f, 0.5f);
            sRt.anchoredPosition = new Vector2(20f, 0f);
            sRt.sizeDelta = new Vector2(420f, 44f);

            var bgRt = UISetup.CreateRect("Background", sRt, new Vector2(0f, 0.35f), new Vector2(1f, 0.65f), Vector2.zero, Vector2.zero);
            var bgImg = bgRt.gameObject.AddComponent<Image>();
            bgImg.sprite = theme.pillSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = theme.panelLight;

            var fillArea = UISetup.CreateRect("FillArea", sRt, new Vector2(0f, 0.35f), new Vector2(1f, 0.65f), Vector2.zero, Vector2.zero);
            var fillRt = UISetup.CreateRect("Fill", fillArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var fillImg = fillRt.gameObject.AddComponent<Image>();
            fillImg.sprite = theme.pillSprite;
            fillImg.type = Image.Type.Sliced;
            fillImg.color = theme.accent;

            var handleArea = UISetup.CreateRect("HandleArea", sRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var handleRt = UISetup.CreateRect("Handle", handleArea, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(44f, 44f));
            var handleImg = handleRt.gameObject.AddComponent<Image>();
            handleImg.sprite = theme.circleSprite;
            handleImg.color = theme.text;

            var slider = sliderGo.GetComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = val;
            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handleImg;

            var valTxt = UISetup.CreateTmpText("Value", row, theme.bodyExtraBoldFont, theme.minFontSize, theme.accent, TextAlignmentOptions.MidlineRight, "100%");
            valTxt.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            valTxt.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            valTxt.rectTransform.pivot = new Vector2(1f, 0.5f);
            valTxt.rectTransform.anchoredPosition = Vector2.zero;
            valTxt.rectTransform.sizeDelta = new Vector2(150f, 52f);

            return (slider, valTxt);
        }

        private static MortarOverlayUI BuildMortarOverlay(RectTransform safe, UITheme theme, UIStrings strings)
        {
            var rootRt = UISetup.CreateRect("MortarOverlay", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Top-right EXIT button
            var exitBtn = UISetup.InstantiateChildWidget<UIButtonWidget>("SecondaryButton", rootRt, "MortarExitButton");
            exitBtn.SetText(strings.exitButton);
            exitBtn.SetColors(theme.danger, theme.text);
            var exitRt = exitBtn.GetComponent<RectTransform>();
            exitRt.anchorMin = new Vector2(1f, 1f);
            exitRt.anchorMax = new Vector2(1f, 1f);
            exitRt.pivot = new Vector2(1f, 1f);
            exitRt.anchoredPosition = new Vector2(0f, -140f);
            exitRt.sizeDelta = new Vector2(200f, 88f);

            // Exposed warning icon (top-center below header)
            var warnRt = UISetup.CreateRect("ExposedWarning", rootRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -210f), new Vector2(440f, 64f));
            var warnBg = warnRt.gameObject.AddComponent<Image>();
            warnBg.sprite = theme.pillSprite;
            warnBg.type = Image.Type.Sliced;
            warnBg.color = theme.danger;
            var warnTxt = UISetup.CreateTmpText("WarningText", warnRt, theme.headingFont, 34f, theme.text, TextAlignmentOptions.Center, "⚠ ENEMY NEARBY!", theme.headingOutlineMaterial);
            UISetup.StretchFull(warnTxt.rectTransform, 0f);
            warnRt.gameObject.SetActive(false);

            // Bottom-right Reload Ring
            var ringBgRt = UISetup.CreateRect("ReloadRingBg", rootRt, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-120f, 120f), new Vector2(156f, 156f));
            var ringBg = ringBgRt.gameObject.AddComponent<Image>();
            ringBg.sprite = theme.ringSprite;
            ringBg.color = theme.panel;

            var ringFillRt = UISetup.CreateRect("ReloadRingFill", ringBgRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var ringFill = ringFillRt.gameObject.AddComponent<Image>();
            ringFill.sprite = theme.ringSprite;
            ringFill.type = Image.Type.Filled;
            ringFill.fillMethod = Image.FillMethod.Radial360;
            ringFill.fillOrigin = (int)Image.Origin360.Top;
            ringFill.fillAmount = 1f;
            ringFill.color = theme.success;

            var statusTxt = UISetup.CreateTmpText("ReloadStatus", ringBgRt, theme.headingFont, 32f, theme.text, TextAlignmentOptions.Center, "READY", theme.headingOutlineMaterial);
            UISetup.StretchFull(statusTxt.rectTransform, 0f);

            var ctrl = rootRt.gameObject.AddComponent<MortarOverlayUI>();
            UISetup.WireFields(ctrl,
                ("theme", theme),
                ("strings", strings),
                ("rootPanel", rootRt.gameObject),
                ("exitButton", exitBtn),
                ("reloadRingFill", ringFill),
                ("reloadStatusText", statusTxt),
                ("exposedWarningRoot", warnRt.gameObject));

            rootRt.gameObject.SetActive(false);
            return ctrl;
        }

        private static RespawnOverlayUI BuildRespawnOverlay(RectTransform safe, UITheme theme, UIStrings strings)
        {
            var rootRt = UISetup.CreateRect("RespawnOverlay", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Killed-by card
            var kbRt = UISetup.CreateRect("KilledByCard", rootRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 140f), new Vector2(720f, 96f));
            var kbBg = kbRt.gameObject.AddComponent<Image>();
            kbBg.sprite = theme.roundedPanelSprite;
            kbBg.type = Image.Type.Sliced;
            kbBg.color = theme.danger;
            var kbTxt = UISetup.CreateTmpText("KilledByText", kbRt, theme.headingFont, 40f, theme.text, TextAlignmentOptions.Center, "Killed by Enemy", theme.headingOutlineMaterial);
            UISetup.StretchFull(kbTxt.rectTransform, 12f);
            kbRt.gameObject.SetActive(false);

            // Respawn Choice Panel
            var choiceRt = UISetup.CreateRect("RespawnChoiceRoot", rootRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 200f), new Vector2(1140f, 210f));
            var choiceBg = choiceRt.gameObject.AddComponent<Image>();
            choiceBg.sprite = theme.roundedPanelSprite;
            choiceBg.type = Image.Type.Sliced;
            choiceBg.color = theme.panel;

            var timerTxt = UISetup.CreateTmpText("RespawnTimerText", choiceRt, theme.headingFont, 42f, theme.accent, TextAlignmentOptions.Center, "RESPAWNING IN 3.0s", theme.headingOutlineMaterial);
            timerTxt.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            timerTxt.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            timerTxt.rectTransform.anchoredPosition = new Vector2(0f, -38f);
            timerTxt.rectTransform.sizeDelta = new Vector2(600f, 52f);

            var baseBtn = CreateOptionBtn(choiceRt, "🏠 Base", new Vector2(-340f, -36f), 320f);
            var mate1Btn = CreateOptionBtn(choiceRt, "Teammate 1", new Vector2(0f, -36f), 320f);
            var mate2Btn = CreateOptionBtn(choiceRt, "Teammate 2", new Vector2(340f, -36f), 320f);
            choiceRt.gameObject.SetActive(false);

            var ctrl = rootRt.gameObject.AddComponent<RespawnOverlayUI>();
            UISetup.WireFields(ctrl,
                ("theme", theme),
                ("strings", strings),
                ("killedByCard", kbRt.gameObject),
                ("killedByText", kbTxt),
                ("respawnChoiceRoot", choiceRt.gameObject),
                ("respawnTimerText", timerTxt),
                ("baseSpawnButton", baseBtn),
                ("teammateSlot1Button", mate1Btn),
                ("teammateSlot2Button", mate2Btn));

            return ctrl;
        }

        private static ScoreboardOverlayUI BuildScoreboardOverlay(RectTransform safe, UITheme theme)
        {
            var rootRt = UISetup.CreateRect("ScoreboardOverlay", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var panelRt = UISetup.CreateRect("ScoreboardPanel", rootRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1420f, 620f));
            var bg = panelRt.gameObject.AddComponent<Image>();
            bg.sprite = theme.roundedPanelSprite;
            bg.type = Image.Type.Sliced;
            bg.color = theme.bg;

            var blueHdr = UISetup.CreateTmpText("BlueHeader", panelRt, theme.headingFont, 44f, theme.teamBlue, TextAlignmentOptions.MidlineLeft, "◆ BLUE  —  0", theme.headingOutlineMaterial);
            blueHdr.rectTransform.anchoredPosition = new Vector2(-340f, 240f);
            blueHdr.rectTransform.sizeDelta = new Vector2(640f, 56f);

            var orangeHdr = UISetup.CreateTmpText("OrangeHeader", panelRt, theme.headingFont, 44f, theme.teamOrange, TextAlignmentOptions.MidlineLeft, "▲ ORANGE  —  0", theme.headingOutlineMaterial);
            orangeHdr.rectTransform.anchoredPosition = new Vector2(340f, 240f);
            orangeHdr.rectTransform.sizeDelta = new Vector2(640f, 56f);

            var blueRows = UISetup.CreateTmpText("BlueRows", panelRt, theme.bodyFont, theme.minFontSize, theme.text, TextAlignmentOptions.TopLeft, "");
            blueRows.rectTransform.anchoredPosition = new Vector2(-340f, -30f);
            blueRows.rectTransform.sizeDelta = new Vector2(640f, 440f);

            var orangeRows = UISetup.CreateTmpText("OrangeRows", panelRt, theme.bodyFont, theme.minFontSize, theme.text, TextAlignmentOptions.TopLeft, "");
            orangeRows.rectTransform.anchoredPosition = new Vector2(340f, -30f);
            orangeRows.rectTransform.sizeDelta = new Vector2(640f, 440f);

            panelRt.gameObject.SetActive(false);

            var ctrl = rootRt.gameObject.AddComponent<ScoreboardOverlayUI>();
            UISetup.WireFields(ctrl,
                ("theme", theme),
                ("panelRoot", panelRt.gameObject),
                ("blueRowsText", blueRows),
                ("orangeRowsText", orangeRows),
                ("blueScoreHeaderText", blueHdr),
                ("orangeScoreHeaderText", orangeHdr));

            return ctrl;
        }

        private static void RemoveIfExists(Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
        }
    }
}
#endif
