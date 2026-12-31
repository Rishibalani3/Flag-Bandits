using UnityEngine;
using UnityEngine.EventSystems;

namespace FlagBandits.UI
{
    /// <summary>
    /// Floating virtual joystick covering the left half of the screen.
    /// Appears where the thumb lands and resets smoothly on release.
    /// </summary>
    public class FloatingJoystickUI : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("References")]
        [SerializeField] private RectTransform touchZone;
        [SerializeField] private RectTransform joystickBase;
        [SerializeField] private RectTransform joystickHandle;
        [SerializeField] private CanvasGroup joystickVisualGroup;

        [Header("Tuning (Reference px)")]
        [SerializeField] private float maxRadius = 96f;
        [SerializeField] private float deadZone = 0.08f;
        [SerializeField] private float idleAlpha = 0.24f;
        [SerializeField] private float activeAlpha = 0.78f;
        [Tooltip("Minimum rest alpha, so players can see where their stick's home is.")]
        [SerializeField] private float homeGhostAlpha = 0.24f;

        private int activePointerId = int.MinValue;
        private Vector2 originLocalPos;
        private Vector2 homeAnchoredPos;
        private bool homeCaptured;

        public RectTransform JoystickBase => joystickBase;

        private void Awake()
        {
            if (touchZone == null) touchZone = transform as RectTransform;
            CaptureHomePosition();
            ResetVisual();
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
            ResetVisual();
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

            if (joystickVisualGroup != null)
            {
                joystickVisualGroup.alpha = activeAlpha;
            }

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

            if (joystickVisualGroup != null)
            {
                joystickVisualGroup.alpha = Mathf.Max(idleAlpha, homeGhostAlpha);
            }
        }
    }
}
