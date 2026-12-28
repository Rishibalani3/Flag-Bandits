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
        [SerializeField] private float idleAlpha = 0f;
        [SerializeField] private float activeAlpha = 0.72f;

        private int activePointerId = int.MinValue;
        private Vector2 originLocalPos;

        private void Awake()
        {
            if (touchZone == null) touchZone = transform as RectTransform;
            ResetVisual();
        }

        private void OnDisable()
        {
            activePointerId = int.MinValue;
            MobileInputState.SetMoveVector(Vector2.zero);
            ResetVisual();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (activePointerId != int.MinValue) return;
            activePointerId = eventData.pointerId;

            if (touchZone != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    touchZone, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
            {
                originLocalPos = localPoint;
                if (joystickBase != null)
                {
                    joystickBase.anchoredPosition = originLocalPos;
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
            if (eventData.pointerId != activePointerId || touchZone == null) return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    touchZone, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
            {
                return;
            }

            Vector2 offset = localPoint - originLocalPos;
            float radius = Mathf.Max(20f, maxRadius);
            Vector2 clamped = Vector2.ClampMagnitude(offset, radius);

            if (joystickHandle != null)
            {
                joystickHandle.anchoredPosition = clamped;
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
            activePointerId = int.MinValue;
            MobileInputState.SetMoveVector(Vector2.zero);
            ResetVisual();
        }

        private void ResetVisual()
        {
            if (joystickHandle != null)
            {
                joystickHandle.anchoredPosition = Vector2.zero;
            }

            if (joystickVisualGroup != null)
            {
                joystickVisualGroup.alpha = idleAlpha;
            }
        }
    }
}
