#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using FlagBandits.UI;

namespace FlagBandits.Editor
{
    /// <summary>
    /// Phase 8b Step 2 setup tool:
    /// Generates stylized comic sprites + weapon icons, builds Assets/_Project/Prefabs/UI/GameHUD.prefab
    /// from Step 1 core UI prefabs, and installs it into Map_RuinedTown.unity.
    /// </summary>
    public static class GameHudSetup
    {
        private const string ThemePath = "Assets/_Project/Settings/UITheme.asset";
        private const string StringsPath = "Assets/_Project/Settings/UIStrings.asset";
        private const string HudPrefabPath = "Assets/_Project/Prefabs/UI/GameHUD.prefab";
        private const string KillFeedItemPath = "Assets/_Project/Prefabs/UI/KillFeedItem.prefab";
        private const string RuinedTownScenePath = "Assets/_Project/Scenes/Map_RuinedTown.unity";

        [MenuItem("Flag Bandits/Setup In-Game HUD (Phase 8b Step 2)")]
        public static void SetupInGameHud()
        {
            UISetup.SetupUIFoundation();

            UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            UIStrings strings = AssetDatabase.LoadAssetAtPath<UIStrings>(StringsPath);
            if (theme == null || strings == null || theme.headingFont == null)
            {
                Debug.LogError("[GameHudSetup] Failed to load UITheme or UIStrings after Step 1 setup.");
                return;
            }

            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();

            GameObject hudPrefab = BuildGameHudPrefab(theme, strings);
            InstallHudInRuinedTown(hudPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[GameHudSetup] Phase 8b Step 2/3 complete: GameHUD.prefab (with Mobile Controls) built and installed in Map_RuinedTown.unity.");
        }

        [MenuItem("Flag Bandits/Setup Mobile Controls (Phase 8b Step 3)")]
        public static void SetupMobileControls()
        {
            SetupInGameHud();
        }

        public static void EnsureGameHudInCurrentScene()
        {
            GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath);
            if (hudPrefab == null) return;

            var existing = Object.FindAnyObjectByType<GameHudUI>();
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);
            inst.name = "GameHUD";

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                esGo.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
        }

        private static GameObject BuildGameHudPrefab(UITheme theme, UIStrings strings)
        {
            var root = new GameObject("GameHUD",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster),
                typeof(AudioSource), typeof(UISoundEffects), typeof(GameHudUI), typeof(HudFeedbackOverlay));

            try
            {
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 50;
                theme.ApplyCanvasScaler(root.GetComponent<CanvasScaler>());

                // 1. Full-screen vignette & directional damage overlays (raycastTarget = false)
                var carrierGlow = CreateFullscreenOverlay("CarrierGlow", root.transform, theme.vignetteSprite, new Color(1f, 1f, 1f, 0f));
                var lowHealth = CreateFullscreenOverlay("LowHealthVignette", root.transform, theme.vignetteSprite, new Color(theme.danger.r, theme.danger.g, theme.danger.b, 0f));

                var dmgPivot = UISetup.CreateRect("DamageArcPivot", root.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 760f));
                var dmgArc = UISetup.CreateHudIcon("DamageArc", dmgPivot, theme.damageArcSprite, new Color(theme.danger.r, theme.danger.g, theme.danger.b, 0f), 260f);
                dmgArc.rectTransform.anchoredPosition = new Vector2(0f, 240f);

                // 2. SafeArea root (Screen edge padding from UITheme)
                var safe = UISetup.CreateRect("SafeArea", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                safe.gameObject.AddComponent<SafeAreaFitter>().Configure(theme, true);

                // 2b. Mobile Touch Controls (Phase 8b Step 3) — placed first so HUD buttons take priority
                BuildMobileControls(safe, theme, strings);

                // 3. Top-left Kill Feed
                var killFeedRt = UISetup.CreateRect("KillFeed", safe, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(560f, 260f));
                killFeedRt.pivot = new Vector2(0f, 1f);
                var vlg = killFeedRt.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.spacing = 8f;
                vlg.childAlignment = TextAnchor.UpperLeft;
                vlg.childControlWidth = false;
                vlg.childControlHeight = false;
                var killFeed = killFeedRt.gameObject.AddComponent<HudKillFeed>();
                var kfPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(KillFeedItemPath)?.GetComponent<UIKillFeedItem>();
                UISetup.WireFields(killFeed, ("itemPrefab", kfPrefab), ("listContainer", killFeedRt));

                // 4. Top-center Stylized Broadcast Score Header & Flag Pills
                var (blueScore, orangeScore, timerText, targetText, blueFlag, orangeFlag) = BuildBroadcastScoreHeader(safe, theme);

                // 5. Top-right Pause button (120x120 min touch target)
                var pauseBtn = UISetup.InstantiateChildWidget<UIButtonWidget>("IconButton", safe, "PauseButton");
                pauseBtn.SetIcon(theme.pauseSprite != null ? theme.pauseSprite : theme.gearSprite);
                var pauseRt = pauseBtn.GetComponent<RectTransform>();
                pauseRt.anchorMin = new Vector2(1f, 1f);
                pauseRt.anchorMax = new Vector2(1f, 1f);
                pauseRt.pivot = new Vector2(1f, 1f);
                pauseRt.anchoredPosition = Vector2.zero;

                // 6. Carrier Callout + Home Base Arrow
                var (carrierRoot, carrierText, homeArrowPivot, homeArrowImg) = BuildCarrierCallout(safe, theme, strings);

                // 7. Offscreen Flag Arrows
                var blueArrow = UISetup.InstantiateChildWidget<UIOffscreenArrow>("OffscreenArrow", safe, "BlueOffscreenArrow");
                blueArrow.gameObject.SetActive(false);
                var orangeArrow = UISetup.InstantiateChildWidget<UIOffscreenArrow>("OffscreenArrow", safe, "OrangeOffscreenArrow");
                orangeArrow.gameObject.SetActive(false);

                // 8. Banners, Confetti & Toasts
                var banner = UISetup.InstantiateChildWidget<UIBanner>("Banner", safe, "EventBanner");
                var bannerSo = new SerializedObject(banner);
                bannerSo.FindProperty("shownOffsetY").floatValue = -168f;
                bannerSo.FindProperty("hiddenOffsetY").floatValue = 240f;
                bannerSo.ApplyModifiedPropertiesWithoutUndo();
                var confettiRt = UISetup.CreateRect("CaptureConfetti", banner.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 100f));
                var confetti = confettiRt.gameObject.AddComponent<UIConfettiBurst>();
                UISetup.WireFields(confetti, ("theme", theme));
                banner.gameObject.SetActive(false);

                var toast = UISetup.InstantiateChildWidget<UIToast>("Toast", safe, "HudToast");
                toast.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -195f);
                toast.gameObject.SetActive(false);

                // 9. Context Prompt
                var (promptRoot, promptText) = BuildContextPrompt(safe, theme);

                // 10. Bottom-center Hero Health Capsule + Stylized Weapon Dock
                var healthBar = BuildHeroHealthAndWeaponDock(safe, theme, strings);

                // 10b. End-of-match Results Overlay (Phase 8b Step 4)
                BuildResultsOverlay(root.transform, theme, strings, toast);

                // 11. Wire FeedbackOverlay & GameHudUI
                UISetup.WireFields(root.GetComponent<HudFeedbackOverlay>(),
                    ("theme", theme), ("strings", strings),
                    ("carrierGlowImage", carrierGlow), ("lowHealthVignette", lowHealth),
                    ("damageArcPivot", dmgPivot), ("damageArcImage", dmgArc),
                    ("carrierBannerRoot", carrierRoot), ("carrierBannerText", carrierText),
                    ("homeBaseArrowPivot", homeArrowPivot), ("homeBaseArrowImage", homeArrowImg));

                UISetup.WireFields(root.GetComponent<GameHudUI>(),
                    ("theme", theme), ("strings", strings),
                    ("blueScoreText", blueScore), ("orangeScoreText", orangeScore),
                    ("matchTimerText", timerText), ("scoreTargetText", targetText),
                    ("blueFlagStatus", blueFlag), ("orangeFlagStatus", orangeFlag),
                    ("pauseButton", pauseBtn), ("safeAreaRect", safe),
                    ("blueOffscreenArrow", blueArrow), ("orangeOffscreenArrow", orangeArrow),
                    ("eventBanner", banner), ("captureConfetti", confetti), ("hudToast", toast),
                    ("contextPromptRoot", promptRoot), ("contextPromptText", promptText),
                    ("healthWeaponBar", healthBar), ("feedbackOverlay", root.GetComponent<HudFeedbackOverlay>()));

                return UISetup.SavePrefab(root, "GameHUD");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Image CreateFullscreenOverlay(string name, Transform parent, Sprite sprite, Color color)
        {
            var rt = UISetup.CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static (TMP_Text blueScore, TMP_Text orangeScore, TMP_Text timer, TMP_Text target, UIFlagStatusIcon blueFlag, UIFlagStatusIcon orangeFlag) BuildBroadcastScoreHeader(RectTransform safe, UITheme theme)
        {
            var topBar = UISetup.CreateRect("TopBar", safe, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(640f, 162f));
            topBar.pivot = new Vector2(0.5f, 1f);

            // Left Blue Wing
            var (blueWing, _, _) = CreateComicSticker("BlueWing", topBar, new Vector2(-190f, -44f), new Vector2(210f, 76f),
                theme.teamBlue, theme.outlineColor, theme.pillSprite, theme.pillOutlineSprite, theme.glossStripSprite, shadowOffset: 5f);
            blueWing.localRotation = Quaternion.Euler(0f, 0f, 2f);
            var bShape = UISetup.CreateHudIcon("BlueShape", blueWing, theme.diamondSprite, theme.text, 38f);
            bShape.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            bShape.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            bShape.rectTransform.anchoredPosition = new Vector2(44f, 0f);
            var blueScore = UISetup.CreateTmpText("BlueScore", blueWing, theme.headingFont, 54f, theme.text, TextAlignmentOptions.Center, "0", theme.headingOutlineMaterial);
            blueScore.rectTransform.anchorMin = new Vector2(0.32f, 0f);
            blueScore.rectTransform.anchorMax = Vector2.one;
            blueScore.rectTransform.offsetMin = Vector2.zero;
            blueScore.rectTransform.offsetMax = new Vector2(-34f, 0f);

            // Right Orange Wing
            var (orangeWing, _, _) = CreateComicSticker("OrangeWing", topBar, new Vector2(190f, -44f), new Vector2(210f, 76f),
                theme.teamOrange, theme.outlineColor, theme.pillSprite, theme.pillOutlineSprite, theme.glossStripSprite, shadowOffset: 5f);
            orangeWing.localRotation = Quaternion.Euler(0f, 0f, -2f);
            var oShape = UISetup.CreateHudIcon("OrangeShape", orangeWing, theme.triangleSprite, theme.text, 38f);
            oShape.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            oShape.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            oShape.rectTransform.anchoredPosition = new Vector2(-44f, 0f);
            var orangeScore = UISetup.CreateTmpText("OrangeScore", orangeWing, theme.headingFont, 54f, theme.text, TextAlignmentOptions.Center, "0", theme.headingOutlineMaterial);
            orangeScore.rectTransform.anchorMin = Vector2.zero;
            orangeScore.rectTransform.anchorMax = new Vector2(0.68f, 1f);
            orangeScore.rectTransform.offsetMin = new Vector2(34f, 0f);
            orangeScore.rectTransform.offsetMax = Vector2.zero;

            // Center Clock Shield (sits slightly proud in front of both team wings)
            var (clockRt, _, _) = CreateComicSticker("ClockShield", topBar, new Vector2(0f, -46f), new Vector2(220f, 92f),
                theme.bg, theme.accent, theme.roundedPanelSprite, theme.roundedOutlineSprite, theme.glossStripSprite, shadowOffset: 6f);

            var timer = UISetup.CreateTmpText("MatchTimer", clockRt, theme.bodyExtraBoldFont, theme.bodyFontSize, theme.text, TextAlignmentOptions.Center, "6:00", theme.bodyExtraBoldOutlineMaterial);
            timer.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            timer.rectTransform.sizeDelta = new Vector2(190f, 44f);

            var target = UISetup.CreateTmpText("TargetText", clockRt, theme.bodyExtraBoldFont, theme.minFontSize, theme.accent, TextAlignmentOptions.Center, "First to 3");
            target.enableAutoSizing = true;
            target.fontSizeMin = 24f;
            target.fontSizeMax = theme.minFontSize;
            target.rectTransform.anchoredPosition = new Vector2(0f, -21f);
            target.rectTransform.sizeDelta = new Vector2(190f, 32f);

            // Flag Status Pills beneath each team wing
            var blueFlag = UISetup.InstantiateChildWidget<UIFlagStatusIcon>("FlagStatusIcon", topBar, "BlueFlagStatus");
            blueFlag.GetComponent<RectTransform>().anchorMin = new Vector2(0.5f, 1f);
            blueFlag.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 1f);
            blueFlag.GetComponent<RectTransform>().anchoredPosition = new Vector2(-176f, -126f);

            var orangeFlag = UISetup.InstantiateChildWidget<UIFlagStatusIcon>("FlagStatusIcon", topBar, "OrangeFlagStatus");
            orangeFlag.GetComponent<RectTransform>().anchorMin = new Vector2(0.5f, 1f);
            orangeFlag.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 1f);
            orangeFlag.GetComponent<RectTransform>().anchoredPosition = new Vector2(176f, -126f);

            return (blueScore, orangeScore, timer, target, blueFlag, orangeFlag);
        }

        private static (GameObject root, TMP_Text text, RectTransform arrowPivot, Image arrowImg) BuildCarrierCallout(RectTransform safe, UITheme theme, UIStrings strings)
        {
            var rt = UISetup.CreateRect("CarrierCallout", safe, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -172f), new Vector2(680f, 64f));
            rt.pivot = new Vector2(0.5f, 1f);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = theme.pillSprite;
            bg.type = Image.Type.Sliced;
            bg.color = theme.accent;
            bg.raycastTarget = false;

            var outlineRt = UISetup.CreateRect("Outline", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var outline = outlineRt.gameObject.AddComponent<Image>();
            outline.sprite = theme.pillOutlineSprite;
            outline.type = Image.Type.Sliced;
            outline.color = theme.outlineColor;
            outline.raycastTarget = false;

            var txt = UISetup.CreateTmpText("Text", rt, theme.bodyExtraBoldFont, theme.minFontSize, theme.darkTextOnAccent, TextAlignmentOptions.Center, strings.carrierBanner);
            UISetup.StretchFull(txt.rectTransform, 12f);

            var arrowPivot = UISetup.CreateRect("HomeBaseArrowPivot", safe, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -278f), new Vector2(76f, 76f));
            var arrowImg = UISetup.CreateHudIcon("Arrow", arrowPivot, theme.arrowSprite, theme.teamBlue, 68f);

            rt.gameObject.SetActive(false);
            arrowPivot.gameObject.SetActive(false);
            return (rt.gameObject, txt, arrowPivot, arrowImg);
        }

        private static (GameObject root, TMP_Text text) BuildContextPrompt(RectTransform safe, UITheme theme)
        {
            var rt = UISetup.CreateRect("ContextPrompt", safe, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 232f), new Vector2(340f, 66f));
            rt.pivot = new Vector2(1f, 0f);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = theme.pillSprite;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(theme.bg.r, theme.bg.g, theme.bg.b, 0.92f);
            bg.raycastTarget = false;

            var outlineRt = UISetup.CreateRect("Outline", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var outline = outlineRt.gameObject.AddComponent<Image>();
            outline.sprite = theme.pillOutlineSprite;
            outline.type = Image.Type.Sliced;
            outline.color = theme.accent;
            outline.raycastTarget = false;

            var txt = UISetup.CreateTmpText("PromptText", rt, theme.bodyExtraBoldFont, theme.minFontSize, theme.accent, TextAlignmentOptions.Center, "[E] LOCK DOOR", theme.bodyExtraBoldOutlineMaterial);
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 26f;
            txt.fontSizeMax = theme.minFontSize;
            UISetup.StretchFull(txt.rectTransform, 14f);
            rt.gameObject.SetActive(false);
            return (rt.gameObject, txt);
        }

        private static HudHealthWeaponBar BuildHeroHealthAndWeaponDock(RectTransform safe, UITheme theme, UIStrings strings)
        {
            var root = UISetup.CreateRect("BottomHealthWeapon", safe, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(640f, 268f));
            root.pivot = new Vector2(0.5f, 0f);
            var bar = root.gameObject.AddComponent<HudHealthWeaponBar>();

            // Upper Row: Hero Health Shake Container + Heart Emblem + Team Shoulder Badge
            var shakeRt = UISetup.CreateRect("HealthShakeContainer", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(18f, 188f), new Vector2(500f, 84f));

            // Comic drop shadow + track pill
            var hpShadowRt = UISetup.CreateRect("Shadow", shakeRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(452f, 52f));
            var hpShadow = hpShadowRt.gameObject.AddComponent<Image>();
            hpShadow.sprite = theme.pillSprite;
            hpShadow.type = Image.Type.Sliced;
            hpShadow.color = new Color(theme.outlineColor.r, theme.outlineColor.g, theme.outlineColor.b, 0.85f);
            hpShadow.raycastTarget = false;

            var hpBgRt = UISetup.CreateRect("HealthBarBg", shakeRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(452f, 52f));
            var hpBg = hpBgRt.gameObject.AddComponent<Image>();
            hpBg.sprite = theme.pillSprite;
            hpBg.type = Image.Type.Sliced;
            hpBg.color = new Color(0.08f, 0.09f, 0.18f, 0.96f);
            hpBg.raycastTarget = false;

            // Inner mask holding trail + main fill + gloss sheen
            var maskRt = UISetup.CreateRect("HealthMask", hpBgRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UISetup.StretchFull(maskRt, 5f);
            var maskImg = maskRt.gameObject.AddComponent<Image>();
            maskImg.sprite = theme.pillSprite;
            maskImg.type = Image.Type.Sliced;
            maskImg.color = Color.white;
            maskImg.raycastTarget = false;
            maskRt.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var trailRt = UISetup.CreateRect("DamageTrailFill", maskRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var trailFill = trailRt.gameObject.AddComponent<Image>();
            trailFill.sprite = theme.pillSprite;
            trailFill.type = Image.Type.Sliced;
            trailFill.color = theme.text;
            trailFill.raycastTarget = false;

            var hpFillRt = UISetup.CreateRect("HealthFill", maskRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var hpFill = hpFillRt.gameObject.AddComponent<Image>();
            hpFill.sprite = theme.pillSprite;
            hpFill.type = Image.Type.Sliced;
            hpFill.color = theme.success;
            hpFill.raycastTarget = false;

            // Segmented Overwatch-style notches (25 / 50 / 75%)
            for (int n = 1; n <= 3; n++)
            {
                float xFrac = n * 0.25f;
                var notch = UISetup.CreateRect($"Tick_{n}", maskRt, new Vector2(xFrac, 0f), new Vector2(xFrac, 0.45f), Vector2.zero, new Vector2(3f, 0f));
                var nImg = notch.gameObject.AddComponent<Image>();
                nImg.color = new Color(theme.outlineColor.r, theme.outlineColor.g, theme.outlineColor.b, 0.45f);
                nImg.raycastTarget = false;
            }

            // Specular gloss bar along top half of health capsule
            if (theme.glossStripSprite != null)
            {
                var glossRt = UISetup.CreateRect("Gloss", maskRt, new Vector2(0f, 0.52f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero);
                var gImg = glossRt.gameObject.AddComponent<Image>();
                gImg.sprite = theme.glossStripSprite;
                gImg.type = Image.Type.Sliced;
                gImg.color = new Color(1f, 1f, 1f, 0.24f);
                gImg.raycastTarget = false;
            }

            // Outer thick dark comic outline around HealthBar
            var hpOutlineRt = UISetup.CreateRect("HealthOutline", hpBgRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var hpOutline = hpOutlineRt.gameObject.AddComponent<Image>();
            hpOutline.sprite = theme.pillOutlineSprite;
            hpOutline.type = Image.Type.Sliced;
            hpOutline.color = theme.outlineColor;
            hpOutline.raycastTarget = false;

            var hpTxt = UISetup.CreateTmpText("HealthText", hpBgRt, theme.bodyExtraBoldFont, theme.minFontSize, theme.text, TextAlignmentOptions.Center, "100 / 100", theme.bodyExtraBoldOutlineMaterial);
            UISetup.StretchFull(hpTxt.rectTransform, 10f);
            hpTxt.rectTransform.offsetMin = new Vector2(44f, 0f);

            // Protruding Left Heart Emblem
            var heartRt = UISetup.CreateRect("HeartBadge", shakeRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(68f, 68f));
            var heartRim = UISetup.CreateHudIcon("HeartRim", heartRt, theme.circleSprite, theme.outlineColor, 68f);
            var heartCircle = UISetup.CreateHudIcon("HeartCircle", heartRt, theme.circleSprite, theme.success, 56f);
            if (theme.heartSprite != null)
            {
                UISetup.CreateHudIcon("HeartGlyph", heartRt, theme.heartSprite, theme.text, 34f);
            }

            // Team Badge sitting neatly above left shoulder of health bar
            var badge = UISetup.InstantiateChildWidget<UITeamBadge>("TeamBadge", shakeRt, "TeamBadge");
            var badgeRt = badge.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0.5f, 1f);
            badgeRt.anchorMax = new Vector2(0.5f, 1f);
            badgeRt.anchoredPosition = new Vector2(0f, 6f);
            badgeRt.localScale = Vector3.one * 0.65f;

            // Lower Row: 5 Stylized Arcade Weapon Dock Cards
            var dockRt = UISetup.CreateRect("WeaponDock", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(736f, 128f));
            var hlg = dockRt.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false; // keeps the cards together when some are hidden

            var pistolCard = BuildWeaponSlotCard("Slot_Pistol", dockRt, theme, "1", theme.pistolSprite, "INF");
            var rifleCard = BuildWeaponSlotCard("Slot_Rifle", dockRt, theme, "2", theme.rifleSprite, "EMPTY");
            var shotgunCard = BuildWeaponSlotCard("Slot_Shotgun", dockRt, theme, "3", theme.shotgunSprite, "EMPTY");
            var meleeCard = BuildWeaponSlotCard("Slot_Melee", dockRt, theme, "4", theme.meleeSprite, "MELEE");
            var grenadeCard = BuildWeaponSlotCard("Slot_Grenade", dockRt, theme, "G", theme.grenadeSprite, "0/4");

            UISetup.WireFields(bar,
                ("theme", theme), ("strings", strings),
                ("teamBadge", badge), ("healthShakeContainer", shakeRt),
                ("heartBadgeTransform", heartRt), ("heartBadgeCircle", heartCircle),
                ("healthFillImage", hpFill), ("damageTrailFillImage", trailFill), ("healthText", hpTxt),
                ("pistolCard", pistolCard), ("rifleCard", rifleCard), ("shotgunCard", shotgunCard),
                ("meleeCard", meleeCard), ("grenadeCard", grenadeCard));

            return bar;
        }

        private static UIWeaponSlotCard BuildWeaponSlotCard(string name, Transform parent, UITheme theme, string keyLabel, Sprite iconSprite, string ammoLabel)
        {
            var slotRt = UISetup.CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(136f, 120f));
            var animRt = UISetup.CreateRect("AnimatedRoot", slotRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Drop shadow
            var shadowRt = UISetup.CreateRect("Shadow", animRt, Vector2.zero, Vector2.one, new Vector2(0f, -6f), Vector2.zero);
            var shadowImg = shadowRt.gameObject.AddComponent<Image>();
            shadowImg.sprite = theme.pillSprite;
            shadowImg.type = Image.Type.Sliced;
            shadowImg.color = new Color(theme.outlineColor.r, theme.outlineColor.g, theme.outlineColor.b, 0.85f);
            shadowImg.raycastTarget = false;

            // Main card face + interactive Button
            var faceRt = UISetup.CreateRect("CardFace", animRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var faceBg = faceRt.gameObject.AddComponent<Image>();
            faceBg.sprite = theme.pillSprite;
            faceBg.type = Image.Type.Sliced;
            faceBg.color = theme.panel;

            var btn = faceRt.gameObject.AddComponent<Button>();
            btn.targetGraphic = faceBg;
            faceRt.gameObject.AddComponent<UIButtonFeedback>().SetTheme(theme);

            // Subtle top shine inside card
            if (theme.glossStripSprite != null)
            {
                var glossRt = UISetup.CreateRect("Gloss", faceRt, new Vector2(0.05f, 0.52f), new Vector2(0.95f, 0.94f), Vector2.zero, Vector2.zero);
                var gImg = glossRt.gameObject.AddComponent<Image>();
                gImg.sprite = theme.glossStripSprite;
                gImg.type = Image.Type.Sliced;
                gImg.color = new Color(1f, 1f, 1f, 0.14f);
                gImg.raycastTarget = false;
            }

            // Card rim outline
            var outlineRt = UISetup.CreateRect("Outline", faceRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var outlineImg = outlineRt.gameObject.AddComponent<Image>();
            outlineImg.sprite = theme.pillOutlineSprite;
            outlineImg.type = Image.Type.Sliced;
            outlineImg.color = theme.panelLight;
            outlineImg.raycastTarget = false;

            // Key badge chip top-left
            var keyRt = UISetup.CreateRect("KeyBadge", faceRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -20f), new Vector2(34f, 30f));
            var keyBg = keyRt.gameObject.AddComponent<Image>();
            keyBg.sprite = theme.pillSprite;
            keyBg.type = Image.Type.Sliced;
            keyBg.color = theme.bg;
            keyBg.raycastTarget = false;
            var keyTxt = UISetup.CreateTmpText("KeyText", keyRt, theme.bodyExtraBoldFont, 22f, theme.text, TextAlignmentOptions.Center, keyLabel);
            UISetup.StretchFull(keyTxt.rectTransform, 2f);

            // Weapon Silhouette
            var iconImg = UISetup.CreateHudIcon("WeaponIcon", faceRt, iconSprite, theme.text, 64f);
            iconImg.rectTransform.anchoredPosition = new Vector2(4f, 10f);

            // Padlock overlay when blocked by flag carrying
            var lockImg = UISetup.CreateHudIcon("LockOverlay", faceRt, theme.lockSprite, theme.accent, 32f);
            lockImg.rectTransform.anchorMin = new Vector2(1f, 1f);
            lockImg.rectTransform.anchorMax = new Vector2(1f, 1f);
            lockImg.rectTransform.anchoredPosition = new Vector2(-22f, -20f);
            lockImg.gameObject.SetActive(false);

            // Ammo / Charge text bottom strip
            var ammoTxt = UISetup.CreateTmpText("AmmoText", faceRt, theme.bodyExtraBoldFont, 32f, theme.text, TextAlignmentOptions.Center, ammoLabel);
            ammoTxt.enableAutoSizing = true;
            ammoTxt.fontSizeMin = 22f;
            ammoTxt.fontSizeMax = 32f;
            ammoTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            ammoTxt.rectTransform.anchorMax = new Vector2(1f, 0f);
            ammoTxt.rectTransform.anchoredPosition = new Vector2(0f, 19f);
            ammoTxt.rectTransform.sizeDelta = new Vector2(-14f, 32f);

            var card = slotRt.gameObject.AddComponent<UIWeaponSlotCard>();
            UISetup.WireFields(card,
                ("theme", theme), ("animatedRoot", animRt),
                ("cardBackground", faceBg), ("cardOutline", outlineImg),
                ("keyBadgeBackground", keyBg), ("keyBadgeText", keyTxt),
                ("weaponIcon", iconImg), ("lockOverlayIcon", lockImg),
                ("ammoText", ammoTxt), ("selectButton", btn));

            return card;
        }

        private static (RectTransform root, Image bg, Image outline) CreateComicSticker(
            string name,
            Transform parent,
            Vector2 anchoredPos,
            Vector2 size,
            Color fillColor,
            Color outlineColor,
            Sprite panelSprite,
            Sprite outlineSprite,
            Sprite glossSprite,
            float shadowOffset)
        {
            var root = UISetup.CreateRect(name, parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), anchoredPos, size);

            var shadowRt = UISetup.CreateRect("Shadow", root, Vector2.zero, Vector2.one, new Vector2(0f, -shadowOffset), Vector2.zero);
            var shadow = shadowRt.gameObject.AddComponent<Image>();
            shadow.sprite = panelSprite;
            shadow.type = Image.Type.Sliced;
            shadow.color = new Color(0.04f, 0.05f, 0.10f, 0.85f);
            shadow.raycastTarget = false;

            var faceRt = UISetup.CreateRect("Face", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var bg = faceRt.gameObject.AddComponent<Image>();
            bg.sprite = panelSprite;
            bg.type = Image.Type.Sliced;
            bg.color = fillColor;
            bg.raycastTarget = false;

            if (glossSprite != null)
            {
                var glossRt = UISetup.CreateRect("Gloss", root, new Vector2(0.04f, 0.54f), new Vector2(0.96f, 0.94f), Vector2.zero, Vector2.zero);
                var gImg = glossRt.gameObject.AddComponent<Image>();
                gImg.sprite = glossSprite;
                gImg.type = Image.Type.Sliced;
                gImg.color = new Color(1f, 1f, 1f, 0.18f);
                gImg.raycastTarget = false;
            }

            var outlineRt = UISetup.CreateRect("Outline", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var outline = outlineRt.gameObject.AddComponent<Image>();
            outline.sprite = outlineSprite;
            outline.type = Image.Type.Sliced;
            outline.color = outlineColor;
            outline.raycastTarget = false;

            return (root, bg, outline);
        }

        private static MobileControlsUI BuildMobileControls(RectTransform safe, UITheme theme, UIStrings strings)
        {
            var hostRt = UISetup.CreateRect("MobileControls", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var controller = hostRt.gameObject.AddComponent<MobileControlsUI>();

            var controlsRoot = UISetup.CreateRect("ControlsRoot", hostRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Left-half floating joystick touch zone
            var moveZone = UISetup.CreateRect("MoveZone", controlsRoot, new Vector2(0f, 0f), new Vector2(0.5f, 0.85f), Vector2.zero, Vector2.zero);
            var moveHitImg = moveZone.gameObject.AddComponent<Image>();
            moveHitImg.color = new Color(0f, 0f, 0f, 0f);
            moveHitImg.raycastTarget = true;

            var joyBase = UISetup.CreateRect("JoystickBase", moveZone, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-180f, -120f), new Vector2(210f, 210f));
            var joyGroup = joyBase.gameObject.AddComponent<CanvasGroup>();
            joyGroup.alpha = 0f;
            joyGroup.blocksRaycasts = false;
            var joyRing = joyBase.gameObject.AddComponent<Image>();
            joyRing.sprite = theme.ringSprite != null ? theme.ringSprite : theme.circleSprite;
            joyRing.color = new Color(theme.text.r, theme.text.g, theme.text.b, 0.55f);
            joyRing.raycastTarget = false;

            var joyHandle = UISetup.CreateRect("JoystickHandle", joyBase, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96f, 96f));
            var handleImg = joyHandle.gameObject.AddComponent<Image>();
            handleImg.sprite = theme.circleSprite;
            handleImg.color = theme.accent;
            handleImg.raycastTarget = false;

            var joystick = moveZone.gameObject.AddComponent<FloatingJoystickUI>();
            UISetup.WireFields(joystick,
                ("touchZone", moveZone),
                ("joystickBase", joyBase),
                ("joystickHandle", joyHandle),
                ("joystickVisualGroup", joyGroup));

            // Right-half drag look zone (behind action buttons)
            var lookZone = UISetup.CreateRect("LookZone", controlsRoot, new Vector2(0.5f, 0f), new Vector2(1f, 0.85f), Vector2.zero, Vector2.zero);
            var lookHitImg = lookZone.gameObject.AddComponent<Image>();
            lookHitImg.color = new Color(0f, 0f, 0f, 0f);
            lookHitImg.raycastTarget = true;
            var lookArea = lookZone.gameObject.AddComponent<TouchLookAreaUI>();

            // Action Buttons (all >= 120x120 reference px, 60% rest alpha -> 100% on press)
            var fireBtn = CreateMobileCircleButton("FireButton", controlsRoot, theme,
                anchoredPos: new Vector2(-108f, 108f), size: new Vector2(180f, 180f),
                bgColor: theme.danger, iconSprite: theme.pistolSprite, label: "FIRE", labelSize: 32f);

            var jumpBtn = CreateMobileCircleButton("JumpButton", controlsRoot, theme,
                anchoredPos: new Vector2(-304f, 92f), size: new Vector2(132f, 132f),
                bgColor: theme.panelLight, iconSprite: theme.arrowSprite, label: "JUMP", labelSize: 28f);

            var reloadBtn = CreateMobileCircleButton("ReloadButton", controlsRoot, theme,
                anchoredPos: new Vector2(-104f, 298f), size: new Vector2(124f, 124f),
                bgColor: theme.panel, iconSprite: null, label: "SWAP", labelSize: 30f);

            var grenadeBtn = CreateMobileCircleButton("GrenadeButton", controlsRoot, theme,
                anchoredPos: new Vector2(-296f, 282f), size: new Vector2(124f, 124f),
                bgColor: theme.panel, iconSprite: theme.grenadeSprite, label: "0", labelSize: 28f);

            var contextBtn = CreateMobilePillButton("ContextButton", controlsRoot, theme,
                anchoredPos: new Vector2(-150f, 446f), size: new Vector2(260f, 120f),
                bgColor: theme.accent, textColor: theme.darkTextOnAccent, label: "USE");
            contextBtn.gameObject.SetActive(false);

            UISetup.WireFields(controller,
                ("controlsRoot", controlsRoot.gameObject),
                ("moveJoystick", joystick),
                ("lookArea", lookArea),
                ("fireButton", fireBtn),
                ("jumpButton", jumpBtn),
                ("reloadButton", reloadBtn),
                ("grenadeButton", grenadeBtn),
                ("contextButton", contextBtn));

            controlsRoot.gameObject.SetActive(false);
            return controller;
        }

        private static MobileActionButton CreateMobileCircleButton(
            string name,
            Transform parent,
            UITheme theme,
            Vector2 anchoredPos,
            Vector2 size,
            Color bgColor,
            Sprite iconSprite,
            string label,
            float labelSize)
        {
            var rt = UISetup.CreateRect(name, parent, new Vector2(1f, 0f), new Vector2(1f, 0f), anchoredPos, size);
            var cg = rt.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0.6f;

            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = theme.circleSprite;
            bg.color = bgColor;
            bg.raycastTarget = true;

            var ringRt = UISetup.CreateRect("Ring", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var ringImg = ringRt.gameObject.AddComponent<Image>();
            ringImg.sprite = theme.ringSprite;
            ringImg.color = theme.text;
            ringImg.raycastTarget = false;

            Image iconImg = null;
            if (iconSprite != null)
            {
                float iconSize = Mathf.Min(size.x, size.y) * 0.44f;
                iconImg = UISetup.CreateHudIcon("Icon", rt, iconSprite, theme.text, iconSize);
                iconImg.rectTransform.anchoredPosition = new Vector2(0f, 12f);
            }

            var txt = UISetup.CreateTmpText("Label", rt, theme.bodyExtraBoldFont, labelSize, theme.text, TextAlignmentOptions.Center, label, theme.bodyExtraBoldOutlineMaterial);
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 20f;
            txt.fontSizeMax = labelSize;
            if (iconImg != null)
            {
                txt.rectTransform.anchorMin = new Vector2(0f, 0f);
                txt.rectTransform.anchorMax = new Vector2(1f, 0.36f);
                txt.rectTransform.offsetMin = new Vector2(6f, 6f);
                txt.rectTransform.offsetMax = new Vector2(-6f, 0f);
            }
            else
            {
                UISetup.StretchFull(txt.rectTransform, 8f);
            }

            var btn = rt.gameObject.AddComponent<MobileActionButton>();
            UISetup.WireFields(btn,
                ("theme", theme),
                ("canvasGroup", cg),
                ("backgroundImage", bg),
                ("iconImage", iconImg),
                ("labelText", txt));
            return btn;
        }

        private static MobileActionButton CreateMobilePillButton(
            string name,
            Transform parent,
            UITheme theme,
            Vector2 anchoredPos,
            Vector2 size,
            Color bgColor,
            Color textColor,
            string label)
        {
            var rt = UISetup.CreateRect(name, parent, new Vector2(1f, 0f), new Vector2(1f, 0f), anchoredPos, size);
            var cg = rt.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0.6f;

            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = theme.pillSprite;
            bg.type = Image.Type.Sliced;
            bg.color = bgColor;
            bg.raycastTarget = true;

            var outlineRt = UISetup.CreateRect("Outline", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var outlineImg = outlineRt.gameObject.AddComponent<Image>();
            outlineImg.sprite = theme.pillOutlineSprite;
            outlineImg.type = Image.Type.Sliced;
            outlineImg.color = theme.outlineColor;
            outlineImg.raycastTarget = false;

            var txt = UISetup.CreateTmpText("Label", rt, theme.headingFont, theme.minFontSize, textColor, TextAlignmentOptions.Center, label);
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 24f;
            txt.fontSizeMax = 38f;
            UISetup.StretchFull(txt.rectTransform, 14f);

            var btn = rt.gameObject.AddComponent<MobileActionButton>();
            UISetup.WireFields(btn,
                ("theme", theme),
                ("canvasGroup", cg),
                ("backgroundImage", bg),
                ("labelText", txt));
            return btn;
        }

        private static ResultsOverlayUI BuildResultsOverlay(Transform canvasRoot, UITheme theme, UIStrings strings, UIToast sharedToast)
        {
            var hostRt = UISetup.CreateRect("ResultsOverlay", canvasRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var results = hostRt.gameObject.AddComponent<ResultsOverlayUI>();

            var overlayRoot = UISetup.CreateRect("OverlayRoot", hostRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var scrim = overlayRoot.gameObject.AddComponent<Image>();
            scrim.color = theme.scrimColor;
            scrim.raycastTarget = true;

            // Main popup card
            var cardRt = UISetup.CreateRect("ResultsCard", overlayRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 680f));
            var cardBg = cardRt.gameObject.AddComponent<Image>();
            cardBg.sprite = theme.roundedPanelSprite;
            cardBg.type = Image.Type.Sliced;
            cardBg.color = theme.panel;

            var cardOutlineRt = UISetup.CreateRect("Outline", cardRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var cardOutline = cardOutlineRt.gameObject.AddComponent<Image>();
            cardOutline.sprite = theme.roundedOutlineSprite;
            cardOutline.type = Image.Type.Sliced;
            cardOutline.color = theme.outlineColor;
            cardOutline.raycastTarget = false;

            // Outcome header banner
            var headerRt = UISetup.CreateRect("HeaderBanner", cardRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(720f, 112f));
            var headerBg = headerRt.gameObject.AddComponent<Image>();
            headerBg.sprite = theme.pillSprite;
            headerBg.type = Image.Type.Sliced;
            headerBg.color = theme.success;
            var outcomeTxt = UISetup.CreateTmpText("OutcomeTitle", headerRt, theme.headingFont, theme.headingFontSize, theme.text, TextAlignmentOptions.Center, strings.victoryTitle, theme.headingOutlineMaterial);
            UISetup.StretchFull(outcomeTxt.rectTransform, 10f);

            // Final scores strip
            var scoresRt = UISetup.CreateRect("FinalScores", cardRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -182f), new Vector2(560f, 84f));
            var blueShape = UISetup.CreateHudIcon("BlueShape", scoresRt, theme.diamondSprite, theme.teamBlue, 44f);
            blueShape.rectTransform.anchoredPosition = new Vector2(-190f, 0f);
            var blueScoreTxt = UISetup.CreateTmpText("BlueFinalScore", scoresRt, theme.headingFont, 64f, theme.teamBlue, TextAlignmentOptions.Center, "0", theme.headingOutlineMaterial);
            blueScoreTxt.rectTransform.anchoredPosition = new Vector2(-110f, 0f);
            blueScoreTxt.rectTransform.sizeDelta = new Vector2(100f, 80f);

            var dashTxt = UISetup.CreateTmpText("Dash", scoresRt, theme.headingFont, 56f, theme.textDim, TextAlignmentOptions.Center, "—");
            dashTxt.rectTransform.sizeDelta = new Vector2(80f, 80f);

            var orangeScoreTxt = UISetup.CreateTmpText("OrangeFinalScore", scoresRt, theme.headingFont, 64f, theme.teamOrange, TextAlignmentOptions.Center, "0", theme.headingOutlineMaterial);
            orangeScoreTxt.rectTransform.anchoredPosition = new Vector2(110f, 0f);
            orangeScoreTxt.rectTransform.sizeDelta = new Vector2(100f, 80f);
            var orangeShape = UISetup.CreateHudIcon("OrangeShape", scoresRt, theme.triangleSprite, theme.teamOrange, 44f);
            orangeShape.rectTransform.anchoredPosition = new Vector2(190f, 0f);

            // MVP PlayerCard
            var mvpCard = UISetup.InstantiateChildWidget<UIPlayerCard>("PlayerCard", cardRt, "MvpPlayerCard");
            var mvpRt = mvpCard.GetComponent<RectTransform>();
            mvpRt.anchorMin = new Vector2(0.5f, 0.5f);
            mvpRt.anchorMax = new Vector2(0.5f, 0.5f);
            mvpRt.anchoredPosition = new Vector2(0f, 40f);
            mvpRt.sizeDelta = new Vector2(540f, 96f);

            var mvpStatsTxt = UISetup.CreateTmpText("MvpStats", cardRt, theme.bodyExtraBoldFont, theme.minFontSize, theme.accent, TextAlignmentOptions.Center, "MVP  •  0 KO");
            mvpStatsTxt.rectTransform.anchoredPosition = new Vector2(0f, -34f);
            mvpStatsTxt.rectTransform.sizeDelta = new Vector2(540f, 44f);

            // Coins earned pill
            var coinsRt = UISetup.CreateRect("CoinsPill", cardRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -94f), new Vector2(300f, 58f));
            var coinsBg = coinsRt.gameObject.AddComponent<Image>();
            coinsBg.sprite = theme.pillSprite;
            coinsBg.type = Image.Type.Sliced;
            coinsBg.color = theme.bg;
            var coinsTxt = UISetup.CreateTmpText("CoinsText", coinsRt, theme.bodyExtraBoldFont, theme.minFontSize, theme.accent, TextAlignmentOptions.Center, "+50 Coins");
            UISetup.StretchFull(coinsTxt.rectTransform, 8f);

            // Action buttons row
            var adBtn = UISetup.InstantiateChildWidget<UIButtonWidget>("SecondaryButton", cardRt, "WatchAdButton");
            adBtn.SetText(strings.doubleCoinsAd);
            var adRt = adBtn.GetComponent<RectTransform>();
            adRt.anchorMin = new Vector2(0.5f, 0f);
            adRt.anchorMax = new Vector2(0.5f, 0f);
            adRt.anchoredPosition = new Vector2(0f, 198f);
            adRt.sizeDelta = new Vector2(460f, 84f);

            var playAgainBtn = UISetup.InstantiateChildWidget<UIButtonWidget>("PrimaryButton", cardRt, "PlayAgainButton");
            playAgainBtn.SetText(strings.playAgainButton);
            var playAgainRt = playAgainBtn.GetComponent<RectTransform>();
            playAgainRt.anchorMin = new Vector2(0.5f, 0f);
            playAgainRt.anchorMax = new Vector2(0.5f, 0f);
            playAgainRt.anchoredPosition = new Vector2(-196f, 84f);
            playAgainRt.sizeDelta = new Vector2(360f, 120f);

            var menuBtn = UISetup.InstantiateChildWidget<UIButtonWidget>("SecondaryButton", cardRt, "MenuButton");
            menuBtn.SetText(strings.menuButton);
            var menuRt = menuBtn.GetComponent<RectTransform>();
            menuRt.anchorMin = new Vector2(0.5f, 0f);
            menuRt.anchorMax = new Vector2(0.5f, 0f);
            menuRt.anchoredPosition = new Vector2(196f, 84f);
            menuRt.sizeDelta = new Vector2(360f, 120f);

            UISetup.WireFields(results,
                ("theme", theme),
                ("strings", strings),
                ("overlayRoot", overlayRoot.gameObject),
                ("cardPanel", cardRt),
                ("headerBanner", headerBg),
                ("outcomeTitleText", outcomeTxt),
                ("blueFinalScoreText", blueScoreTxt),
                ("orangeFinalScoreText", orangeScoreTxt),
                ("mvpPlayerCard", mvpCard),
                ("mvpStatsText", mvpStatsTxt),
                ("coinsEarnedText", coinsTxt),
                ("watchAdButton", adBtn),
                ("playAgainButton", playAgainBtn),
                ("menuButton", menuBtn),
                ("resultsToast", sharedToast));

            overlayRoot.gameObject.SetActive(false);
            return results;
        }

        private static void InstallHudInRuinedTown(GameObject hudPrefab)
        {
            if (hudPrefab == null) return;
            var activeScene = EditorSceneManager.GetActiveScene();

            if (activeScene.path != RuinedTownScenePath && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var scene = EditorSceneManager.OpenScene(RuinedTownScenePath, OpenSceneMode.Single);
            EnsureGameHudInCurrentScene();
            EditorSceneManager.SaveScene(scene, RuinedTownScenePath);
        }
    }
}
#endif
