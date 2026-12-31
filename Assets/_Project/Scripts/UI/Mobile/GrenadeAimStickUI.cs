using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using FlagBandits.Player;

namespace FlagBandits.UI
{
    /// <summary>
    /// Grenade button that also aims. A quick tap throws straight ahead. Holding or dragging shows the arc,
    /// and the drag turns the camera like the fire button. Letting go throws, unless the finger is on the
    /// cancel button that appears next to it. MobileActionButton on the same object draws the press.
    /// </summary>
    public class GrenadeAimStickUI : MonoBehaviour,
        IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const float CancelIconShare = 0.45f;
        private const float CancelHoverScale = 1.15f;
        private const float CancelTouchPadding = 10f;
        private const float CancelMinGap = 20f;

        private MobileActionButton actionButton;
        private RectTransform rect;
        private RectTransform parentRect;
        private RectTransform cancelButton;

        private int activePointerId = int.MinValue;
        private float pressTime;
        private Vector2 pressPoint;
        private bool isAiming;
        private bool isOverCancel;

        private bool IsHeld => activePointerId != int.MinValue;

        private void Awake()
        {
            actionButton = GetComponent<MobileActionButton>();
            rect = (RectTransform)transform;
            parentRect = (RectTransform)rect.parent;
        }

        private void OnDisable()
        {
            Cancel();
        }

        private void Update()
        {
            if (!IsHeld) return;

            // Picking up the flag or climbing a ladder locks the button while a finger is still on it.
            if (actionButton != null && !actionButton.IsInteractable)
            {
                Cancel();
                return;
            }
            if (!isAiming && Time.unscaledTime - pressTime >= MobileControlsSettings.Active.grenadeTapTime) BeginAim();
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false; // small corrections must move the camera at once
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!enabled || IsHeld || MobileInputState.IsEditingLayout) return;
            if (actionButton != null && !actionButton.IsInteractable) return;
            if (!TryGetPoint(eventData, out pressPoint)) return;

            activePointerId = eventData.pointerId;
            pressTime = Time.unscaledTime;
            MobileInputState.SetGrenadeState(true, false);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;

            SettingsStore.EnsureLoaded();
            MobileControlsSettings tuning = MobileControlsSettings.Active;
            MobileInputState.AddLookDelta(eventData.delta * (tuning.fireDragMultiplier * SettingsStore.FireDragSpeed));

            if (!TryGetPoint(eventData, out Vector2 point)) return;
            if (!isAiming && Vector2.Distance(point, pressPoint) >= tuning.grenadeTapDistance) BeginAim();
            if (isAiming) SetOverCancel(IsOnCancel(point));
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;
            if (isOverCancel)
            {
                Cancel();
                return;
            }
            EndTouch();
            MobileInputState.SetGrenadeState(false, false); // reports the release, which throws
        }

        private void Cancel()
        {
            if (!IsHeld) return;
            EndTouch();
            MobileInputState.CancelGrenade();
        }

        private void EndTouch()
        {
            activePointerId = int.MinValue;
            isAiming = false;
            isOverCancel = false;
            if (cancelButton != null) cancelButton.gameObject.SetActive(false);
        }

        private void BeginAim()
        {
            isAiming = true;
            MobileInputState.SetGrenadeState(true, true);
            ShowCancel();
        }

        private void SetOverCancel(bool over)
        {
            if (over == isOverCancel) return;
            isOverCancel = over;
            cancelButton.localScale = Vector3.one * (over ? CancelHoverScale : 1f);
            MobileInputState.SetGrenadeState(true, !over); // no arc while it would not be thrown
        }

        private bool TryGetPoint(PointerEventData eventData, out Vector2 point)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, eventData.position, eventData.pressEventCamera, out point);
        }

        private bool IsOnCancel(Vector2 point)
        {
            float reach = cancelButton.rect.width * 0.5f + CancelTouchPadding;
            return Vector2.Distance(point, cancelButton.localPosition) <= reach;
        }

        private void ShowCancel()
        {
            MobileControlsSettings tuning = MobileControlsSettings.Active;
            if (cancelButton == null) BuildCancel(tuning.grenadeCancelSize);

            float halfSize = tuning.grenadeCancelSize * 0.5f;
            float buttonRadius = rect.rect.height * 0.5f * rect.localScale.y;
            float offset = Mathf.Max(tuning.grenadeCancelOffset, buttonRadius + halfSize + CancelMinGap);
            Vector2 center = rect.localPosition;
            bool fitsAbove = center.y + offset + halfSize <= parentRect.rect.yMax;
            cancelButton.localPosition = center + Vector2.up * (fitsAbove ? offset : -offset);
            cancelButton.localScale = Vector3.one;
            cancelButton.SetAsLastSibling();
            cancelButton.gameObject.SetActive(true);
        }

        private void BuildCancel(float size)
        {
            UITheme theme = MobileUiFactory.ResolveTheme();
            Vector2 mid = new Vector2(0.5f, 0.5f);
            // Not a touch target: the finger that holds the grenade is checked by position instead.
            cancelButton = MobileUiFactory.CreateRect("GrenadeCancel", parentRect, mid, mid, mid, Vector2.zero, Vector2.one * size);
            MobileUiFactory.AddImage(cancelButton, theme.circleSprite, theme.danger, sliced: false, raycastTarget: false);
            RectTransform icon = MobileUiFactory.CreateRect("Icon", cancelButton, mid, mid, mid, Vector2.zero, Vector2.one * (size * CancelIconShare));
            MobileUiFactory.AddImage(icon, theme.crossSprite, theme.text, sliced: false, raycastTarget: false).preserveAspect = true;
        }
    }
}
