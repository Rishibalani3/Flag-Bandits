using UnityEngine;
using TMPro;
using FlagBandits.Player;

namespace FlagBandits.UI
{
    /// <summary>
    /// Tells new players how to fly: a bubble on touch, a short message on PC. Leaves for good after the first second
    /// of flying (docs/design/UI_DESIGN.md, section 16.4). Added at runtime on maps with a jetpack.
    /// </summary>
    public class JetpackHintUI : MonoBehaviour
    {
        private const string PrefsKey = "FB_TouchHintsShown"; // shared with TouchHintsUI, each hint has its own bit
        private const int FlyDone = 4;
        private const float FlySecondsToLearn = 1f;
        private const float ToastDelay = 1.5f;
        private const float PlaceInterval = 0.25f;
        private const float Gap = 16f;
        private const float TextInset = 8f;
        private static readonly Vector2 BubbleSize = new Vector2(360f, 104f);
        private static readonly Vector3[] corners = new Vector3[4];

        private UIStrings strings;
        private RectTransform bubble;
        private TMP_Text bubbleText;
        private float flownSeconds;
        private float toastTime;
        private float nextPlaceTime;

        private void Start()
        {
            if ((PlayerPrefs.GetInt(PrefsKey, 0) & FlyDone) != 0)
            {
                Destroy(this);
                return;
            }

            UIThemeLocator locator = UIThemeLocator.Load();
            strings = locator != null && locator.strings != null ? locator.strings : ScriptableObject.CreateInstance<UIStrings>();
            toastTime = Time.unscaledTime + ToastDelay; // the HUD fades in first
        }

        private void OnDestroy()
        {
            if (bubble != null) Destroy(bubble.gameObject);
        }

        private void Update()
        {
            PlayerJetpack jetpack = PlayerJetpack.Local;
            if (jetpack == null) return;

            if (jetpack.IsThrusting) flownSeconds += Time.deltaTime;
            if (flownSeconds >= FlySecondsToLearn)
            {
                PlayerPrefs.SetInt(PrefsKey, PlayerPrefs.GetInt(PrefsKey, 0) | FlyDone);
                PlayerPrefs.Save();
                Destroy(this);
                return;
            }

            if (MobileInputState.ShouldShowTouchControls) UpdateBubble(jetpack.TouchFlyMode);
            else ShowToastOnce();
        }

        private void ShowToastOnce()
        {
            if (toastTime <= 0f || Time.unscaledTime < toastTime) return;
            toastTime = 0f;
            HudEvents.ShowToast(strings.flyHintDesktop);
        }

        private void UpdateBubble(TouchFlyMode mode)
        {
            if (Time.unscaledTime < nextPlaceTime || JumpDragUI.Current == null) return;
            nextPlaceTime = Time.unscaledTime + PlaceInterval;

            var controls = (RectTransform)JumpDragUI.Current.transform.parent;
            if (bubble == null) BuildBubble(controls);
            bubbleText.text = mode == TouchFlyMode.Stick ? strings.flyHintStick
                : mode == TouchFlyMode.HoldJump ? strings.flyHintJump
                : strings.flyHintBoth;

            var otherHints = controls.GetComponentInChildren<TouchHintsUI>();
            Transform sprintHint = otherHints != null ? otherHints.transform.Find("SprintHint") : null;
            bool show = !MobileInputState.IsEditingLayout && (mode != TouchFlyMode.Stick || sprintHint == null);
            bubble.gameObject.SetActive(show);
            if (show) Place(controls, mode, otherHints);
        }

        private void BuildBubble(RectTransform controls)
        {
            UITheme theme = MobileUiFactory.ResolveTheme();
            bubble = MobileUiFactory.CreateRect("FlyHint", controls, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, BubbleSize);
            MobileUiFactory.AddImage(bubble, theme.roundedPanelSprite, theme.accent, sliced: true, raycastTarget: false);
            bubbleText = MobileUiFactory.AddText(MobileUiFactory.CreateStretched("Text", bubble, TextInset), theme, theme.minFontSize,
                theme.darkTextOnAccent, TextAlignmentOptions.Center, "");
        }

        /// <summary>Above its control, and moved up past every other control and hint in the way.</summary>
        private void Place(RectTransform controls, TouchFlyMode mode, TouchHintsUI otherHints)
        {
            var stick = controls.GetComponentInChildren<FloatingJoystickUI>();
            RectTransform owner = mode == TouchFlyMode.Stick && stick != null ? stick.JoystickBase : (RectTransform)JumpDragUI.Current.transform;
            Rect own = GetRect(owner, controls);
            Vector2 area = controls.rect.size;
            float left = Mathf.Clamp(own.center.x - BubbleSize.x * 0.5f, 0f, area.x - BubbleSize.x);
            var spot = new Rect(left, own.yMax + Gap, BubbleSize.x, BubbleSize.y);

            bool moved = true;
            for (int pass = 0; moved && pass < controls.childCount; pass++)
            {
                moved = stick != null && MoveAbove(stick.JoystickBase, controls, ref spot);
                foreach (Transform child in controls)
                {
                    if (child.TryGetComponent(out MobileActionButton _)) moved |= MoveAbove((RectTransform)child, controls, ref spot);
                }
                if (otherHints == null) continue;
                foreach (Transform hint in otherHints.transform) moved |= MoveAbove((RectTransform)hint, controls, ref spot);
            }

            spot.y = Mathf.Min(spot.y, area.y - BubbleSize.y);
            bubble.anchoredPosition = new Vector2(spot.center.x, spot.y);
        }

        private static bool MoveAbove(RectTransform obstacle, RectTransform controls, ref Rect spot)
        {
            if (!obstacle.gameObject.activeInHierarchy) return false;
            Rect other = GetRect(obstacle, controls);
            if (!spot.Overlaps(other)) return false;
            spot.y = other.yMax + Gap;
            return true;
        }

        /// <summary>The place of a control, measured from the lower left corner of the controls.</summary>
        private static Rect GetRect(RectTransform target, RectTransform controls)
        {
            target.GetWorldCorners(corners);
            Vector2 min = (Vector2)controls.InverseTransformPoint(corners[0]) - controls.rect.min;
            Vector2 max = (Vector2)controls.InverseTransformPoint(corners[2]) - controls.rect.min;
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
