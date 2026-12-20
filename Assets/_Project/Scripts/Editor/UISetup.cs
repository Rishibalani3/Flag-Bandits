#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using FlagBandits.UI;

namespace FlagBandits.Editor
{
    /// <summary>
    /// Phase 8b Step 1 setup tool:
    /// Imports TMP Essentials if absent, generates sprites & TMP fonts, populates UITheme & UIStrings,
    /// and saves all 16 core reusable UI prefabs under Assets/_Project/Prefabs/UI/.
    /// </summary>
    public static class UISetup
    {
        private const string ThemePath = "Assets/_Project/Settings/UITheme.asset";
        private const string StringsPath = "Assets/_Project/Settings/UIStrings.asset";
        private const string PrefabFolder = "Assets/_Project/Prefabs/UI";
        private const string TmpSettingsFile = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const string TmpEssentialsPkg = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";

        private static bool pendingAfterTmpImport;

        [MenuItem("Flag Bandits/Setup UI Foundation (Phase 8b Step 1)")]
        public static void SetupUIFoundation()
        {
            if (!File.Exists(TmpSettingsFile))
            {
                string pkgFullPath = Path.GetFullPath(TmpEssentialsPkg);
                if (!File.Exists(pkgFullPath))
                {
                    Debug.LogError($"[UISetup] TMP Essential Resources package not found at: {pkgFullPath}");
                    return;
                }

                pendingAfterTmpImport = true;
                AssetDatabase.importPackageCompleted -= OnTmpEssentialsImported;
                AssetDatabase.importPackageCompleted += OnTmpEssentialsImported;
                Debug.Log("[UISetup] Importing TMP Essential Resources first...");
                AssetDatabase.ImportPackage(pkgFullPath, false);
                return;
            }

            BuildAllAssetsAndPrefabs();
        }

        private static void OnTmpEssentialsImported(string packageName)
        {
            if (packageName != "TMP Essential Resources") return;
            AssetDatabase.importPackageCompleted -= OnTmpEssentialsImported;

            if (!pendingAfterTmpImport) return;
            pendingAfterTmpImport = false;
            EditorApplication.delayCall += BuildAllAssetsAndPrefabs;
        }

        private static void BuildAllAssetsAndPrefabs()
        {
            Directory.CreateDirectory(PrefabFolder);

            UITheme theme = EnsureThemeAsset();
            UIStrings strings = EnsureStringsAsset();

            UIArtGenerator.GenerateAllSprites(theme);
            UIArtGenerator.GenerateAllFonts(theme);

            EditorUtility.SetDirty(theme);
            EditorUtility.SetDirty(strings);
            AssetDatabase.SaveAssets();

            BuildPrimaryButton(theme, strings);
            BuildSecondaryButton(theme, strings);
            BuildIconButton(theme);
            BuildPanelPrefab(theme);
            BuildPopupPrefab(theme, strings);
            BuildToastPrefab(theme, strings);
            BuildTeamBadgePrefab(theme, strings);
            BuildPlayerCardPrefab(theme, strings);
            BuildStepperPrefab(theme);
            BuildTogglePrefab(theme);
            BuildDropdownPrefab(theme);
            BuildCodeInputPrefab(theme);
            BuildFlagStatusIconPrefab(theme, strings);
            BuildKillFeedItemPrefab(theme);
            BuildOffscreenArrowPrefab(theme);
            BuildBannerPrefab(theme, strings);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[UISetup] Phase 8b Step 1 complete: fonts, sprites, UITheme, UIStrings, and all 16 core UI prefabs built.");
        }

        [MenuItem("Flag Bandits/Preview Core UI Prefabs (Temp Scene)")]
        public static void PreviewCorePrefabs()
        {
            UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            if (theme == null || theme.headingFont == null)
            {
                Debug.LogWarning("[UISetup] Run 'Flag Bandits/Setup UI Foundation (Phase 8b Step 1)' first.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = theme.bg;
            camGo.tag = "MainCamera";

            var canvasGo = new GameObject("UIPreviewCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            theme.ApplyCanvasScaler(canvasGo.GetComponent<CanvasScaler>());

            var safeGo = CreateRect("SafeArea", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safeGo.gameObject.AddComponent<SafeAreaFitter>().Configure(theme, true);

            SpawnPreview(safeGo, "PrimaryButton", new Vector2(-620f, 340f));
            SpawnPreview(safeGo, "SecondaryButton", new Vector2(-620f, 160f));
            SpawnPreview(safeGo, "IconButton", new Vector2(-840f, 0f));
            SpawnPreview(safeGo, "TeamBadge", new Vector2(-600f, 0f));
            SpawnPreview(safeGo, "Toggle", new Vector2(-580f, -150f));
            SpawnPreview(safeGo, "Stepper", new Vector2(-500f, -310f));
            SpawnPreview(safeGo, "PlayerCard", new Vector2(120f, 340f));
            SpawnPreview(safeGo, "Dropdown", new Vector2(120f, 170f));
            SpawnPreview(safeGo, "CodeInput", new Vector2(180f, 0f));
            SpawnPreview(safeGo, "FlagStatusIcon", new Vector2(20f, -170f));
            SpawnPreview(safeGo, "OffscreenArrow", new Vector2(280f, -170f));
            SpawnPreview(safeGo, "KillFeedItem", new Vector2(140f, -320f));
            SpawnPreview(safeGo, "Toast", new Vector2(560f, 430f));

            Debug.Log("[UISetup] Opened temporary Core UI Prefab showcase scene (unsaved).");
        }

        private static void SpawnPreview(RectTransform parent, string prefabName, Vector2 pos)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{prefabName}.prefab");
            if (prefab == null) return;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.GetComponent<RectTransform>().anchoredPosition = pos;
        }

        private static UITheme EnsureThemeAsset()
        {
            var theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<UITheme>();
                AssetDatabase.CreateAsset(theme, ThemePath);
            }
            return theme;
        }

        private static UIStrings EnsureStringsAsset()
        {
            var strings = AssetDatabase.LoadAssetAtPath<UIStrings>(StringsPath);
            if (strings == null)
            {
                strings = ScriptableObject.CreateInstance<UIStrings>();
                AssetDatabase.CreateAsset(strings, StringsPath);
            }
            return strings;
        }

        // ------------------------------------------------------------------
        // Prefab Builders (16 core components from docs/design/UI_DESIGN.md)
        // ------------------------------------------------------------------

        private static void BuildPrimaryButton(UITheme theme, UIStrings strings)
        {
            BuildButtonPrefab("PrimaryButton", theme, theme.mainButtonSize, theme.accent, theme.darkTextOnAccent,
                strings.playButton, theme.headingFont, 48f, null);
        }

        private static void BuildSecondaryButton(UITheme theme, UIStrings strings)
        {
            BuildButtonPrefab("SecondaryButton", theme, theme.standardButtonSize, theme.panelLight, theme.text,
                strings.privateRoomButton, theme.headingFont, theme.bodyFontSize, null);
        }

        private static void BuildIconButton(UITheme theme)
        {
            BuildButtonPrefab("IconButton", theme, theme.minTouchTarget, theme.panelLight, theme.text,
                null, theme.headingFont, theme.minFontSize, theme.gearSprite);
        }

        private static void BuildButtonPrefab(
            string name,
            UITheme theme,
            Vector2 size,
            Color bgColor,
            Color fgColor,
            string labelText,
            TMP_FontAsset font,
            float fontSize,
            Sprite iconSprite)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(UIButtonFeedback), typeof(UIButtonWidget));
            try
            {
                var rt = root.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(Mathf.Max(size.x, theme.minTouchTarget.x), Mathf.Max(size.y, theme.minTouchTarget.y));

                var bg = root.GetComponent<Image>();
                bg.sprite = theme.roundedPanelSprite;
                bg.type = Image.Type.Sliced;
                bg.color = bgColor;

                var btn = root.GetComponent<Button>();
                btn.targetGraphic = bg;

                var feedback = root.GetComponent<UIButtonFeedback>();
                feedback.SetTheme(theme);

                Image iconImg = null;
                if (iconSprite != null)
                {
                    var iconRt = CreateRect("Icon", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f));
                    iconImg = iconRt.gameObject.AddComponent<Image>();
                    iconImg.sprite = iconSprite;
                    iconImg.color = fgColor;
                    iconImg.raycastTarget = false;
                }

                TMP_Text label = null;
                if (!string.IsNullOrEmpty(labelText))
                {
                    label = CreateTmpText("Label", rt, font, fontSize, fgColor, TextAlignmentOptions.Center, labelText);
                    StretchFull(label.rectTransform, 24f);
                }

                WireFields(root.GetComponent<UIButtonWidget>(), ("theme", theme), ("button", btn), ("background", bg), ("icon", iconImg), ("label", label));
                SavePrefab(root, name);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void BuildPanelPrefab(UITheme theme)
        {
            var root = new GameObject("Panel", typeof(RectTransform), typeof(Image), typeof(UIPanelWidget));
            try
            {
                var rt = root.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(640f, 420f);

                var bg = root.GetComponent<Image>();
                bg.sprite = theme.roundedPanelSprite;
                bg.type = Image.Type.Sliced;
                bg.color = theme.panel;

                var outlineRt = CreateRect("Outline", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var outline = outlineRt.gameObject.AddComponent<Image>();
                outline.sprite = theme.roundedOutlineSprite;
                outline.type = Image.Type.Sliced;
                outline.color = theme.panelLight;
                outline.raycastTarget = false;

                WireFields(root.GetComponent<UIPanelWidget>(), ("theme", theme), ("background", bg));
                SavePrefab(root, "Panel");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void BuildPopupPrefab(UITheme theme, UIStrings strings)
        {
            var root = new GameObject("Popup", typeof(RectTransform), typeof(UIPopup));
            try
            {
                var rootRt = root.GetComponent<RectTransform>();
                StretchFull(rootRt, 0f);

                var scrimRt = CreateRect("Scrim", rootRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var scrim = scrimRt.gameObject.AddComponent<Image>();
                scrim.color = theme.scrimColor;

                var cardRt = CreateRect("Card", rootRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940f, 540f));
                var cardBg = cardRt.gameObject.AddComponent<Image>();
                cardBg.sprite = theme.roundedPanelSprite;
                cardBg.type = Image.Type.Sliced;
                cardBg.color = theme.panel;

                var title = CreateTmpText("Title", cardRt, theme.headingFont, theme.headingFontSize, theme.text, TextAlignmentOptions.Center, "POPUP TITLE");
                SetTopBox(title.rectTransform, 44f, 96f, 48f);

                var msg = CreateTmpText("Message", cardRt, theme.bodyFont, theme.bodyFontSize, theme.textDim, TextAlignmentOptions.Center, "Message details go here.");
                StretchFull(msg.rectTransform, 56f);
                msg.rectTransform.offsetMin = new Vector2(56f, 180f);
                msg.rectTransform.offsetMax = new Vector2(-56f, -156f);

                var btnRow = CreateRect("Buttons", cardRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(780f, 128f));
                var hlg = btnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 32f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;

                var secondary = InstantiateChildWidget<UIButtonWidget>("SecondaryButton", btnRow, "CancelButton");
                secondary.SetText(strings.cancelButton);
                var primary = InstantiateChildWidget<UIButtonWidget>("SecondaryButton", btnRow, "ConfirmButton");
                primary.SetText(strings.confirmButton);
                primary.SetColors(theme.accent, theme.darkTextOnAccent);

                WireFields(root.GetComponent<UIPopup>(),
                    ("theme", theme), ("scrim", scrim), ("card", cardRt),
                    ("titleText", title), ("messageText", msg),
                    ("primaryButton", primary), ("secondaryButton", secondary));

                SavePrefab(root, "Popup");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void BuildToastPrefab(UITheme theme, UIStrings strings)
        {
            var root = new GameObject("Toast", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(UIToast));
            try
            {
                var rt = root.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -48f);
                rt.sizeDelta = new Vector2(640f, 96f);

                var bg = root.GetComponent<Image>();
                bg.sprite = theme.roundedPanelSprite;
                bg.type = Image.Type.Sliced;
                bg.color = theme.panelLight;
                bg.raycastTarget = false;

                var msg = CreateTmpText("Message", rt, theme.bodyFont, theme.minFontSize, theme.text, TextAlignmentOptions.Center, strings.codeCopiedToast);
                StretchFull(msg.rectTransform, 24f);

                WireFields(root.GetComponent<UIToast>(), ("theme", theme), ("canvasGroup", root.GetComponent<CanvasGroup>()), ("messageText", msg));
                SavePrefab(root, "Toast");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void BuildTeamBadgePrefab(UITheme theme, UIStrings strings)
        {
            var root = new GameObject("TeamBadge", typeof(RectTransform), typeof(Image), typeof(UITeamBadge));
            try
            {
                var rt = root.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(240f, 84f);

                var bg = root.GetComponent<Image>();
                bg.sprite = theme.roundedPanelSprite;
                bg.type = Image.Type.Sliced;
                bg.color = theme.teamBlue;

                var hlg = root.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(24, 24, 12, 12);
                hlg.spacing = 14f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;

                var shapeRt = CreateRect("ShapeIcon", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44f, 44f));
                var shapeImg = shapeRt.gameObject.AddComponent<Image>();
                shapeImg.sprite = theme.diamondSprite;
                shapeImg.color = theme.text;
                shapeImg.raycastTarget = false;

                var label = CreateTmpText("TeamLabel", rt, theme.headingFont, theme.bodyFontSize, theme.text, TextAlignmentOptions.MidlineLeft, strings.teamBlueName);
                label.rectTransform.sizeDelta = new Vector2(130f, 60f);

                WireFields(root.GetComponent<UITeamBadge>(), ("theme", theme), ("background", bg), ("shapeIcon", shapeImg), ("teamLabel", label));
                SavePrefab(root, "TeamBadge");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void BuildPlayerCardPrefab(UITheme theme, UIStrings strings)
        {
            var root = new GameObject("PlayerCard", typeof(RectTransform), typeof(Image), typeof(UIPlayerCard));
            try
            {
                var rt = root.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(620f, 120f);

                var bg = root.GetComponent<Image>();
                bg.sprite = theme.roundedPanelSprite;
                bg.type = Image.Type.Sliced;
                bg.color = theme.panelLight;

                var stripRt = CreateRect("TeamShape", rt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(44f, 0f), new Vector2(44f, 44f));
                var stripImg = stripRt.gameObject.AddComponent<Image>();
                stripImg.sprite = theme.diamondSprite;
                stripImg.color = theme.teamBlue;

                var crownRt = CreateRect("HostCrown", rt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(104f, 0f), new Vector2(40f, 40f));
                var crownImg = crownRt.gameObject.AddComponent<Image>();
                crownImg.sprite = theme.crownSprite;
                crownImg.color = theme.accent;

                var nameText = CreateTmpText("NameText", rt, theme.bodyFont, theme.bodyFontSize, theme.text, TextAlignmentOptions.MidlineLeft, "Player");
                nameText.rectTransform.anchorMin = new Vector2(0f, 0f);
                nameText.rectTransform.anchorMax = new Vector2(1f, 1f);
                nameText.rectTransform.offsetMin = new Vector2(140f, 10f);
                nameText.rectTransform.offsetMax = new Vector2(-170f, -10f);

                var botTagRt = CreateRect("BotTag", rt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-128f, 0f), new Vector2(96f, 52f));
                var botBg = botTagRt.gameObject.AddComponent<Image>();
                botBg.sprite = theme.roundedPanelSprite;
                botBg.type = Image.Type.Sliced;
                botBg.color = theme.accent;
                var botTxt = CreateTmpText("BotText", botTagRt, theme.bodyExtraBoldFont, theme.minFontSize, theme.darkTextOnAccent, TextAlignmentOptions.Center, strings.botBadge);
                StretchFull(botTxt.rectTransform, 4f);
                botTagRt.gameObject.SetActive(false);

                var readyRt = CreateRect("ReadyIcon", rt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-46f, 0f), new Vector2(44f, 44f));
                var readyImg = readyRt.gameObject.AddComponent<Image>();
                readyImg.sprite = theme.checkSprite;
                readyImg.color = theme.success;

                WireFields(root.GetComponent<UIPlayerCard>(),
                    ("theme", theme), ("background", bg), ("teamShapeStrip", stripImg),
                    ("nameText", nameText), ("hostCrownObj", crownRt.gameObject),
                    ("botTagObj", botTagRt.gameObject), ("botTagText", botTxt), ("readyIcon", readyImg));

                SavePrefab(root, "PlayerCard");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void BuildStepperPrefab(UITheme theme)
        {
            var root = new GameObject("Stepper", typeof(RectTransform), typeof(Image), typeof(UIStepper));
            try
            {
                var rt = root.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(760f, theme.minTouchTarget.y);

                var bg = root.GetComponent<Image>();
                bg.sprite = theme.roundedPanelSprite;
                bg.type = Image.Type.Sliced;
                bg.color = theme.panel;

                var label = CreateTmpText("Label", rt, theme.bodyFont, theme.bodyFontSize, theme.text, TextAlignmentOptions.MidlineLeft, "Setting");
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = new Vector2(0.48f, 1f);
                label.rectTransform.offsetMin = new Vector2(28f, 0f);
                label.rectTransform.offsetMax = new Vector2(-8f, 0f);

                var minus = CreateStepperButton("MinusButton", rt, theme, "-", new Vector2(-310f, 0f));
                var valueText = CreateTmpText("ValueText", rt, theme.bodyExtraBoldFont, theme.bodyFontSize, theme.accent, TextAlignmentOptions.Center, "3");
                valueText.rectTransform.anchorMin = new Vector2(1f, 0.5f);
                valueText.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                valueText.rectTransform.anchoredPosition = new Vector2(-190f, 0f);
                valueText.rectTransform.sizeDelta = new Vector2(120f, theme.minTouchTarget.y);

                var plus = CreateStepperButton("PlusButton", rt, theme, "+", new Vector2(-68f, 0f));

                WireFields(root.GetComponent<UIStepper>(),
                    ("theme", theme), ("labelText", label), ("valueText", valueText),
                    ("minusButton", minus), ("plusButton", plus));

                SavePrefab(root, "Stepper");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static Button CreateStepperButton(string name, RectTransform parent, UITheme theme, string glyph, Vector2 pos)
        {
            var rt = CreateRect(name, parent, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), pos, theme.minTouchTarget);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = theme.roundedPanelSprite;
            img.type = Image.Type.Sliced;
            img.color = theme.panelLight;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            rt.gameObject.AddComponent<UIButtonFeedback>().SetTheme(theme);

            var txt = CreateTmpText("Text", rt, theme.headingFont, theme.headingFontSize, theme.text, TextAlignmentOptions.Center, glyph);
            StretchFull(txt.rectTransform, 0f);
            return btn;
        }

        private static void BuildTogglePrefab(UITheme theme)
        {
            var root = new GameObject("Toggle", typeof(RectTransform), typeof(Image), typeof(Button), typeof(UIButtonFeedback), typeof(UIToggle));
            try
            {
                var rt = root.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(560f, theme.minTouchTarget.y);

                var bg = root.GetComponent<Image>();
                bg.sprite = theme.roundedPanelSprite;
                bg.type = Image.Type.Sliced;
                bg.color = theme.panel;

                var btn = root.GetComponent<Button>();
                btn.targetGraphic = bg;
                root.GetComponent<UIButtonFeedback>().SetTheme(theme);

                var label = CreateTmpText("Label", rt, theme.bodyFont, theme.bodyFontSize, theme.text, TextAlignmentOptions.MidlineLeft, "Bots");
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = new Vector2(0.62f, 1f);
                label.rectTransform.offsetMin = new Vector2(28f, 0f);
                label.rectTransform.offsetMax = Vector2.zero;

                var pillRt = CreateRect("Pill", rt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-104f, 0f), new Vector2(176f, 80f));
                var pillImg = pillRt.gameObject.AddComponent<Image>();
                pillImg.sprite = theme.roundedPanelSprite;
                pillImg.type = Image.Type.Sliced;
                pillImg.color = theme.success;

                var iconRt = CreateRect("StateIcon", pillRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(38f, 0f), new Vector2(38f, 38f));
                var iconImg = iconRt.gameObject.AddComponent<Image>();
                iconImg.sprite = theme.checkSprite;
                iconImg.color = theme.darkTextOnAccent;

                var stateTxt = CreateTmpText("StateText", pillRt, theme.bodyExtraBoldFont, theme.minFontSize, theme.darkTextOnAccent, TextAlignmentOptions.Center, "ON");
                stateTxt.rectTransform.anchorMin = new Vector2(0.35f, 0f);
                stateTxt.rectTransform.anchorMax = Vector2.one;
                stateTxt.rectTransform.offsetMin = Vector2.zero;
                stateTxt.rectTransform.offsetMax = new Vector2(-10f, 0f);

                WireFields(root.GetComponent<UIToggle>(),
                    ("theme", theme), ("button", btn), ("labelText", label),
                    ("pillBackground", pillImg), ("stateIcon", iconImg), ("stateText", stateTxt));

                SavePrefab(root, "Toggle");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void BuildDropdownPrefab(UITheme theme)
        {
            var root = new GameObject("Dropdown", typeof(RectTransform), typeof(Image), typeof(TMP_Dropdown), typeof(UIButtonFeedback));
            try
            {
                var rt = root.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(480f, theme.minTouchTarget.y);

                var bg = root.GetComponent<Image>();
                bg.sprite = theme.roundedPanelSprite;
                bg.type = Image.Type.Sliced;
                bg.color = theme.panelLight;

                var dropdown = root.GetComponent<TMP_Dropdown>();
                dropdown.targetGraphic = bg;
                root.GetComponent<UIButtonFeedback>().SetTheme(theme);

                var caption = CreateTmpText("Label", rt, theme.bodyFont, theme.bodyFontSize, theme.text, TextAlignmentOptions.MidlineLeft, "Ruined Town");
                caption.rectTransform.anchorMin = Vector2.zero;
                caption.rectTransform.anchorMax = Vector2.one;
                caption.rectTransform.offsetMin = new Vector2(28f, 10f);
                caption.rectTransform.offsetMax = new Vector2(-88f, -10f);

                var arrowRt = CreateRect("Arrow", rt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-46f, 0f), new Vector2(38f, 38f));
                var arrowImg = arrowRt.gameObject.AddComponent<Image>();
                arrowImg.sprite = theme.dropdownArrowSprite;
                arrowImg.color = theme.text;
                arrowImg.raycastTarget = false;

                // Dropdown Template ScrollView (120px touch height per item)
                var templateRt = CreateRect("Template", rt, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 260f));
                templateRt.pivot = new Vector2(0.5f, 1f);
                templateRt.anchoredPosition = new Vector2(0f, -8f);
                var templateBg = templateRt.gameObject.AddComponent<Image>();
                templateBg.sprite = theme.roundedPanelSprite;
                templateBg.type = Image.Type.Sliced;
                templateBg.color = theme.panel;
                var scroll = templateRt.gameObject.AddComponent<ScrollRect>();
                scroll.horizontal = false;
                scroll.movementType = ScrollRect.MovementType.Clamped;

                var viewportRt = CreateRect("Viewport", templateRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                viewportRt.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
                viewportRt.gameObject.AddComponent<Mask>().showMaskGraphic = false;

                var contentRt = CreateRect("Content", viewportRt, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, theme.minTouchTarget.y));
                contentRt.pivot = new Vector2(0.5f, 1f);

                var itemRt = CreateRect("Item", contentRt, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(0f, theme.minTouchTarget.y));
                var itemBg = itemRt.gameObject.AddComponent<Image>();
                itemBg.color = theme.panel;
                var itemCheckRt = CreateRect("Item Checkmark", itemRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(36f, 36f));
                var itemCheckImg = itemCheckRt.gameObject.AddComponent<Image>();
                itemCheckImg.sprite = theme.checkSprite;
                itemCheckImg.color = theme.success;

                var itemText = CreateTmpText("Item Label", itemRt, theme.bodyFont, theme.bodyFontSize, theme.text, TextAlignmentOptions.MidlineLeft, "Option");
                StretchFull(itemText.rectTransform, 0f);
                itemText.rectTransform.offsetMin = new Vector2(84f, 0f);
                itemText.rectTransform.offsetMax = new Vector2(-24f, 0f);

                var itemToggle = itemRt.gameObject.AddComponent<Toggle>();
                itemToggle.targetGraphic = itemBg;
                itemToggle.graphic = itemCheckImg;
                itemToggle.isOn = true;

                scroll.viewport = viewportRt;
                scroll.content = contentRt;

                dropdown.template = templateRt;
                dropdown.captionText = caption;
                dropdown.itemText = itemText;
                templateRt.gameObject.SetActive(false);

                SavePrefab(root, "Dropdown");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void BuildCodeInputPrefab(UITheme theme)
        {
            var root = new GameObject("CodeInput", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(UICodeInput));
            try
            {
                var rt = root.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(680f, 140f);

                var hlg = root.GetComponent<HorizontalLayoutGroup>();
                hlg.spacing = 20f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;

                var boxes = new TMP_InputField[5];
                for (int i = 0; i < 5; i++)
                {
                    var boxRt = CreateRect($"Box_{i}", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(theme.minTouchTarget.x, 140f));
                    var bg = boxRt.gameObject.AddComponent<Image>();
                    bg.sprite = theme.roundedPanelSprite;
                    bg.type = Image.Type.Sliced;
                    bg.color = theme.panelLight;

                    var viewport = CreateRect("Text Area", boxRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    StretchFull(viewport, 10f);
                    viewport.gameObject.AddComponent<RectMask2D>();

                    var ph = CreateTmpText("Placeholder", viewport, theme.headingFont, theme.headingFontSize, theme.textDim, TextAlignmentOptions.Center, "-");
                    StretchFull(ph.rectTransform, 0f);

                    var txt = CreateTmpText("Text", viewport, theme.headingFont, theme.headingFontSize, theme.text, TextAlignmentOptions.Center, string.Empty);
                    StretchFull(txt.rectTransform, 0f);

                    var input = boxRt.gameObject.AddComponent<TMP_InputField>();
                    input.targetGraphic = bg;
                    input.textViewport = viewport;
                    input.textComponent = txt;
                    input.placeholder = ph;
                    input.fontAsset = theme.headingFont;
                    input.pointSize = theme.headingFontSize;
                    input.characterLimit = 5;
                    input.contentType = TMP_InputField.ContentType.Alphanumeric;
                    boxes[i] = input;
                }

                var comp = root.GetComponent<UICodeInput>();
                var so = new SerializedObject(comp);
                var arrProp = so.FindProperty("boxes");
                arrProp.arraySize = 5;
                for (int i = 0; i < 5; i++) arrProp.GetArrayElementAtIndex(i).objectReferenceValue = boxes[i];
                so.ApplyModifiedPropertiesWithoutUndo();

                SavePrefab(root, "CodeInput");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void BuildFlagStatusIconPrefab(UITheme theme, UIStrings strings)
        {
            var root = new GameObject("FlagStatusIcon", typeof(RectTransform), typeof(Image), typeof(UIFlagStatusIcon));
            try
            {
                var rt = root.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(264f, 56f);

                var bg = root.GetComponent<Image>();
                bg.sprite = theme.pillSprite;
                bg.type = Image.Type.Sliced;
                bg.color = new Color(theme.bg.r, theme.bg.g, theme.bg.b, 0.78f);
                bg.raycastTarget = false;

                var outlineRt = CreateRect("Outline", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var outline = outlineRt.gameObject.AddComponent<Image>();
                outline.sprite = theme.pillOutlineSprite;
                outline.type = Image.Type.Sliced;
                outline.color = new Color(theme.panelLight.r, theme.panelLight.g, theme.panelLight.b, 0.85f);
                outline.raycastTarget = false;

                var ringRt = CreateRect("CountdownRing", rt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(44f, 44f));
                var ringImg = ringRt.gameObject.AddComponent<Image>();
                ringImg.sprite = theme.ringSprite;
                ringImg.type = Image.Type.Filled;
                ringImg.fillMethod = Image.FillMethod.Radial360;
                ringImg.fillOrigin = (int)Image.Origin360.Top;
                ringImg.color = theme.teamBlue;
                ringImg.raycastTarget = false;
                ringRt.gameObject.SetActive(false);

                var flagRt = CreateRect("FlagIcon", rt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(32f, 32f));
                var flagImg = flagRt.gameObject.AddComponent<Image>();
                flagImg.sprite = theme.flagSprite;
                flagImg.color = theme.teamBlue;
                flagImg.raycastTarget = false;

                var shapeRt = CreateRect("ShapeBadge", rt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(48f, -12f), new Vector2(20f, 20f));
                var shapeImg = shapeRt.gameObject.AddComponent<Image>();
                shapeImg.sprite = theme.diamondSprite;
                shapeImg.color = theme.teamBlue;
                shapeImg.raycastTarget = false;

                var statusTxt = CreateTmpText("StatusText", rt, theme.bodyExtraBoldFont, theme.minFontSize, theme.text, TextAlignmentOptions.MidlineLeft, strings.flagAtBase, theme.bodyExtraBoldOutlineMaterial);
                statusTxt.enableAutoSizing = true;
                statusTxt.fontSizeMin = 24f;
                statusTxt.fontSizeMax = theme.minFontSize;
                statusTxt.rectTransform.anchorMin = Vector2.zero;
                statusTxt.rectTransform.anchorMax = Vector2.one;
                statusTxt.rectTransform.offsetMin = new Vector2(68f, 0f);
                statusTxt.rectTransform.offsetMax = new Vector2(-12f, 0f);

                WireFields(root.GetComponent<UIFlagStatusIcon>(),
                    ("theme", theme), ("shapeBadge", shapeImg), ("flagIcon", flagImg),
                    ("returnCountdownRing", ringImg), ("statusText", statusTxt));

                SavePrefab(root, "FlagStatusIcon");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void BuildKillFeedItemPrefab(UITheme theme)
        {
            var root = new GameObject("KillFeedItem", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(UIKillFeedItem));
            try
            {
                var rt = root.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(560f, 56f);

                var bg = root.GetComponent<Image>();
                bg.sprite = theme.pillSprite;
                bg.type = Image.Type.Sliced;
                bg.color = new Color(theme.bg.r, theme.bg.g, theme.bg.b, 0.72f);

                var hlg = root.GetComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(16, 16, 6, 6);
                hlg.spacing = 10f;
                hlg.childAlignment = TextAnchor.MiddleLeft;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;

                var kShape = CreateHudIcon("KillerShape", rt, theme.diamondSprite, theme.teamBlue, 28f);
                var kTxt = CreateTmpText("KillerText", rt, theme.bodyExtraBoldFont, theme.minFontSize, theme.teamBlue, TextAlignmentOptions.MidlineLeft, "BluePlayer", theme.bodyExtraBoldOutlineMaterial);
                kTxt.rectTransform.sizeDelta = new Vector2(170f, 44f);

                var wTxt = CreateTmpText("WeaponText", rt, theme.bodyFont, theme.minFontSize, theme.textDim, TextAlignmentOptions.Center, "[Rifle]", theme.bodyOutlineMaterial);
                wTxt.rectTransform.sizeDelta = new Vector2(120f, 44f);

                var vShape = CreateHudIcon("VictimShape", rt, theme.triangleSprite, theme.teamOrange, 28f);
                var vTxt = CreateTmpText("VictimText", rt, theme.bodyExtraBoldFont, theme.minFontSize, theme.teamOrange, TextAlignmentOptions.MidlineLeft, "OrangeBot", theme.bodyExtraBoldOutlineMaterial);
                vTxt.rectTransform.sizeDelta = new Vector2(170f, 44f);

                WireFields(root.GetComponent<UIKillFeedItem>(),
                    ("theme", theme), ("killerShape", kShape), ("killerText", kTxt),
                    ("weaponText", wTxt), ("victimShape", vShape), ("victimText", vTxt));

                SavePrefab(root, "KillFeedItem");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void BuildOffscreenArrowPrefab(UITheme theme)
        {
            var root = new GameObject("OffscreenArrow", typeof(RectTransform), typeof(UIOffscreenArrow));
            try
            {
                var rt = root.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(116f, 116f);

                var backingImg = CreateHudIcon("BackingCircle", rt, theme.circleSprite, new Color(theme.bg.r, theme.bg.g, theme.bg.b, 0.84f), 62f);
                backingImg.rectTransform.anchoredPosition = new Vector2(0f, 6f);

                var pivotRt = CreateRect("ArrowPivot", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(104f, 104f));
                var arrowRt = CreateRect("ArrowImage", pivotRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 44f), new Vector2(32f, 32f));
                var arrowImg = arrowRt.gameObject.AddComponent<Image>();
                arrowImg.sprite = theme.arrowSprite;
                arrowImg.color = theme.teamBlue;
                arrowImg.raycastTarget = false;

                var shapeImg = CreateHudIcon("TeamShape", rt, theme.diamondSprite, theme.teamBlue, 34f);
                shapeImg.rectTransform.anchoredPosition = new Vector2(0f, 6f);

                var distTxt = CreateTmpText("DistanceText", rt, theme.bodyExtraBoldFont, theme.minFontSize, theme.text, TextAlignmentOptions.Center, "24m", theme.bodyExtraBoldOutlineMaterial);
                distTxt.rectTransform.anchoredPosition = new Vector2(0f, -44f);
                distTxt.rectTransform.sizeDelta = new Vector2(110f, 38f);

                WireFields(root.GetComponent<UIOffscreenArrow>(),
                    ("theme", theme), ("arrowPivot", pivotRt), ("arrowImage", arrowImg),
                    ("teamShapeIcon", shapeImg), ("distanceText", distTxt));

                SavePrefab(root, "OffscreenArrow");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void BuildBannerPrefab(UITheme theme, UIStrings strings)
        {
            var root = new GameObject("Banner", typeof(RectTransform), typeof(Image), typeof(UIBanner));
            try
            {
                var rt = root.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -88f);
                rt.sizeDelta = new Vector2(960f, 140f);

                var bg = root.GetComponent<Image>();
                bg.sprite = theme.roundedPanelSprite;
                bg.type = Image.Type.Sliced;
                bg.color = theme.teamBlue;

                var shapeImg = CreateHudIcon("ShapeIcon", rt, theme.diamondSprite, theme.text, 64f);
                shapeImg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                shapeImg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                shapeImg.rectTransform.anchoredPosition = new Vector2(72f, 0f);

                var text = CreateTmpText("BannerText", rt, theme.headingFont, theme.headingFontSize, theme.text, TextAlignmentOptions.Center,
                    string.Format(strings.teamCapturedFormat, strings.teamBlueName), theme.headingOutlineMaterial);
                StretchFull(text.rectTransform, 0f);
                text.rectTransform.offsetMin = new Vector2(116f, 0f);
                text.rectTransform.offsetMax = new Vector2(-48f, 0f);

                WireFields(root.GetComponent<UIBanner>(), ("theme", theme), ("panelRect", rt), ("background", bg), ("shapeIcon", shapeImg), ("bannerText", text));
                SavePrefab(root, "Banner");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        // ------------------------------------------------------------------
        // Small Shared Helpers
        // ------------------------------------------------------------------

        internal static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return rt;
        }

        internal static void StretchFull(RectTransform rt, float padding)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }

        internal static void SetTopBox(RectTransform rt, float topInset, float height, float sidePadding)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(sidePadding, -(topInset + height));
            rt.offsetMax = new Vector2(-sidePadding, -topInset);
        }

        internal static TMP_Text CreateTmpText(string name, Transform parent, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align, string text, Material materialOverride = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            if (materialOverride != null) tmp.fontSharedMaterial = materialOverride;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.text = text;
            tmp.raycastTarget = false;
            return tmp;
        }

        internal static Image CreateHudIcon(string name, Transform parent, Sprite sprite, Color color, float size)
        {
            var rt = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        internal static T InstantiateChildWidget<T>(string prefabName, Transform parent, string overrideName) where T : Component
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{prefabName}.prefab");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            inst.name = overrideName;
            return inst.GetComponent<T>();
        }

        internal static void WireFields(UnityEngine.Object target, params (string field, UnityEngine.Object value)[] bindings)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in bindings)
            {
                var prop = so.FindProperty(field);
                if (prop != null) prop.objectReferenceValue = value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static GameObject SavePrefab(GameObject root, string prefabName)
        {
            string path = $"{PrefabFolder}/{prefabName}.prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            EditorUtility.SetDirty(saved);
            return saved;
        }
    }
}
#endif
