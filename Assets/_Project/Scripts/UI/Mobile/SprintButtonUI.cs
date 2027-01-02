using UnityEngine;
using UnityEngine.UI;
using FlagBandits.Player;

namespace FlagBandits.UI
{
    /// <summary>
    /// The sprint button above the move stick (MAP_SKY_ISLANDS.md 17.4, used on every map). It belongs to the stick:
    /// it shows while a thumb is on it and moves along. The thumb drags up to it, so it is no touch target itself.
    /// FloatingJoystickUI decides when a sprint starts and ends.
    /// </summary>
    public class SprintButtonUI : MonoBehaviour
    {
        private const float IconShare = 0.6f;
        private const float LockShare = 0.42f;
        private const float LockedAlpha = 0.45f;

        private RectTransform rect;
        private RectTransform stick;
        private RectTransform area;
        private UITheme theme;
        private CanvasGroup group;
        private Image background;
        private Image icon;
        private GameObject lockIcon;

        /// <param name="stickBase">The stick's ring. The button becomes its child, so it has the same size setting.</param>
        /// <param name="safeArea">The button is never drawn outside of this.</param>
        public static SprintButtonUI Create(RectTransform stickBase, RectTransform safeArea)
        {
            Vector2 mid = new Vector2(0.5f, 0.5f);
            float size = MobileControlsSettings.Active.sprintButtonSize;
            RectTransform root = MobileUiFactory.CreateRect("SprintButton", stickBase, mid, mid, mid, Vector2.zero, Vector2.one * size);
            var button = root.gameObject.AddComponent<SprintButtonUI>();
            button.rect = root;
            button.stick = stickBase;
            button.area = safeArea;
            button.Build(size);
            button.Hide();
            return button;
        }

        private void Build(float size)
        {
            theme = MobileUiFactory.ResolveTheme();
            Vector2 mid = new Vector2(0.5f, 0.5f);
            group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            background = MobileUiFactory.AddImage(rect, theme.circleSprite, theme.panel, sliced: false, raycastTarget: false);
            MobileUiFactory.AddImage(MobileUiFactory.CreateStretched("Ring", rect), theme.ringSprite, theme.text, sliced: false, raycastTarget: false);

            RectTransform iconRect = MobileUiFactory.CreateRect("Icon", rect, mid, mid, mid, Vector2.zero, Vector2.one * (size * IconShare));
            icon = MobileUiFactory.AddImage(iconRect, theme.sprintSprite, theme.text, sliced: false, raycastTarget: false);

            float lockSize = size * LockShare;
            RectTransform lockRect = MobileUiFactory.CreateRect("Lock", rect, Vector2.one, Vector2.one, mid, Vector2.one * (-lockSize * 0.5f), Vector2.one * lockSize);
            MobileUiFactory.AddImage(lockRect, theme.lockSprite, theme.accent, sliced: false, raycastTarget: false);
            lockRect.gameObject.AddComponent<CanvasGroup>().ignoreParentGroups = true; // stays clear on the faded button
            lockIcon = lockRect.gameObject;
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        /// <summary>Shows the button above the stick. isLocked = a flag carrier can't sprint.</summary>
        public void Show(bool isSprinting, bool isLocked)
        {
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
                PlaceInsideArea(); // once is enough: the stick stays where the thumb landed
            }
            background.color = isSprinting ? theme.accent : theme.panel;
            icon.color = isSprinting ? theme.darkTextOnAccent : theme.text;
            group.alpha = isLocked ? LockedAlpha : 1f;
            if (lockIcon.activeSelf != isLocked) lockIcon.SetActive(isLocked);
        }

        private void PlaceInsideArea()
        {
            Vector3 wanted = stick.TransformPoint(new Vector3(0f, MobileControlsSettings.Active.sprintButtonOffset, 0f));
            Vector2 center = area.InverseTransformPoint(wanted);
            float half = rect.rect.height * 0.5f * stick.localScale.y;
            Rect limits = area.rect;
            center.x = Mathf.Clamp(center.x, limits.xMin + half, limits.xMax - half);
            center.y = Mathf.Clamp(center.y, limits.yMin + half, limits.yMax - half);
            rect.position = area.TransformPoint(center);
        }
    }
}
