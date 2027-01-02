using System.Collections.Generic;
using UnityEngine;
using TMPro;
using FlagBandits.Gameplay;
using FlagBandits.Player;

namespace FlagBandits.UI
{
    /// <summary>
    /// Two small bubbles for new touch players: how to aim and shoot, and how to sprint. Each one leaves for
    /// good once the player has done it, and none appear after the first matches.
    /// </summary>
    public class TouchHintsUI : MonoBehaviour
    {
        private const string PrefsKey = "FB_TouchHintsShown";
        private const int FireDone = 1;
        private const int SprintDone = 2;
        private const float Gap = 16f;
        private static readonly Vector2 BubbleSize = new Vector2(360f, 104f);

        private RectTransform area;
        private UIStrings strings;
        private IReadOnlyDictionary<string, RectTransform> placedControls;
        private RectTransform fireBubble;
        private RectTransform sprintBubble;
        private int done;

        /// <summary>Adds the hints under <paramref name="parent"/>. Returns null when this player no longer needs them.</summary>
        public static TouchHintsUI Create(Transform parent, RectTransform safeArea)
        {
            int done = PlayerPrefs.GetInt(PrefsKey, 0);
            if ((done & (FireDone | SprintDone)) == (FireDone | SprintDone)) return null; // other bits belong to other hints
            if (MatchHistory.CompletedMatches >= MobileControlsSettings.Active.hintMatches) return null;

            RectTransform root = MobileUiFactory.CreateStretched("TouchHints", parent);
            var hints = root.gameObject.AddComponent<TouchHintsUI>();
            hints.area = safeArea;
            hints.done = done;
            hints.Build(root);
            return hints;
        }

        private void Build(RectTransform root)
        {
            UITheme theme = MobileUiFactory.ResolveTheme();
            UIThemeLocator locator = UIThemeLocator.Load();
            strings = locator != null && locator.strings != null
                ? locator.strings
                : ScriptableObject.CreateInstance<UIStrings>();

            if ((done & FireDone) == 0) fireBubble = BuildBubble("FireHint", root, theme, strings.fireHint);
            if ((done & SprintDone) == 0) sprintBubble = BuildBubble("SprintHint", root, theme, GetSprintHint());
            SettingsStore.OnSettingsChanged += HandleSettingsChanged;
        }

        private void OnDestroy()
        {
            SettingsStore.OnSettingsChanged -= HandleSettingsChanged;
        }

        private static bool UsesSprintButton => SettingsStore.SprintMode == TouchSprintMode.SprintButton;

        private string GetSprintHint() => UsesSprintButton ? strings.sprintButtonHint : strings.sprintHint;

        private void HandleSettingsChanged()
        {
            if (sprintBubble != null) sprintBubble.GetComponentInChildren<TMP_Text>(true).text = GetSprintHint();
            if (placedControls != null) Reposition(placedControls);
        }

        private static RectTransform BuildBubble(string objectName, RectTransform root, UITheme theme, string message)
        {
            RectTransform bubble = MobileUiFactory.CreateRect(objectName, root, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, BubbleSize);
            MobileUiFactory.AddImage(bubble, theme.roundedPanelSprite, theme.accent, sliced: true, raycastTarget: false);
            MobileUiFactory.AddText(MobileUiFactory.CreateStretched("Text", bubble, 8f), theme, theme.minFontSize,
                theme.darkTextOnAccent, TextAlignmentOptions.Center, message);
            return bubble;
        }

        private void Update()
        {
            if (fireBubble != null && MobileInputState.IsFirePressed) Finish(ref fireBubble, FireDone);
            if (sprintBubble != null && MobileInputState.SprintHeld) Finish(ref sprintBubble, SprintDone);
        }

        private void Finish(ref RectTransform bubble, int flag)
        {
            Destroy(bubble.gameObject);
            bubble = null;
            done |= flag;
            PlayerPrefs.SetInt(PrefsKey, PlayerPrefs.GetInt(PrefsKey, 0) | done);
            PlayerPrefs.Save();
        }

        /// <summary>Puts each bubble above its control, clear of every other control in the current layout.</summary>
        public void Reposition(IReadOnlyDictionary<string, RectTransform> controls)
        {
            placedControls = controls;
            Place(fireBubble, MobileControlCatalog.Fire, controls);
            Place(sprintBubble, MobileControlCatalog.Joystick, controls);
        }

        private void Place(RectTransform bubble, string controlId, IReadOnlyDictionary<string, RectTransform> controls)
        {
            Vector2 areaSize = area.rect.size;
            if (bubble == null || areaSize.x <= 1f || !controls.ContainsKey(controlId)) return;

            Rect own = GetControlRect(controlId, controls[controlId]);
            float x = Mathf.Clamp(own.center.x, BubbleSize.x * 0.5f, areaSize.x - BubbleSize.x * 0.5f);
            float bottom = own.yMax + Gap;

            // Moving up past one control can run into the next, so check again until nothing is in the way.
            for (int pass = 0; pass < controls.Count; pass++)
            {
                bool moved = false;
                foreach (var control in controls)
                {
                    Rect other = GetControlRect(control.Key, control.Value);
                    var spot = new Rect(x - BubbleSize.x * 0.5f, bottom, BubbleSize.x, BubbleSize.y);
                    if (!spot.Overlaps(other)) continue;
                    bottom = other.yMax + Gap;
                    moved = true;
                }
                if (!moved) break;
            }

            bottom = Mathf.Min(bottom, areaSize.y - BubbleSize.y);
            bubble.anchoredPosition = new Vector2(x, bottom + BubbleSize.y * 0.5f);
        }

        private Rect GetControlRect(string id, RectTransform target)
        {
            MobileControlSpec spec = MobileControlCatalog.Find(id);
            MobileControlPlacement placement = MobileControlLayoutStore.GetOrDefault(spec);
            Vector2 size = target.rect.size * placement.scale;
            var rect = new Rect(MobileLayoutMath.GetCenter(placement, target, area, spec) - size * 0.5f, size);
            if (id == MobileControlCatalog.Joystick && UsesSprintButton)
            {
                MobileControlsSettings tuning = MobileControlsSettings.Active;
                rect.yMax = rect.center.y + (tuning.sprintButtonOffset + tuning.sprintButtonSize * 0.5f) * placement.scale;
            }
            return rect;
        }
    }
}
