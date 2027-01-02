using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using FlagBandits.Network;
using FlagBandits.Player;

namespace FlagBandits.UI
{
    /// <summary>
    /// Floating virtual joystick covering the left half of the screen.
    /// Appears where the thumb lands and resets on release. Pushing it to the edge sprints, or dragging up to the
    /// sprint button when the player chose that in the settings.
    /// </summary>
    public class FloatingJoystickUI : MonoBehaviour, IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const float SprintArrowSize = 44f;
        private const float SprintArrowGap = 8f;

        [Header("References")]
        [SerializeField] private RectTransform touchZone;
        [SerializeField] private RectTransform joystickBase;
        [SerializeField] private RectTransform joystickHandle;
        [SerializeField] private CanvasGroup joystickVisualGroup;

        [Header("Tuning (Reference px)")]
        [SerializeField] private float maxRadius = 96f;
        [SerializeField] private float deadZone = 0.08f;
        [SerializeField] private float activeAlpha = 0.78f;

        private int activePointerId = int.MinValue;
        private Vector2 originLocalPos;
        private Vector2 homeAnchoredPos;
        private bool homeCaptured;
        private bool isSprinting;
        private Image ringImage;
        private Color ringRestColor;
        private RectTransform sprintArrow;
        private SprintButtonUI sprintButton;
        private Vector2 thumbOffset; // from the middle of the stick in reference px, can leave the ring

        public RectTransform JoystickBase => joystickBase;

        private void Awake()
        {
            if (touchZone == null) touchZone = transform as RectTransform;
            CaptureHomePosition();
            BuildSprintVisual();
            ResetVisual();
        }

        private void BuildSprintVisual()
        {
            if (joystickBase == null) return;
            ringImage = joystickBase.GetComponent<Image>();
            if (ringImage != null) ringRestColor = ringImage.color;

            UITheme theme = MobileUiFactory.ResolveTheme();
            Vector2 mid = new Vector2(0.5f, 0.5f);
            sprintArrow = MobileUiFactory.CreateRect("SprintArrow", joystickBase, mid, mid, mid, Vector2.zero, Vector2.one * SprintArrowSize);
            MobileUiFactory.AddImage(sprintArrow, theme.arrowSprite, theme.accent, sliced: false, raycastTarget: false).preserveAspect = true;
            sprintArrow.gameObject.SetActive(false);
        }

        private void CaptureHomePosition()
        {
            if (homeCaptured || joystickBase == null) return;
            homeCaptured = true;
            homeAnchoredPos = joystickBase.anchoredPosition;
        }

        public void SetHomePosition(Vector2 anchoredPos)
        {
            homeCaptured = true;
            homeAnchoredPos = anchoredPos;
            if (joystickBase != null && activePointerId == int.MinValue)
            {
                joystickBase.anchoredPosition = homeAnchoredPos;
            }
        }

        /// <summary>Lets go of the stick as if the finger had lifted.</summary>
        public void CancelTouch()
        {
            activePointerId = int.MinValue;
            MobileInputState.SetMoveVector(Vector2.zero);
            SetSprinting(false);
            if (sprintButton != null) sprintButton.Hide();
            ResetVisual();
        }

        /// <summary>Re-reads the player's controls opacity.</summary>
        public void RefreshOpacity()
        {
            if (joystickVisualGroup == null) return;
            float opacity = MobileControlLayoutStore.Opacity;
            joystickVisualGroup.alpha = activePointerId != int.MinValue
                ? Mathf.Max(activeAlpha, opacity)
                : opacity * MobileControlsSettings.Active.moveStickRestShare;
        }

        // Also while the thumb rests: taking or dropping the flag changes what the button does.
        private void Update()
        {
            if (activePointerId != int.MinValue && !MobileInputState.IsEditingLayout) UpdateSprint(MobileInputState.MoveVector);
        }

        private void UpdateSprint(Vector2 move)
        {
            SettingsStore.EnsureLoaded();
            if (SettingsStore.SprintMode == TouchSprintMode.SprintButton) UpdateSprintFromButton(move);
            else UpdateSprintFromEdge(move);
        }

        // Once on, the sprint stays on in every direction until the stick comes back.
        private void UpdateSprintFromButton(Vector2 move)
        {
            MobileControlsSettings tuning = MobileControlsSettings.Active;
            NetworkPlayer player = NetworkPlayer.LocalHumanPlayer;
            bool isLocked = player != null && player.IsCarryingFlag;
            bool isOnButton = thumbOffset.magnitude >= tuning.sprintButtonStartDistance
                && Vector2.Angle(Vector2.up, thumbOffset) <= tuning.sprintButtonMaxAngle;
            bool isHeld = isSprinting && move.magnitude >= tuning.sprintStopDeflection;
            SetSprinting(!isLocked && (isOnButton || isHeld));

            if (sprintButton == null) sprintButton = SprintButtonUI.Create(joystickBase, (RectTransform)touchZone.parent);
            sprintButton.Show(isSprinting, isLocked);
        }

        // Starts at one deflection and stops at a lower one, so a thumb near the limit does not flicker.
        private void UpdateSprintFromEdge(Vector2 move)
        {
            if (sprintButton != null) sprintButton.Hide();
            MobileControlsSettings tuning = MobileControlsSettings.Active;
            float limit = isSprinting ? tuning.sprintStopDeflection : tuning.sprintStartDeflection;
            SetSprinting(move.sqrMagnitude > 0f && move.magnitude >= limit);
            if (sprintArrow != null && sprintArrow.gameObject.activeSelf != isSprinting) sprintArrow.gameObject.SetActive(isSprinting);
            if (!isSprinting || sprintArrow == null || joystickHandle == null) return;

            Vector2 direction = move.normalized;
            float knobEdge = maxRadius + joystickHandle.rect.width * 0.5f; // the arrow stays clear of the knob
            sprintArrow.anchoredPosition = direction * (knobEdge + SprintArrowGap + SprintArrowSize * 0.5f);
            sprintArrow.localRotation = Quaternion.FromToRotation(Vector3.up, direction);
        }

        private void SetSprinting(bool sprinting)
        {
            isSprinting = sprinting;
            MobileInputState.SetSprintHeld(sprinting);
            if (!sprinting && sprintArrow != null) sprintArrow.gameObject.SetActive(false); // only edge mode shows it
            if (ringImage != null) ringImage.color = sprinting ? MobileUiFactory.ResolveTheme().accent : ringRestColor;
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false; // the stick must react from the first pixel
        }

        private void OnDisable()
        {
            CancelTouch();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (MobileInputState.IsEditingLayout) return;
            if (activePointerId != int.MinValue) return;
            activePointerId = eventData.pointerId;
            thumbOffset = Vector2.zero;

            if (touchZone != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    touchZone, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
            {
                originLocalPos = localPoint;
                if (joystickBase != null)
                {
                    // localPosition, because the base may be anchored to a corner of the zone
                    joystickBase.localPosition = originLocalPos;
                }
            }

            if (joystickHandle != null)
            {
                joystickHandle.anchoredPosition = Vector2.zero;
            }

            RefreshOpacity();

            MobileInputState.SetMoveVector(Vector2.zero);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (MobileInputState.IsEditingLayout) return;
            if (eventData.pointerId != activePointerId || touchZone == null) return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    touchZone, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
            {
                return;
            }

            Vector2 offset = localPoint - originLocalPos;
            float baseScale = joystickBase != null ? Mathf.Max(0.5f, joystickBase.localScale.x) : 1f;
            thumbOffset = offset / baseScale;
            float radius = Mathf.Max(24f, maxRadius * baseScale);
            Vector2 clamped = Vector2.ClampMagnitude(offset, radius);

            if (joystickHandle != null)
            {
                // joystickHandle is a child of joystickBase, so compensate for base scale
                joystickHandle.anchoredPosition = clamped / baseScale;
            }

            Vector2 normalized = clamped / radius;
            if (normalized.magnitude < deadZone)
            {
                normalized = Vector2.zero;
            }

            MobileInputState.SetMoveVector(normalized);
            UpdateSprint(normalized);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;
            CancelTouch();
        }

        private void ResetVisual()
        {
            if (joystickBase != null && homeCaptured)
            {
                joystickBase.anchoredPosition = homeAnchoredPos;
            }

            if (joystickHandle != null)
            {
                joystickHandle.anchoredPosition = Vector2.zero;
            }

            RefreshOpacity();
        }
    }
}
