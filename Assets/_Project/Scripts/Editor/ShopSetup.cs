#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using FlagBandits.Combat;
using FlagBandits.Economy;
using FlagBandits.UI;
using Object = UnityEngine.Object;

namespace FlagBandits.Editor
{
    /// <summary>
    /// Builds the shop (SHOP_ECONOMY.md section 7): its icons and items, the Shop, Item Preview and Quests
    /// screens in MainMenuCanvas.prefab, and the menu character in Lobby.unity. Safe to run again. Setup
    /// Menus and Setup Private Room UI rebuild both, and run this afterwards.
    /// </summary>
    public static class ShopSetup
    {
        private const string ThemePath = "Assets/_Project/Settings/UITheme.asset";
        private const string StringsPath = "Assets/_Project/Settings/UIStrings.asset";
        private const string MenuPrefabPath = "Assets/_Project/Prefabs/UI/MainMenuCanvas.prefab";
        private const string CardPrefabPath = "Assets/_Project/Prefabs/UI/ShopCard.prefab";
        private const string RowPrefabPath = "Assets/_Project/Prefabs/UI/QuestRow.prefab";
        private const string LobbyScenePath = "Assets/_Project/Scenes/Lobby.unity";

        // Sizes of the spec, 1920x1080 reference.
        private static readonly Vector2 CoinPillTouch = new Vector2(300f, 120f);
        private static readonly Vector2 CoinPillSize = new Vector2(300f, 96f);
        private static readonly Vector2 BottomButton = new Vector2(220f, 120f);
        private static readonly Vector2 TabSize = new Vector2(284f, 120f);
        private static readonly Vector2 CardSize = new Vector2(284f, 336f);
        private static readonly Vector2 QuestsSize = new Vector2(1400f, 860f);
        private static readonly Vector2 RowSize = new Vector2(760f, 120f);
        private const float Gap = 24f;

        private const float PreviewLeftX = -375f; // the middle of the menu character on screen
        private const float PreviewRightX = 450f;

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopMiddle = new Vector2(0.5f, 1f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);
        private static readonly Vector2 BottomMiddle = new Vector2(0.5f, 0f);

        private static UITheme theme;
        private static UIStrings strings;

        [MenuItem("Flag Bandits/Setup Shop")]
        public static void SetupShop()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[ShopSetup] Stop Play mode first.");
                return;
            }
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                if (SceneManager.GetSceneAt(i).isDirty)
                {
                    Debug.LogError("[ShopSetup] Save the open scene first; this opens Lobby.unity.");
                    return;
                }
            }

            theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            strings = AssetDatabase.LoadAssetAtPath<UIStrings>(StringsPath);
            if (theme == null || strings == null)
            {
                Debug.LogError("[ShopSetup] Missing UITheme or UIStrings.");
                return;
            }

            UIArtGenerator.GenerateShopSprites(theme);
            EditorUtility.SetDirty(theme);
            EditorUtility.SetDirty(strings); // writes the new texts into the asset, so they can be edited there
            AssetDatabase.SaveAssets();
            CosmeticsSetup.SetupCosmetics();

            theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            strings = AssetDatabase.LoadAssetAtPath<UIStrings>(StringsPath);

            ShopCard card = BuildCardPrefab();
            QuestRow row = BuildRowPrefab();
            PatchMenu(card, row);
            PatchLobby();

            AssetDatabase.SaveAssets();
            Debug.Log("[ShopSetup] Shop, Item Preview, Quests, coin pill and the menu character are ready.");
        }

        // ------------------------------------------------------------------
        // Prefabs
        // ------------------------------------------------------------------

        private static ShopCard BuildCardPrefab()
        {
            var root = new GameObject("ShopCard", typeof(RectTransform));
            try
            {
                var rect = (RectTransform)root.transform;
                rect.sizeDelta = CardSize;
                Image background = AddPanel(rect, theme.panel);
                var button = root.AddComponent<Button>();
                button.targetGraphic = background;
                root.AddComponent<UIButtonFeedback>().SetTheme(theme);

                RectTransform pictureRect = Box("Picture", rect, TopMiddle, new Vector2(0f, -12f), new Vector2(200f, 200f));
                Image picture = AddImage(pictureRect, null, Color.white);
                picture.preserveAspect = true;

                RarityMark rarity = BuildRarityMark(rect, TopLeft, new Vector2(12f, -12f), 30f, TextAnchor.MiddleLeft);

                TMP_Text name = Text("Name", rect, theme.bodyExtraBoldFont, theme.minFontSize, theme.text, "Item name");
                Place(name.rectTransform, TopMiddle, new Vector2(0f, -212f), new Vector2(268f, 80f));
                name.textWrappingMode = TextWrappingModes.Normal;
                name.overflowMode = TextOverflowModes.Ellipsis;
                name.lineSpacing = -20f;

                RectTransform stateRow = Box("State", rect, BottomMiddle, new Vector2(0f, 6f), new Vector2(268f, 40f));
                Row(stateRow, 8f, controlSize: true);
                Image stateIcon = AddImage(Box("Icon", stateRow, Center, Vector2.zero, new Vector2(32f, 32f)), theme.coinSprite, theme.accent);
                var size = stateIcon.gameObject.AddComponent<LayoutElement>();
                size.preferredWidth = size.preferredHeight = 32f;
                TMP_Text state = Text("Text", stateRow, theme.headingFont, 34f, theme.text, "250");

                var card = root.AddComponent<ShopCard>();
                UISetup.WireFields(card, ("button", button), ("picture", picture), ("nameText", name),
                    ("stateIcon", stateIcon), ("stateText", state), ("rarity", rarity));
                return PrefabUtility.SaveAsPrefabAsset(root, CardPrefabPath).GetComponent<ShopCard>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static QuestRow BuildRowPrefab()
        {
            var root = new GameObject("QuestRow", typeof(RectTransform));
            try
            {
                var rect = (RectTransform)root.transform;
                rect.sizeDelta = RowSize;
                AddPanel(rect, theme.panelLight);

                TMP_Text title = Text("Title", rect, theme.bodyExtraBoldFont, theme.minFontSize, theme.text, "Quest");
                Place(title.rectTransform, TopLeft, new Vector2(24f, -14f), new Vector2(520f, 48f));
                title.alignment = TextAlignmentOptions.MidlineLeft;
                title.enableAutoSizing = false;

                RectTransform bar = Box("Bar", rect, TopLeft, new Vector2(24f, -76f), new Vector2(380f, 22f));
                AddImage(bar, theme.pillSprite, theme.bg).type = Image.Type.Sliced;
                RectTransform fillRect = UISetup.CreateRect("Fill", bar, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Image fill = AddImage(fillRect, theme.pillSprite, theme.accent);
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;

                TMP_Text progress = Text("Progress", rect, theme.bodyFont, theme.minFontSize, theme.textDim, "0 / 2");
                Place(progress.rectTransform, TopLeft, new Vector2(420f, -64f), new Vector2(130f, 46f));
                progress.alignment = TextAlignmentOptions.MidlineLeft;

                UIButtonWidget claim = Button("SecondaryButton", "ClaimButton", rect, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(200f, 120f), strings.claimButton);
                claim.SetColors(theme.accent, theme.darkTextOnAccent);

                RectTransform reward = Box("Reward", rect, new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(170f, 56f));
                Row(reward, 10f, controlSize: false);
                AddImage(Box("Coin", reward, Center, Vector2.zero, new Vector2(48f, 48f)), theme.coinSprite, theme.accent);
                TMP_Text amount = Text("Amount", reward, theme.headingFont, theme.bodyFontSize, theme.text, "30");
                amount.rectTransform.sizeDelta = new Vector2(90f, 56f);

                var row = root.AddComponent<QuestRow>();
                UISetup.WireFields(row, ("title", title), ("progressText", progress), ("progressFill", fill),
                    ("claimButton", claim), ("reward", reward.gameObject), ("rewardText", amount));
                return PrefabUtility.SaveAsPrefabAsset(root, RowPrefabPath).GetComponent<QuestRow>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // ------------------------------------------------------------------
        // MainMenuCanvas.prefab
        // ------------------------------------------------------------------

        private static void PatchMenu(ShopCard card, QuestRow row)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(MenuPrefabPath);
            try
            {
                Transform menuPanel = root.transform.Find("SafeArea/MainMenuPanel");
                var menu = root.GetComponent<MenuController>();
                if (menuPanel == null || menu == null)
                {
                    Debug.LogError("[ShopSetup] MainMenuCanvas.prefab has no main menu. Run Setup Private Room UI first.");
                    return;
                }

                foreach (string old in new[] { "Shop", "ItemPreview", "Quests" }) Remove(root.transform, old);
                foreach (string old in new[] { "CoinPill", "QuestsButton" }) Remove(menuPanel, old);

                // Main menu: coin pill left of the settings button, Quests beside Shop.
                UIButtonWidget pill = BuildCoinPill((RectTransform)menuPanel, new Vector2(-(theme.minTouchTarget.x + Gap), 0f), tappable: true);

                var shopButton = menuPanel.Find("ShopButton").GetComponent<UIButtonWidget>();
                var passButton = menuPanel.Find("PassButton").GetComponent<UIButtonWidget>();
                var profileButton = menuPanel.Find("ProfileButton").GetComponent<UIButtonWidget>();
                foreach (UIButtonWidget button in new[] { shopButton, passButton, profileButton })
                {
                    ((RectTransform)button.transform).sizeDelta = BottomButton;
                }

                UIButtonWidget questsButton = Button("SecondaryButton", "QuestsButton", menuPanel, Vector2.zero, Vector2.zero, BottomButton, strings.questsButton);
                var questsRect = (RectTransform)questsButton.transform;
                questsRect.pivot = Center;
                questsRect.anchoredPosition = new Vector2(360f, ((RectTransform)shopButton.transform).anchoredPosition.y);
                RectTransform mark = Box("Mark", questsRect, TopRight, new Vector2(8f, 8f), new Vector2(52f, 52f));
                AddImage(mark, theme.circleSprite, theme.accent);
                TMP_Text exclamation = Text("Text", mark, theme.headingFont, 36f, theme.darkTextOnAccent, "!");
                UISetup.StretchFull(exclamation.rectTransform, 0f);

                // Screens, below the age question.
                ShopScreen shop = BuildShop(root.transform, card);
                ItemPreviewScreen preview = BuildPreview(root.transform);
                QuestsPanel quests = BuildQuests(root.transform, row);
                Transform ageGate = root.transform.Find("AgeGate");
                if (ageGate != null) ageGate.SetAsLastSibling();

                if (!root.TryGetComponent(out ShopFlow flow)) flow = root.AddComponent<ShopFlow>();
                UISetup.WireFields(flow, ("strings", strings), ("mainMenuPanel", menuPanel.gameObject),
                    ("coinPillButton", pill), ("shopButton", shopButton), ("questsButton", questsButton),
                    ("passButton", passButton), ("profileButton", profileButton), ("questsMark", mark.gameObject),
                    ("shop", shop), ("preview", preview), ("quests", quests));
                UISetup.WireFields(menu, ("shopFlow", flow));

                // Coins are off until ShopFlow shows these.
                pill.gameObject.SetActive(false);
                questsButton.gameObject.SetActive(false);
                mark.gameObject.SetActive(false);

                PrefabUtility.SaveAsPrefabAsset(root, MenuPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static ShopScreen BuildShop(Transform canvas, ShopCard card)
        {
            RectTransform panel = Screen("Shop", canvas, theme.bg);
            RectTransform safe = SafeArea(panel);

            UIButtonWidget back = BackButton(safe);
            TMP_Text title = Text("Title", safe, theme.headingFont, theme.headingFontSize, theme.text, strings.shopTitle, theme.headingOutlineMaterial);
            Place(title.rectTransform, TopMiddle, Vector2.zero, new Vector2(700f, 120f));
            BuildCoinPill(safe, Vector2.zero, tappable: false);

            RectTransform tabRow = UISetup.CreateRect("Tabs", safe, TopLeft, TopRight, Vector2.zero, Vector2.zero);
            UISetup.SetTopBox(tabRow, theme.minTouchTarget.y + Gap, TabSize.y, 0f);
            Row(tabRow, Gap, controlSize: false);
            string[] names = { strings.tabSpecial, strings.tabHats, strings.tabWraps, strings.tabEffects, strings.tabBadges, strings.tabMine };
            var tabs = new Object[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                tabs[i] = Button("SecondaryButton", "Tab" + (ShopTab)i, tabRow, Center, Vector2.zero, TabSize, names[i]);
            }

            RectTransform view = UISetup.CreateRect("Cards", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            view.offsetMax = new Vector2(0f, -(theme.minTouchTarget.y + Gap + TabSize.y + Gap));
            ScrollRect scroll = Scroll(view);
            var grid = scroll.content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = CardSize;
            grid.spacing = new Vector2(Gap, Gap);
            grid.childAlignment = TextAnchor.UpperCenter;

            var screen = panel.gameObject.AddComponent<ShopScreen>();
            UISetup.WireFields(screen, ("theme", theme), ("strings", strings), ("backButton", back), ("scroll", scroll), ("cardPrefab", card));
            WireArray(screen, "tabButtons", tabs);
            panel.gameObject.SetActive(false);
            return screen;
        }

        private static ItemPreviewScreen BuildPreview(Transform canvas)
        {
            // No background: the menu character shows through.
            RectTransform panel = UISetup.CreateRect("ItemPreview", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            RectTransform dragRect = UISetup.CreateRect("DragArea", panel, Vector2.zero, new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            AddImage(dragRect, null, Color.clear).raycastTarget = true;
            var drag = dragRect.gameObject.AddComponent<DragToTurn>();

            RectTransform safe = SafeArea(panel);
            UIButtonWidget back = BackButton(safe);
            BuildCoinPill(safe, Vector2.zero, tappable: false);

            // Left half
            UIButtonWidget blue = TeamButton(safe, "BlueButton", strings.teamBlueName, theme.diamondSprite, PreviewLeftX - 118f);
            UIButtonWidget red = TeamButton(safe, "RedButton", strings.teamOrangeName, theme.triangleSprite, PreviewLeftX + 118f);

            RectTransform weaponRow = Box("Weapons", safe, TopMiddle, new Vector2(PreviewLeftX, 0f), new Vector2(528f, 120f));
            Row(weaponRow, 16f, controlSize: false);
            Sprite[] weaponSprites = { theme.pistolSprite, theme.rifleSprite, theme.shotgunSprite, theme.meleeSprite };
            var weapons = new Object[weaponSprites.Length];
            for (int i = 0; i < weaponSprites.Length; i++)
            {
                UIButtonWidget button = Button("IconButton", "Weapon" + (i + 1), weaponRow, Center, Vector2.zero, theme.minTouchTarget, null);
                button.SetIcon(weaponSprites[i]);
                var icon = (RectTransform)button.transform.Find("Icon");
                icon.sizeDelta = new Vector2(88f, 88f);
                icon.GetComponent<Image>().preserveAspect = true;
                weapons[i] = button;
            }

            UIButtonWidget play = Button("SecondaryButton", "PlayEffectButton", safe, TopMiddle, new Vector2(PreviewLeftX, 0f), theme.standardButtonSize, strings.playEffectButton);

            var badgeCard = UISetup.InstantiateChildWidget<UIPlayerCard>("PlayerCard", safe, "BadgeCard");
            Place((RectTransform)badgeCard.transform, TopMiddle, new Vector2(PreviewLeftX, 0f), new Vector2(620f, 120f));

            TMP_Text unlocked = Text("Unlocked", safe, theme.headingFont, 96f, theme.accent, strings.unlockedLabel, theme.headingOutlineMaterial);
            Place(unlocked.rectTransform, Center, new Vector2(PreviewLeftX, -40f), new Vector2(820f, 160f));

            // Right half
            RectTransform rarityRow = Box("Rarity", safe, Center, new Vector2(PreviewRightX, 270f), new Vector2(500f, 52f));
            Row(rarityRow, 12f, controlSize: false);
            RarityMark mark = BuildRarityMark(rarityRow, Center, Vector2.zero, 40f, TextAnchor.MiddleRight);
            TMP_Text rarityText = Text("Text", rarityRow, theme.headingFont, theme.bodyFontSize, theme.text, strings.rarityEpicName);
            rarityText.rectTransform.sizeDelta = new Vector2(200f, 52f);
            rarityText.alignment = TextAlignmentOptions.MidlineLeft;

            TMP_Text name = Text("Name", safe, theme.headingFont, theme.headingFontSize, theme.text, "Item name", theme.headingOutlineMaterial);
            Place(name.rectTransform, Center, new Vector2(PreviewRightX, 180f), new Vector2(840f, 100f));
            name.enableAutoSizing = true;
            name.fontSizeMin = theme.bodyFontSize;
            name.fontSizeMax = theme.headingFontSize;

            TMP_Text description = Text("Description", safe, theme.bodyFont, theme.bodyFontSize, theme.textDim, "Description");
            Place(description.rectTransform, Center, new Vector2(PreviewRightX, 80f), new Vector2(820f, 100f));
            description.textWrappingMode = TextWrappingModes.Normal;

            UIButtonWidget main = Button("PrimaryButton", "MainButton", safe, Center, new Vector2(PreviewRightX, -80f), theme.mainButtonSize, strings.equipButton);
            Image coin = AddImage(Box("Coin", main.transform, Center, new Vector2(-130f, 0f), new Vector2(56f, 56f)), theme.coinSprite, theme.darkTextOnAccent);

            TMP_Text note = Text("Note", safe, theme.bodyExtraBoldFont, theme.minFontSize, theme.textDim, string.Empty);
            Place(note.rectTransform, Center, new Vector2(PreviewRightX, -200f), new Vector2(820f, 56f));

            TMP_Text looksOnly = Text("LooksOnly", safe, theme.bodyFont, theme.minFontSize, theme.textDim, strings.looksOnly);
            Place(looksOnly.rectTransform, Center, new Vector2(PreviewRightX, -300f), new Vector2(820f, 56f));

            var screen = panel.gameObject.AddComponent<ItemPreviewScreen>();
            UISetup.WireFields(screen, ("theme", theme), ("strings", strings), ("backButton", back), ("dragArea", drag),
                ("blueButton", blue), ("redButton", red), ("weaponRow", weaponRow.gameObject), ("playEffectButton", play),
                ("badgeCard", badgeCard), ("unlockedText", unlocked), ("rarityMark", mark), ("rarityText", rarityText),
                ("nameText", name), ("descriptionText", description), ("mainButton", main), ("mainCoinIcon", coin),
                ("noteText", note), ("looksOnlyText", looksOnly));
            WireArray(screen, "weaponButtons", weapons);
            panel.gameObject.SetActive(false);
            return screen;
        }

        private static QuestsPanel BuildQuests(Transform canvas, QuestRow row)
        {
            RectTransform panel = Screen("Quests", canvas, theme.scrimColor);
            RectTransform safe = UISetup.CreateRect("SafeArea", panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safe.gameObject.AddComponent<SafeAreaFitter>().Configure(theme, false);

            RectTransform card = Box("Card", safe, Center, Vector2.zero, QuestsSize);
            AddPanel(card, theme.panel);

            TMP_Text title = Text("Title", card, theme.headingFont, theme.headingFontSize, theme.text, strings.questsTitle, theme.headingOutlineMaterial);
            Place(title.rectTransform, TopMiddle, new Vector2(0f, -30f), new Vector2(700f, 100f));

            UIButtonWidget close = Button("IconButton", "CloseButton", card, TopRight, new Vector2(-20f, -20f), theme.minTouchTarget, null);
            close.SetIcon(theme.crossSprite);

            // Left: the quests
            RectTransform view = Box("QuestList", card, TopLeft, new Vector2(40f, -160f), new Vector2(RowSize.x, 660f));
            ScrollRect scroll = Scroll(view);
            var list = scroll.content.gameObject.AddComponent<VerticalLayoutGroup>();
            list.spacing = 15f;
            list.childAlignment = TextAnchor.UpperCenter;
            list.childControlWidth = list.childControlHeight = false;
            list.childForceExpandWidth = list.childForceExpandHeight = false;

            TMP_Text noQuests = Text("NoQuests", card, theme.bodyFont, theme.bodyFontSize, theme.textDim, strings.noQuests);
            Place(noQuests.rectTransform, TopLeft, new Vector2(40f, -420f), new Vector2(RowSize.x, 80f));

            // Right: weekly gift above, chest below
            const float rightX = 840f;
            const float rightWidth = 520f;

            Heading(card, "WeeklyTitle", strings.weeklyGiftTitle, theme.giftSprite, new Vector2(rightX, -150f), rightWidth);
            TMP_Text hint = Text("WeeklyHint", card, theme.bodyFont, theme.minFontSize, theme.textDim, strings.weeklyGiftHint);
            Place(hint.rectTransform, TopLeft, new Vector2(rightX, -212f), new Vector2(rightWidth, 44f));

            RectTransform dotRow = Box("Days", card, TopLeft, new Vector2(rightX, -268f), new Vector2(rightWidth, 64f));
            Row(dotRow, 28f, controlSize: false);
            var dots = new Object[3];
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i] = AddImage(Box("Day" + (i + 1), dotRow, Center, Vector2.zero, new Vector2(64f, 64f)), theme.ringSprite, theme.textDim);
            }

            UIButtonWidget weeklyClaim = Button("SecondaryButton", "WeeklyClaimButton", card, TopLeft,
                new Vector2(rightX + 80f, -348f), theme.standardButtonSize, strings.claimButton);
            weeklyClaim.SetColors(theme.accent, theme.darkTextOnAccent);

            Heading(card, "ChestTitle", strings.chestTitle, theme.chestSprite, new Vector2(rightX, -500f), rightWidth);
            TMP_Text progress = Text("ChestProgress", card, theme.headingFont, 56f, theme.text, "0 / 5");
            Place(progress.rectTransform, TopLeft, new Vector2(rightX, -580f), new Vector2(rightWidth, 80f));

            RectTransform chestRow = Box("ChestButtons", card, TopLeft, new Vector2(rightX, -690f), new Vector2(rightWidth, 120f));
            Row(chestRow, 20f, controlSize: false);
            UIButtonWidget open = Button("SecondaryButton", "OpenChestButton", chestRow, Center, Vector2.zero, new Vector2(250f, 120f), strings.openButton);
            open.SetColors(theme.accent, theme.darkTextOnAccent);
            UIButtonWidget odds = Button("SecondaryButton", "OddsButton", chestRow, Center, Vector2.zero, new Vector2(250f, 120f), strings.oddsButton);

            // Chest popup
            RectTransform popup = Screen("ChestPopup", panel, theme.scrimColor);
            RectTransform chestCard = Box("Card", popup, Center, Vector2.zero, new Vector2(940f, 620f));
            AddPanel(chestCard, theme.panel);
            TMP_Text chestTitle = Text("Title", chestCard, theme.headingFont, theme.headingFontSize, theme.text, strings.chestTitle);
            Place(chestTitle.rectTransform, TopMiddle, new Vector2(0f, -30f), new Vector2(860f, 100f));
            Image resultIcon = AddImage(Box("Icon", chestCard, Center, new Vector2(0f, 60f), new Vector2(200f, 200f)), theme.coinSprite, theme.accent);
            resultIcon.preserveAspect = true;
            TMP_Text resultText = Text("Result", chestCard, theme.headingFont, 48f, theme.accent, string.Empty);
            Place(resultText.rectTransform, Center, new Vector2(0f, -90f), new Vector2(860f, 80f));
            UIButtonWidget popupOdds = Button("SecondaryButton", "OddsButton", chestCard, BottomMiddle, new Vector2(-196f, 40f), theme.standardButtonSize, strings.oddsButton);
            UIButtonWidget nice = Button("SecondaryButton", "NiceButton", chestCard, BottomMiddle, new Vector2(196f, 40f), theme.standardButtonSize, strings.niceButton);
            nice.SetColors(theme.accent, theme.darkTextOnAccent);
            popup.gameObject.SetActive(false);

            var screen = panel.gameObject.AddComponent<QuestsPanel>();
            UISetup.WireFields(screen, ("theme", theme), ("strings", strings), ("closeButton", close), ("questScroll", scroll),
                ("rowPrefab", row), ("noQuestsText", noQuests), ("weeklyHint", hint), ("weeklyClaimButton", weeklyClaim),
                ("chestProgressText", progress), ("chestOpenButton", open), ("oddsButton", odds),
                ("chestPopup", popup.gameObject), ("chestCard", chestCard), ("chestResultIcon", resultIcon),
                ("chestResultText", resultText), ("chestNiceButton", nice), ("chestOddsButton", popupOdds));
            WireArray(screen, "dayDots", dots);
            panel.gameObject.SetActive(false);
            return screen;
        }

        // ------------------------------------------------------------------
        // Lobby.unity: the menu character
        // ------------------------------------------------------------------

        private static void PatchLobby()
        {
            Scene scene = EditorSceneManager.OpenScene(LobbyScenePath, OpenSceneMode.Single);
            Transform stage = null;
            foreach (GameObject rootObject in scene.GetRootGameObjects())
            {
                if (rootObject.name == "MenuBanditShowcase") stage = rootObject.transform;
            }
            Transform bandit = stage != null ? stage.Find("BanditIdleCharacter") : null;
            if (bandit == null)
            {
                Debug.LogError("[ShopSetup] Lobby.unity has no menu character. Run Setup Private Room UI first.");
                return;
            }

            bool changed = false;
            Transform mount = bandit.Find("HatMount");
            if (mount == null)
            {
                // The menu body is a little slimmer than a player, so hats are too.
                mount = new GameObject("HatMount").transform;
                mount.SetParent(bandit, false);
                mount.localPosition = new Vector3(0f, 0.95f, 0f);
                mount.localScale = Vector3.one * 0.85f;
                changed = true;
            }

            WeaponVisuals weapons = Ensure<WeaponVisuals>(bandit.gameObject, ref changed);
            PlayerCosmetics cosmetics = Ensure<PlayerCosmetics>(bandit.gameObject, ref changed);
            MenuBanditDisplay display = Ensure<MenuBanditDisplay>(bandit.gameObject, ref changed);

            Transform stand = stage.Find("FlagStand");
            if (stand == null)
            {
                stand = BuildFlagStand(stage);
                changed = true;
            }

            if (changed)
            {
                UISetup.WireFields(cosmetics, ("hatMount", mount));
                UISetup.WireFields(display, ("theme", theme), ("cosmetics", cosmetics), ("weapons", weapons),
                    ("idle", bandit.GetComponent<MenuCharacterIdle>()), ("body", bandit.Find("Body").GetComponent<Renderer>()),
                    ("flagCloth", bandit.Find("FlagCloth").GetComponent<Renderer>()), ("flagStand", stand.gameObject));
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        // Where a capture effect is shown: a stand with the player's own flag.
        private static Transform BuildFlagStand(Transform stage)
        {
            var stand = new GameObject("FlagStand").transform;
            stand.SetParent(stage, false);
            Part(PrimitiveType.Cylinder, "Base", stand, new Vector3(0f, 0.05f, 0f), new Vector3(0.9f, 0.05f, 0.9f), theme.panel);
            Part(PrimitiveType.Cylinder, "Pole", stand, new Vector3(0f, 0.85f, 0f), new Vector3(0.07f, 0.8f, 0.07f), theme.text);
            Part(PrimitiveType.Cube, "Cloth", stand, new Vector3(0.33f, 1.42f, 0f), new Vector3(0.6f, 0.38f, 0.05f), theme.teamBlue);
            stand.gameObject.SetActive(false);
            return stand;
        }

        private static void Part(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Color color)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            part.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static T Ensure<T>(GameObject target, ref bool changed) where T : Component
        {
            if (target.TryGetComponent(out T existing)) return existing;
            changed = true;
            return target.AddComponent<T>();
        }

        // ------------------------------------------------------------------
        // Small helpers
        // ------------------------------------------------------------------

        private static UIButtonWidget BuildCoinPill(RectTransform parent, Vector2 position, bool tappable)
        {
            RectTransform touch = Box("CoinPill", parent, TopRight, position, CoinPillTouch);
            AddImage(touch, null, Color.clear).raycastTarget = tappable;

            RectTransform pill = Box("Pill", touch, Center, Vector2.zero, CoinPillSize);
            AddImage(pill, theme.pillSprite, theme.panelLight).type = Image.Type.Sliced;
            AddImage(Box("Coin", pill, new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(56f, 56f)), theme.coinSprite, theme.accent);
            TMP_Text amount = Text("Amount", pill, theme.headingFont, theme.bodyFontSize, theme.text, "0");
            UISetup.StretchFull(amount.rectTransform, 0f);
            amount.rectTransform.offsetMin = new Vector2(84f, 0f);
            amount.rectTransform.offsetMax = new Vector2(-24f, 0f);

            UISetup.WireFields(touch.gameObject.AddComponent<CoinPill>(), ("amount", amount));
            if (!tappable) return null;

            var button = touch.gameObject.AddComponent<Button>();
            button.targetGraphic = touch.GetComponent<Image>();
            touch.gameObject.AddComponent<UIButtonFeedback>().SetTheme(theme);
            var widget = touch.gameObject.AddComponent<UIButtonWidget>();
            UISetup.WireFields(widget, ("theme", theme), ("button", button));
            return widget;
        }

        private static RarityMark BuildRarityMark(Transform parent, Vector2 anchor, Vector2 position, float size, TextAnchor align)
        {
            RectTransform rect = Box("RarityMark", parent, anchor, position, new Vector2(size * 2f + 4f, size));
            Row(rect, 4f, controlSize: false);
            rect.GetComponent<HorizontalLayoutGroup>().childAlignment = align;
            Image first = AddImage(Box("First", rect, Center, Vector2.zero, new Vector2(size, size)), theme.circleSprite, theme.textDim);
            Image second = AddImage(Box("Second", rect, Center, Vector2.zero, new Vector2(size, size)), theme.circleSprite, theme.textDim);
            var mark = rect.gameObject.AddComponent<RarityMark>();
            UISetup.WireFields(mark, ("first", first), ("second", second));
            return mark;
        }

        private static UIButtonWidget BackButton(RectTransform parent)
        {
            UIButtonWidget back = Button("IconButton", "BackButton", parent, TopLeft, Vector2.zero, theme.minTouchTarget, null);
            back.SetIcon(theme.arrowSprite);
            back.transform.Find("Icon").localRotation = Quaternion.Euler(0f, 0f, 90f); // points left
            return back;
        }

        private static UIButtonWidget TeamButton(RectTransform parent, string name, string label, Sprite shape, float x)
        {
            UIButtonWidget button = Button("SecondaryButton", name, parent, BottomMiddle, new Vector2(x, 0f), new Vector2(220f, 120f), label);
            Image icon = AddImage(Box("Shape", button.transform, new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(40f, 40f)), shape, theme.text);
            icon.preserveAspect = true;
            return button;
        }

        private static void Heading(RectTransform parent, string name, string text, Sprite icon, Vector2 position, float width)
        {
            RectTransform row = Box(name, parent, TopLeft, position, new Vector2(width, 60f));
            Row(row, 12f, controlSize: false);
            AddImage(Box("Icon", row, Center, Vector2.zero, new Vector2(52f, 52f)), icon, theme.accent);
            TMP_Text label = Text("Text", row, theme.headingFont, theme.bodyFontSize, theme.text, text);
            label.rectTransform.sizeDelta = new Vector2(320f, 60f);
            label.alignment = TextAlignmentOptions.MidlineLeft;
        }

        private static UIButtonWidget Button(string prefab, string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, string label)
        {
            var button = UISetup.InstantiateChildWidget<UIButtonWidget>(prefab, parent, name);
            if (label != null) button.SetText(label);
            Place((RectTransform)button.transform, anchor, position, size);
            return button;
        }

        private static RectTransform Screen(string name, Transform parent, Color color)
        {
            RectTransform rect = UISetup.CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            AddImage(rect, null, color).raycastTarget = true; // keeps taps away from what is behind
            return rect;
        }

        private static RectTransform SafeArea(RectTransform parent)
        {
            RectTransform safe = UISetup.CreateRect("SafeArea", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safe.gameObject.AddComponent<SafeAreaFitter>().Configure(theme, true);
            return safe;
        }

        private static ScrollRect Scroll(RectTransform view)
        {
            AddImage(view, null, Color.clear).raycastTarget = true; // drags between the cards scroll too
            view.gameObject.AddComponent<RectMask2D>();

            RectTransform content = UISetup.CreateRect("Content", view, TopLeft, TopRight, Vector2.zero, Vector2.zero);
            content.pivot = TopMiddle;
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 60f;
            return scroll;
        }

        // A rectangle whose pivot sits on its anchor, so the position is the gap to that edge or corner.
        private static RectTransform Box(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            RectTransform rect = UISetup.CreateRect(name, parent, anchor, anchor, position, size);
            rect.pivot = anchor;
            return rect;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Row(RectTransform rect, float spacing, bool controlSize)
        {
            var row = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = spacing;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = controlSize;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
        }

        private static Image AddImage(RectTransform rect, Sprite sprite, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Image AddPanel(RectTransform rect, Color color)
        {
            Image image = AddImage(rect, theme.roundedPanelSprite, color);
            image.type = Image.Type.Sliced;
            image.raycastTarget = true;
            return image;
        }

        private static TMP_Text Text(string name, Transform parent, TMP_FontAsset font, float size, Color color, string content, Material material = null)
        {
            return UISetup.CreateTmpText(name, parent, font, size, color, TextAlignmentOptions.Center, content, material);
        }

        private static void Remove(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) Object.DestroyImmediate(child.gameObject);
        }

        private static void WireArray(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
