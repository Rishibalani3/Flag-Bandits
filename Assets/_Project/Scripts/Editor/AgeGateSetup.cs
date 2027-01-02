#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;
using FlagBandits.Economy;
using FlagBandits.UI;

namespace FlagBandits.Editor
{
    /// <summary>
    /// Adds the age question and the blocked screen to MainMenuCanvas.prefab. Safe to run again; run it
    /// after Setup Menus or Setup Private Room UI, because those rebuild the whole prefab.
    /// </summary>
    public static class AgeGateSetup
    {
        private const string ThemePath = "Assets/_Project/Settings/UITheme.asset";
        private const string StringsPath = "Assets/_Project/Settings/UIStrings.asset";
        private const string MenuPrefabPath = "Assets/_Project/Prefabs/UI/MainMenuCanvas.prefab";
        private const string PanelName = "AgeGate";

        // 1920x1080 reference, measured from the middle of the screen.
        private const float TitleY = 260f;
        private const float DropdownX = 260f;
        private const float DropdownY = 70f;
        private const float ContinueY = -160f;
        private const float ListHeight = 480f; // 4 rows, ends above the bottom edge
        private const float ListScrollSpeed = 60f;
        private const float BlockedTextY = 90f;
        private const float CloseY = -120f;

        [MenuItem("Flag Bandits/Setup Age Question")]
        public static void SetupAgeQuestion()
        {
            UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            UIStrings strings = AssetDatabase.LoadAssetAtPath<UIStrings>(StringsPath);
            if (theme == null || strings == null)
            {
                Debug.LogError("[AgeGateSetup] Missing UITheme or UIStrings.");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(MenuPrefabPath);
            try
            {
                Transform old = root.transform.Find(PanelName);
                if (old != null) Object.DestroyImmediate(old.gameObject);

                AgeGateUI gate = Build(root.transform, theme, strings);
                UISetup.WireFields(root.GetComponent<MenuController>(), ("ageGate", gate));
                PrefabUtility.SaveAsPrefabAsset(root, MenuPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            EditorUtility.SetDirty(strings); // writes the new texts into the asset, so they can be edited there
            AssetDatabase.SaveAssetIfDirty(strings);
            Debug.Log("[AgeGateSetup] Age question added to MainMenuCanvas.prefab.");
        }

        [MenuItem("Flag Bandits/Testing/Forget Age Answer")]
        public static void ForgetAnswer()
        {
            AgeGate.ResetForTesting();
            Debug.Log("[AgeGateSetup] Age answer forgotten. The question shows on the next start.");
        }

        [MenuItem("Flag Bandits/Testing/Make Age Block 30 Days Older")]
        public static void MakeBlockOlder()
        {
            AgeGate.AgeBlockForTesting(30);
            Debug.Log($"[AgeGateSetup] Blocked now: {AgeGate.IsBlocked}");
        }

        private static AgeGateUI Build(Transform canvas, UITheme theme, UIStrings strings)
        {
            var panel = UISetup.CreateRect(PanelName, canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            panel.gameObject.AddComponent<Image>().color = theme.bg;
            var gate = panel.gameObject.AddComponent<AgeGateUI>();

            var safe = UISetup.CreateRect("SafeArea", panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safe.gameObject.AddComponent<SafeAreaFitter>().Configure(theme, true);

            // Question
            var question = UISetup.CreateRect("Question", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            TMP_Text title = CreateText("Title", question, theme, strings.ageQuestion, TitleY);
            TMP_Dropdown month = CreateDropdown("MonthDropdown", question, theme, strings.monthPlaceholder, -DropdownX, out TMP_Text monthPlaceholder);
            TMP_Dropdown year = CreateDropdown("YearDropdown", question, theme, strings.yearPlaceholder, DropdownX, out TMP_Text yearPlaceholder);
            UIButtonWidget next = CreateButton("PrimaryButton", "ContinueButton", question, strings.continueButton, ContinueY, theme.mainButtonSize);

            // Blocked
            var blocked = UISetup.CreateRect("Blocked", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            TMP_Text blockedText = CreateText("Message", blocked, theme, strings.ageBlocked, BlockedTextY);
            UIButtonWidget close = CreateButton("SecondaryButton", "CloseButton", blocked, strings.closeButton, CloseY, theme.standardButtonSize);
            blocked.gameObject.SetActive(false);

            UISetup.WireFields(gate,
                ("theme", theme),
                ("strings", strings),
                ("questionGroup", question),
                ("questionText", title),
                ("monthDropdown", month),
                ("yearDropdown", year),
                ("monthPlaceholder", monthPlaceholder),
                ("yearPlaceholder", yearPlaceholder),
                ("continueButton", next),
                ("blockedGroup", blocked),
                ("blockedText", blockedText),
                ("closeButton", close));

            panel.gameObject.SetActive(false);
            return gate;
        }

        private static TMP_Text CreateText(string name, Transform parent, UITheme theme, string content, float y)
        {
            TMP_Text text = UISetup.CreateTmpText(name, parent, theme.headingFont, theme.headingFontSize, theme.text, TextAlignmentOptions.Center, content, theme.headingOutlineMaterial);
            text.rectTransform.anchoredPosition = new Vector2(0f, y);
            text.rectTransform.sizeDelta = new Vector2(1600f, 120f);
            text.enableAutoSizing = true;
            text.fontSizeMin = theme.bodyFontSize;
            text.fontSizeMax = theme.headingFontSize;
            return text;
        }

        private static UIButtonWidget CreateButton(string prefab, string name, Transform parent, string label, float y, Vector2 size)
        {
            var button = UISetup.InstantiateChildWidget<UIButtonWidget>(prefab, parent, name);
            button.SetText(label);
            Place(button.GetComponent<RectTransform>(), new Vector2(0f, y), size);
            return button;
        }

        private static TMP_Dropdown CreateDropdown(string name, Transform parent, UITheme theme, string placeholderText, float x, out TMP_Text placeholder)
        {
            var dropdown = UISetup.InstantiateChildWidget<TMP_Dropdown>("Dropdown", parent, name);
            var rect = dropdown.GetComponent<RectTransform>();
            Place(rect, new Vector2(x, DropdownY), rect.sizeDelta);

            RectTransform caption = dropdown.captionText.rectTransform;
            placeholder = UISetup.CreateTmpText("Placeholder", rect, theme.bodyFont, theme.bodyFontSize, theme.textDim, TextAlignmentOptions.MidlineLeft, placeholderText);
            placeholder.rectTransform.anchorMin = caption.anchorMin;
            placeholder.rectTransform.anchorMax = caption.anchorMax;
            placeholder.rectTransform.offsetMin = caption.offsetMin;
            placeholder.rectTransform.offsetMax = caption.offsetMax;
            dropdown.ClearOptions();
            dropdown.placeholder = placeholder;
            dropdown.SetValueWithoutNotify(-1);

            RectTransform list = dropdown.template;
            list.sizeDelta = new Vector2(list.sizeDelta.x, ListHeight);
            list.GetComponent<ScrollRect>().scrollSensitivity = ListScrollSpeed;
            return dropdown;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
#endif
