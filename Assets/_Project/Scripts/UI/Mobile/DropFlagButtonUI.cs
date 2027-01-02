using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FlagBandits.UI
{
    /// <summary>
    /// Turns the Grenade button into DROP FLAG while the local player carries the flag. Hold it until the ring around
    /// it is full. MobileControlsUI switches between this and GrenadeAimStickUI. Both sit on the same button, so its
    /// place in the layout stays the same.
    /// </summary>
    public class DropFlagButtonUI : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private const float RingGrowth = 44f; // the ring is drawn outside the button, where the thumb doesn't hide it
        private const string ButtonRingName = "Ring";

        private MobileActionButton actionButton;
        private Image buttonRing;
        private Color buttonRingColor;
        private Image progressRing;
        private int activePointerId = int.MinValue;

        private void Awake()
        {
            actionButton = GetComponent<MobileActionButton>();
            Transform ring = transform.Find(ButtonRingName);
            if (ring != null && ring.TryGetComponent(out buttonRing)) buttonRingColor = buttonRing.color;
        }

        private void OnEnable()
        {
            UITheme theme = MobileUiFactory.ResolveTheme();
            if (progressRing == null) progressRing = BuildProgressRing(theme);
            SetProgress(0f);
            if (buttonRing != null) buttonRing.color = theme.accent;

            UIThemeLocator locator = UIThemeLocator.Load();
            if (locator != null && locator.strings != null) actionButton.SetLabel(locator.strings.dropFlagButton);
            actionButton.SetIcon(theme.flagSprite);
        }

        private void OnDisable()
        {
            Release();
            SetProgress(0f);
            if (buttonRing != null) buttonRing.color = buttonRingColor;
            actionButton.SetIcon(MobileUiFactory.ResolveTheme().grenadeSprite);
        }

        public void SetProgress(float progress)
        {
            if (progressRing == null) return;
            progressRing.fillAmount = progress;
            progressRing.enabled = progress > 0f;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (activePointerId != int.MinValue || MobileInputState.IsEditingLayout) return;
            activePointerId = eventData.pointerId;
            MobileInputState.SetDropFlagHeld(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == activePointerId) Release();
        }

        private void Release()
        {
            activePointerId = int.MinValue;
            MobileInputState.SetDropFlagHeld(false);
        }

        private Image BuildProgressRing(UITheme theme)
        {
            RectTransform rt = MobileUiFactory.CreateStretched("DropProgress", transform, -RingGrowth * 0.5f);
            Image ring = MobileUiFactory.AddImage(rt, theme.ringSprite, theme.accent, sliced: false, raycastTarget: false);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            return ring;
        }
    }
}
