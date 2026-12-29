using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace FlagBandits.UI
{
    /// <summary>
    /// Semi-transparent touch action button with circular hit filter (ICanvasRaycastFilter),
    /// global opacity from SettingsStore.ControlsOpacity, lock icon overlay, press bounce,
    /// and zero-GC stuck-input guard (UI_DESIGN.md 7.2, 7.8, 7.9).
    /// </summary>
    public class MobileActionButton : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, ICanvasRaycastFilter
    {
        [Header("Theme & Visuals")]
        [SerializeField] private UITheme theme;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private Image lockIcon;

        [Header("Hit Filter (7.2)")]
        [SerializeField] private bool useCircularHitFilter = true;
        [SerializeField] private float hitPaddingRefPx = 20f;
        [SerializeField] private float minHitRadiusRefPx = 60f;

        [Header("Alpha States")]
        [SerializeField] private float pressedAlpha = 1.0f;
        [SerializeField] private float disabledAlphaRatio = 0.25f;

        private RectTransform selfRect;
        private int activePointerId = int.MinValue;
        private int activeTouchId = -1;
        private bool activeIsTouch;
        private bool isInteractable = true;
        private bool isPressed;
        private bool isLocked;
        private Coroutine scaleTween;

        public event Action OnPressedDown;
        public event Action OnReleased;

        public bool IsPressed => isPressed;
        public bool IsInteractable => isInteractable;
        public bool ExternalPointerControl { get; set; }

        public void ConfigureHitFilter(bool circular, float paddingRefPx, float minRadiusRefPx = 60f)
        {
            useCircularHitFilter = circular;
            hitPaddingRefPx = paddingRefPx;
            minHitRadiusRefPx = minRadiusRefPx;
        }

        private void Awake()
        {
            selfRect = transform as RectTransform;
            if (theme == null) theme = UITheme.LoadFallback();
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (backgroundImage == null) backgroundImage = GetComponent<Image>();
            EnsureLockIcon();
            ApplyVisualState();
        }

        private void OnEnable()
        {
            MobileInputState.OnReleaseAllRequested += HandleForceRelease;
            SettingsStore.OnSettingsChanged += ApplyVisualState;
            ApplyVisualState();
        }

        private void OnDisable()
        {
            MobileInputState.OnReleaseAllRequested -= HandleForceRelease;
            SettingsStore.OnSettingsChanged -= ApplyVisualState;
            if (isPressed)
            {
                isPressed = false;
                activePointerId = int.MinValue;
                activeTouchId = -1;
                activeIsTouch = false;
                OnReleased?.Invoke();
            }
            transform.localScale = Vector3.one;
            ApplyVisualState();
        }

        private void Update()
        {
            if (!ExternalPointerControl
                && activePointerId != int.MinValue
                && !MobileInputState.IsPointerStillPressed(activeIsTouch, activeTouchId))
            {
                ForceRelease();
            }
        }

        private void HandleForceRelease()
        {
            if (!ExternalPointerControl && (isPressed || activePointerId != int.MinValue))
            {
                ForceRelease();
            }
        }

        private void ForceRelease()
        {
            bool wasPressed = isPressed;
            isPressed = false;
            activePointerId = int.MinValue;
            activeTouchId = -1;
            activeIsTouch = false;
            transform.localScale = Vector3.one;
            ApplyVisualState();
            if (wasPressed) OnReleased?.Invoke();
        }

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (selfRect == null) selfRect = transform as RectTransform;
            if (selfRect == null) return true;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(selfRect, screenPoint, eventCamera, out Vector2 local))
            {
                return false;
            }

            float scale = Mathf.Max(0.5f, Mathf.Abs(selfRect.localScale.x));
            if (useCircularHitFilter)
            {
                float visualRadius = Mathf.Max(selfRect.rect.width, selfRect.rect.height) * 0.5f;
                float hitRadiusRef = Mathf.Max(visualRadius * scale + hitPaddingRefPx, minHitRadiusRefPx);
                float hitRadiusLocal = hitRadiusRef / scale;
                return local.sqrMagnitude <= hitRadiusLocal * hitRadiusLocal;
            }
            else
            {
                float padLocal = hitPaddingRefPx / scale;
                Rect r = selfRect.rect;
                return local.x >= r.xMin - padLocal && local.x <= r.xMax + padLocal
                    && local.y >= r.yMin - padLocal && local.y <= r.yMax + padLocal;
            }
        }

        public void SetInteractable(bool interactable)
        {
            if (isInteractable == interactable) return;
            isInteractable = interactable;
            if (!interactable && isPressed)
            {
                isPressed = false;
                activePointerId = int.MinValue;
                activeTouchId = -1;
                activeIsTouch = false;
                OnReleased?.Invoke();
                transform.localScale = Vector3.one;
            }
            ApplyVisualState();
        }

        public void SetLocked(bool locked)
        {
            if (isLocked == locked) return;
            isLocked = locked;
            EnsureLockIcon();
            if (lockIcon != null)
            {
                lockIcon.gameObject.SetActive(locked);
            }
        }

        public void SetBackgroundColor(Color color)
        {
            if (backgroundImage != null) backgroundImage.color = color;
        }

        public void SetLabel(string text)
        {
            if (labelText != null && labelText.text != text)
            {
                labelText.text = text;
            }
        }

        public void SetIcon(Sprite sprite)
        {
            if (iconImage != null)
            {
                iconImage.sprite = sprite;
                iconImage.enabled = sprite != null;
            }
        }

        private void EnsureLockIcon()
        {
            if (lockIcon != null) return;
            Transform existing = transform.Find("LockIcon");
            if (existing != null)
            {
                lockIcon = existing.GetComponent<Image>();
                return;
            }
            if (theme == null || theme.lockSprite == null) return;

            var go = new GameObject("LockIcon", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-6f, -6f);
            rt.sizeDelta = new Vector2(34f, 34f);

            lockIcon = go.GetComponent<Image>();
            lockIcon.sprite = theme.lockSprite;
            lockIcon.color = theme.accent;
            lockIcon.raycastTarget = false;
            go.SetActive(isLocked);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (ExternalPointerControl || MobileInputState.IsEditingLayout) return;
            if (!isInteractable || activePointerId != int.MinValue) return;
            activePointerId = eventData.pointerId;
            MobileInputState.CapturePointerInfo(eventData, out activeIsTouch, out activeTouchId);
            isPressed = true;
            ApplyVisualState();

            float scale = theme != null ? theme.buttonPressScale : 0.92f;
            float dur = theme != null ? theme.buttonPressDuration : 0.08f;
            UITween.ScaleTo(this, ref scaleTween, transform, transform.localScale, Vector3.one * scale, dur, overshoot: false);

            OnPressedDown?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (ExternalPointerControl) return;
            if (eventData.pointerId != activePointerId) return;
            activePointerId = int.MinValue;
            activeTouchId = -1;
            activeIsTouch = false;
            isPressed = false;
            ApplyVisualState();

            float dur = theme != null ? theme.buttonPressDuration : 0.08f;
            UITween.ScaleTo(this, ref scaleTween, transform, transform.localScale, Vector3.one, dur, overshoot: true);

            OnReleased?.Invoke();
        }

        private void ApplyVisualState()
        {
            if (ExternalPointerControl || MobileInputState.IsEditingLayout) return;
            if (canvasGroup != null)
            {
                float rest = SettingsStore.ControlsOpacity;
                if (!isInteractable) canvasGroup.alpha = rest * disabledAlphaRatio;
                else canvasGroup.alpha = isPressed ? pressedAlpha : rest;
            }
        }
    }
}
