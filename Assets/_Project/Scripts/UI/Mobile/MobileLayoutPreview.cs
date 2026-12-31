using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace FlagBandits.UI
{
    /// <summary>
    /// Stand-in for the in-match touch controls so the layout can be edited from the main menu.
    /// Builds look-alike controls on its own overlay canvas, opens the shared editor on them and
    /// removes itself when the editor closes.
    /// </summary>
    public class MobileLayoutPreview : MonoBehaviour, IMobileLayoutHost
    {
        private const int CanvasOrder = 400;

        private static MobileLayoutPreview current;

        private readonly Dictionary<string, RectTransform> targets = new Dictionary<string, RectTransform>();
        private RectTransform area;
        private RectTransform controlsRoot;
        private Canvas controlsLayer;
        private CanvasGroup controlsGroup;

        public bool IsLiveMatch => false;

        public static bool Open()
        {
            if (current != null) return true;

            var go = new GameObject("MobileLayoutPreview", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            current = go.AddComponent<MobileLayoutPreview>();
            if (current.BuildAndOpen()) return true;

            Destroy(go);
            current = null;
            return false;
        }

        private void OnDestroy()
        {
            if (current == this) current = null;
        }

        private void LateUpdate()
        {
            MobileUiFactory.EnsureLayer(controlsLayer, MobileLayoutEditorUI.ControlsOrder);
        }

        private bool BuildAndOpen()
        {
            UITheme theme = MobileUiFactory.ResolveTheme();

            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CanvasOrder;
            theme.ApplyCanvasScaler(GetComponent<CanvasScaler>());

            MobileUiFactory.AddImage(MobileUiFactory.CreateStretched("Background", transform), null, theme.bg, sliced: false, raycastTarget: true);

            area = MobileUiFactory.CreateStretched("SafeArea", transform);
            area.gameObject.AddComponent<SafeAreaFitter>().Configure(theme, true);
            controlsRoot = MobileUiFactory.CreateStretched("ControlsRoot", area);
            controlsGroup = controlsRoot.gameObject.AddComponent<CanvasGroup>();

            var items = new List<(MobileControlSpec, RectTransform)>();
            for (int i = 0; i < MobileControlCatalog.All.Count; i++)
            {
                MobileControlSpec spec = MobileControlCatalog.All[i];
                RectTransform target = BuildControl(spec, theme);
                targets[spec.Id] = target;
                items.Add((spec, target));
            }

            ApplySavedLayout();

            var editor = gameObject.AddComponent<MobileLayoutEditorUI>();
            editor.Initialize(this, area, items);
            editor.Closed += () => Destroy(gameObject);
            return editor.Open();
        }

        private RectTransform BuildControl(MobileControlSpec spec, UITheme theme)
        {
            Vector2 mid = new Vector2(0.5f, 0.5f);
            RectTransform rt = MobileUiFactory.CreateRect(spec.Id, controlsRoot, Vector2.zero, Vector2.zero, mid, Vector2.zero, spec.Size);

            if (spec.Id == MobileControlCatalog.Joystick)
            {
                MobileUiFactory.AddImage(rt, theme.ringSprite, theme.text, sliced: false, raycastTarget: false);
                RectTransform knob = MobileUiFactory.CreateRect("Knob", rt, mid, mid, mid, Vector2.zero, spec.Size * 0.46f);
                MobileUiFactory.AddImage(knob, theme.circleSprite, theme.accent, sliced: false, raycastTarget: false);
                return rt;
            }

            Color fill = theme.panel;
            Color content = theme.text;
            Sprite icon = null;
            switch (spec.Id)
            {
                case MobileControlCatalog.Fire: fill = theme.danger; icon = theme.pistolSprite; break;
                case MobileControlCatalog.Jump: fill = theme.panelLight; icon = theme.arrowSprite; break;
                case MobileControlCatalog.Grenade: icon = theme.grenadeSprite; break;
                case MobileControlCatalog.Context: fill = theme.accent; content = theme.darkTextOnAccent; break;
            }

            MobileUiFactory.AddImage(rt, spec.IsRound ? theme.circleSprite : theme.pillSprite, fill, sliced: !spec.IsRound, raycastTarget: false);
            RectTransform ring = MobileUiFactory.CreateStretched("Ring", rt);
            MobileUiFactory.AddImage(ring, spec.IsRound ? theme.ringSprite : theme.pillOutlineSprite, theme.text, sliced: !spec.IsRound, raycastTarget: false);

            if (icon != null)
            {
                RectTransform iconRt = MobileUiFactory.CreateRect("Icon", rt, mid, mid, mid, Vector2.zero, Vector2.one * (Mathf.Min(spec.Size.x, spec.Size.y) * 0.5f));
                MobileUiFactory.AddImage(iconRt, icon, content, sliced: false, raycastTarget: false).preserveAspect = true;
            }
            else
            {
                TMP_Text label = MobileUiFactory.AddText(MobileUiFactory.CreateStretched("Label", rt, 12f), theme, theme.minFontSize, content, TextAlignmentOptions.Center, spec.DisplayName);
                label.enableAutoSizing = true;
                label.fontSizeMin = 18f;
                label.fontSizeMax = theme.minFontSize;
            }
            return rt;
        }

        public void PlaceControl(string id, MobileControlPlacement placement)
        {
            if (targets.TryGetValue(id, out RectTransform target) && target != null)
            {
                MobileLayoutMath.Place(target, area, placement, MobileControlCatalog.Find(id));
            }
        }

        public void SetLayoutEditPreview(bool active)
        {
            if (active && controlsLayer == null)
            {
                controlsLayer = MobileUiFactory.AddLayer(controlsRoot.gameObject, MobileLayoutEditorUI.ControlsOrder, receivesTouches: false);
            }
        }

        public void PreviewOpacity(float opacity)
        {
            if (controlsGroup != null) controlsGroup.alpha = opacity;
        }

        public void ApplySavedLayout()
        {
            PreviewOpacity(MobileControlLayoutStore.Opacity);
            for (int i = 0; i < MobileControlCatalog.All.Count; i++)
            {
                MobileControlSpec spec = MobileControlCatalog.All[i];
                PlaceControl(spec.Id, MobileControlLayoutStore.GetOrDefault(spec));
            }
        }
    }
}
