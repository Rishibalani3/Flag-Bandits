using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace FlagBandits.UI
{
    /// <summary>
    /// Small helpers for the uGUI that the layout editor, its menu preview and the settings row build
    /// at runtime. Everything is styled from UITheme.
    /// </summary>
    public static class MobileUiFactory
    {
        private static UITheme cachedTheme;

        /// <summary>
        /// Finds the real theme. UITheme.asset is not in a Resources folder, so UITheme.LoadFallback()
        /// can return null in a build; the asset is still in memory because the HUD and menu prefabs use it.
        /// </summary>
        public static UITheme ResolveTheme(UITheme preferred = null)
        {
            if (preferred != null) cachedTheme = preferred;
            if (cachedTheme == null) cachedTheme = UITheme.LoadFallback();
            if (cachedTheme == null)
            {
                UITheme[] loaded = Resources.FindObjectsOfTypeAll<UITheme>();
                if (loaded.Length > 0) cachedTheme = loaded[0];
            }
            if (cachedTheme == null) cachedTheme = ScriptableObject.CreateInstance<UITheme>();
            return cachedTheme;
        }

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        public static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return rt;
        }

        public static RectTransform CreateStretched(string name, Transform parent, float inset = 0f)
        {
            return CreateRect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * (-2f * inset));
        }

        public static Image AddImage(RectTransform rt, Sprite sprite, Color color, bool sliced, bool raycastTarget)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sliced && sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            image.raycastTarget = raycastTarget;
            return image;
        }

        public static TMP_Text AddText(RectTransform rt, UITheme theme, float size, Color color, TextAlignmentOptions align, string content)
        {
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.font = theme.bodyExtraBoldFont != null ? theme.bodyExtraBoldFont : TMP_Settings.defaultFontAsset;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.text = content;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static Button AddPillButton(RectTransform rt, UITheme theme, string label, Color background, Color textColor, Action onClick)
        {
            Image image = AddImage(rt, theme.pillSprite, background, sliced: true, raycastTarget: true);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => onClick?.Invoke());
            rt.gameObject.AddComponent<UIButtonFeedback>().SetTheme(theme);

            AddText(CreateStretched("Label", rt, 10f), theme, theme.minFontSize, textColor, TextAlignmentOptions.Center, label);
            return button;
        }

        /// <summary>Adds a nested canvas that draws at its own sorting order. The object must be active.</summary>
        public static Canvas AddLayer(GameObject go, int order, bool receivesTouches)
        {
            var canvas = go.AddComponent<Canvas>();
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1
                | AdditionalCanvasShaderChannels.TexCoord2
                | AdditionalCanvasShaderChannels.TexCoord3
                | AdditionalCanvasShaderChannels.Normal
                | AdditionalCanvasShaderChannels.Tangent;
            EnsureLayer(canvas, order);
            if (receivesTouches) go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>Re-applies the override, which Unity ignores if it was set while the canvas was inactive.</summary>
        public static void EnsureLayer(Canvas canvas, int order)
        {
            if (canvas == null) return;
            if (!canvas.overrideSorting) canvas.overrideSorting = true;
            if (canvas.sortingOrder != order) canvas.sortingOrder = order;
        }
    }
}
