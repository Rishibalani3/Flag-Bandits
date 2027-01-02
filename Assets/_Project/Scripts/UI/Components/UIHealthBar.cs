using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace FlagBandits.UI
{
    /// <summary>A bar built in code: dark outline, colored fill and a white trail that follows when it drops.</summary>
    public class UIHealthBar : MonoBehaviour
    {
        private const float TrailHoldSeconds = 0.18f;
        private const float TrailSpeed = 0.65f; // share of the bar per second, like the player's health bar
        private const float ShakeSeconds = 0.25f;
        private const float ShakeDistance = 7f;
        private const float DropThreshold = 0.001f;

        private RectTransform rect;
        private RectTransform fill;
        private RectTransform trail;
        private Image fillImage;
        private TMP_Text label;
        private float value = 1f;
        private float trailValue = 1f;
        private float trailHoldUntil;
        private float shakeTimeLeft;

        public bool ShakesWhenHit { get; set; }
        public bool IsShown => gameObject.activeSelf;
        public Vector2 Position { get; private set; }

        public static UIHealthBar Create(string barName, Transform parent, UITheme theme, Vector2 size, float outline)
        {
            var center = new Vector2(0.5f, 0.5f);
            RectTransform rect = MobileUiFactory.CreateRect(barName, parent, center, center, center, Vector2.zero, size);
            var bar = rect.gameObject.AddComponent<UIHealthBar>();
            bar.rect = rect;

            MobileUiFactory.AddImage(MobileUiFactory.CreateStretched("Outline", rect, -outline), null, theme.outlineColor, false, false);
            MobileUiFactory.AddImage(MobileUiFactory.CreateStretched("Empty", rect), null, theme.bg, false, false);
            bar.trail = MobileUiFactory.CreateStretched("Trail", rect);
            MobileUiFactory.AddImage(bar.trail, null, theme.text, false, false);
            bar.fill = MobileUiFactory.CreateStretched("Fill", rect);
            bar.fillImage = MobileUiFactory.AddImage(bar.fill, null, theme.success, false, false);
            bar.Hide();
            return bar;
        }

        /// <param name="height">Taller than the bar when the text needs more room. 0 = as high as the bar.</param>
        public void AddText(UITheme theme, float size, float height = 0f)
        {
            RectTransform area = MobileUiFactory.CreateStretched("Text", rect);
            if (height > 0f) area.sizeDelta = new Vector2(0f, height - rect.sizeDelta.y);
            label = MobileUiFactory.AddText(area, theme, size, theme.text, TextAlignmentOptions.Center, string.Empty);
            if (theme.bodyExtraBoldOutlineMaterial != null) label.fontSharedMaterial = theme.bodyExtraBoldOutlineMaterial;
        }

        /// <summary>A small buggy drawn from a box and circles, at the left end of the bar.</summary>
        public void AddBuggyIcon(UITheme theme)
        {
            var left = new Vector2(0f, 0.5f);
            var center = new Vector2(0.5f, 0.5f);
            RectTransform icon = MobileUiFactory.CreateRect("BuggyIcon", rect, left, left, center, new Vector2(34f, 0f), new Vector2(44f, 28f));
            MobileUiFactory.AddImage(MobileUiFactory.CreateRect("Cage", icon, center, center, center, new Vector2(-2f, 7f), new Vector2(20f, 12f)), null, theme.text, false, false);
            MobileUiFactory.AddImage(MobileUiFactory.CreateRect("Body", icon, center, center, center, new Vector2(0f, -1f), new Vector2(42f, 9f)), null, theme.text, false, false);
            foreach (float x in new[] { -12f, 12f })
            {
                RectTransform wheel = MobileUiFactory.CreateRect("Wheel", icon, center, center, center, new Vector2(x, -7f), new Vector2(15f, 15f));
                MobileUiFactory.AddImage(wheel, theme.circleSprite, theme.outlineColor, false, false);
            }
        }

        public void Show(Vector2 position)
        {
            Position = position;
            if (!gameObject.activeSelf) gameObject.SetActive(true);

            Vector2 shake = Vector2.zero;
            if (shakeTimeLeft > 0f)
            {
                shakeTimeLeft -= Time.unscaledDeltaTime;
                float strength = ShakeDistance * Mathf.Max(0f, shakeTimeLeft) / ShakeSeconds;
                shake = new Vector2(Mathf.Sin(Time.unscaledTime * 68f), Mathf.Cos(Time.unscaledTime * 54f) * 0.4f) * strength;
            }
            rect.anchoredPosition = position + shake;
        }

        public void Hide()
        {
            shakeTimeLeft = 0f;
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        /// <param name="isInstant">No trail and no shake, for a bar that just appeared.</param>
        public void SetValue(float share, Color color, bool isInstant)
        {
            share = Mathf.Clamp01(share);
            if (isInstant)
            {
                trailValue = share;
            }
            else if (share < value - DropThreshold)
            {
                trailHoldUntil = Time.unscaledTime + TrailHoldSeconds;
                if (ShakesWhenHit) shakeTimeLeft = ShakeSeconds;
            }
            value = share;

            if (trailValue < value) trailValue = value;
            else if (Time.unscaledTime >= trailHoldUntil) trailValue = Mathf.MoveTowards(trailValue, value, TrailSpeed * Time.unscaledDeltaTime);

            fill.anchorMax = new Vector2(value, 1f);
            trail.anchorMax = new Vector2(trailValue, 1f);
            if (fillImage.color != color) fillImage.color = color;
        }

        public void SetText(string text)
        {
            if (label.text != text) label.text = text;
        }
    }
}
