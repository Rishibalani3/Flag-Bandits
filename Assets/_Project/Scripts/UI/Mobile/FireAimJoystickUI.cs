using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FlagBandits.UI
{
    /// <summary>
    /// Mini Militia-style twin-stick Aim + Fire joystick attached to the Fire button.
    /// Holding starts continuous firing; dragging the thumb pulls an inner aim knob and
    /// continuously turns the camera to track moving targets while walking with the left thumb.
    /// </summary>
    public class FireAimJoystickUI : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("Tuning (Reference px)")]
        [SerializeField] private float maxPullRadius = 86f;
        [SerializeField] private float deadZone = 0.06f;
        [SerializeField] private float restAlpha = 0.65f;
        [SerializeField] private float activeAlpha = 1.0f;

        private RectTransform selfRect;
        private CanvasGroup canvasGroup;
        private MobileActionButton actionButton;
        private RectTransform aimRingRect;
        private RectTransform aimKnobRect;
        private CanvasGroup aimVisualGroup;

        private int activePointerId = int.MinValue;
        private Vector2 pressOriginLocal;
        private Coroutine scaleTween;
        private bool visualBuilt;

        private void Awake()
        {
            selfRect = transform as RectTransform;
            canvasGroup = GetComponent<CanvasGroup>();
            actionButton = GetComponent<MobileActionButton>();
            if (actionButton != null)
            {
                actionButton.ExternalPointerControl = true;
            }
            BuildAimOverlay();
            ResetVisual();
        }

        private void OnEnable()
        {
            if (actionButton != null)
            {
                actionButton.ExternalPointerControl = true;
            }
            ResetVisual();
        }

        private void OnDisable()
        {
            ReleaseFire();
            ResetVisual();
        }

        private void BuildAimOverlay()
        {
            if (visualBuilt || selfRect == null) return;
            visualBuilt = true;

            UITheme theme = UITheme.LoadFallback();
            Sprite ringSprite = theme != null ? theme.ringSprite : null;
            Sprite circleSprite = theme != null ? theme.circleSprite : null;
            Color accent = theme != null ? theme.accent : new Color(1f, 0.79f, 0.24f, 1f);

            var existingRing = transform.Find("FireAimRing") as RectTransform;
            if (existingRing != null)
            {
                aimRingRect = existingRing;
                aimVisualGroup = existingRing.GetComponent<CanvasGroup>();
                aimKnobRect = existingRing.Find("AimKnob") as RectTransform;
                return;
            }

            // Outer translucent aim track (appears around the button when pulling)
            var ringGo = new GameObject("FireAimRing", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            ringGo.transform.SetParent(transform, false);
            aimRingRect = ringGo.GetComponent<RectTransform>();
            aimRingRect.anchorMin = new Vector2(0.5f, 0.5f);
            aimRingRect.anchorMax = new Vector2(0.5f, 0.5f);
            aimRingRect.anchoredPosition = Vector2.zero;
            aimRingRect.sizeDelta = new Vector2(maxPullRadius * 2.25f, maxPullRadius * 2.25f);

            aimVisualGroup = ringGo.GetComponent<CanvasGroup>();
            aimVisualGroup.alpha = 0f;
            aimVisualGroup.blocksRaycasts = false;
            aimVisualGroup.interactable = false;

            var ringImg = ringGo.GetComponent<Image>();
            ringImg.sprite = ringSprite != null ? ringSprite : circleSprite;
            ringImg.color = new Color(accent.r, accent.g, accent.b, 0.72f);
            ringImg.raycastTarget = false;

            // Inner glowing directional thumb knob
            var knobGo = new GameObject("AimKnob", typeof(RectTransform), typeof(Image));
            knobGo.transform.SetParent(aimRingRect, false);
            aimKnobRect = knobGo.GetComponent<RectTransform>();
            aimKnobRect.anchorMin = new Vector2(0.5f, 0.5f);
            aimKnobRect.anchorMax = new Vector2(0.5f, 0.5f);
            aimKnobRect.anchoredPosition = Vector2.zero;
            aimKnobRect.sizeDelta = new Vector2(72f, 72f);

            var knobImg = knobGo.GetComponent<Image>();
            knobImg.sprite = circleSprite;
            knobImg.color = new Color(accent.r, accent.g, accent.b, 0.92f);
            knobImg.raycastTarget = false;

            // Tiny inner dot for crosshair feel
            var dotGo = new GameObject("Dot", typeof(RectTransform), typeof(Image));
            dotGo.transform.SetParent(aimKnobRect, false);
            var dotRt = dotGo.GetComponent<RectTransform>();
            dotRt.anchorMin = new Vector2(0.5f, 0.5f);
            dotRt.anchorMax = new Vector2(0.5f, 0.5f);
            dotRt.anchoredPosition = Vector2.zero;
            dotRt.sizeDelta = new Vector2(18f, 18f);
            var dotImg = dotGo.GetComponent<Image>();
            dotImg.sprite = circleSprite;
            dotImg.color = Color.white;
            dotImg.raycastTarget = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (MobileInputState.IsEditingLayout) return;
            if (actionButton != null && !actionButton.IsInteractable) return;
            if (activePointerId != int.MinValue) return;

            activePointerId = eventData.pointerId;
            if (selfRect != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    selfRect, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
            {
                pressOriginLocal = localPt;
            }
            else
            {
                pressOriginLocal = Vector2.zero;
            }

            MobileInputState.SetFirePressed(true);
            MobileInputState.SetAimStickVector(Vector2.zero);

            if (canvasGroup != null) canvasGroup.alpha = activeAlpha;
            if (aimVisualGroup != null) aimVisualGroup.alpha = 0.85f;
            if (aimKnobRect != null) aimKnobRect.anchoredPosition = Vector2.zero;

            UITween.ScaleTo(this, ref scaleTween, transform, transform.localScale, transform.localScale, 0.01f, false);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (MobileInputState.IsEditingLayout) return;
            if (eventData.pointerId != activePointerId || selfRect == null) return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    selfRect, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
            {
                return;
            }

            Vector2 offset = localPt - pressOriginLocal;
            float radius = Mathf.Max(28f, maxPullRadius);
            Vector2 clamped = Vector2.ClampMagnitude(offset, radius);

            if (aimKnobRect != null)
            {
                aimKnobRect.anchoredPosition = clamped;
            }

            Vector2 normalized = clamped / radius;
            if (normalized.magnitude < deadZone)
            {
                normalized = Vector2.zero;
            }
            else
            {
                // Rescale past deadzone smoothly with a gentle precision curve near center
                float mag = Mathf.InverseLerp(deadZone, 1f, normalized.magnitude);
                float curved = Mathf.Lerp(mag, mag * mag, 0.35f);
                normalized = normalized.normalized * curved;
            }

            MobileInputState.SetAimStickVector(normalized);
            MobileInputState.SetFirePressed(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;
            ReleaseFire();
            ResetVisual();
        }

        private void ReleaseFire()
        {
            activePointerId = int.MinValue;
            MobileInputState.SetFirePressed(false);
            MobileInputState.SetAimStickVector(Vector2.zero);
        }

        private void ResetVisual()
        {
            if (aimKnobRect != null) aimKnobRect.anchoredPosition = Vector2.zero;
            if (aimVisualGroup != null) aimVisualGroup.alpha = 0f;
            if (canvasGroup != null) canvasGroup.alpha = restAlpha;
        }
    }
}
