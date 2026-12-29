using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace FlagBandits.UI
{
    /// <summary>
    /// Semi-transparent (60%) circular/pill touch action button that brightens (100%)
    /// and scales down slightly on press. Tracks pointerId for reliable multi-touch holds.
    /// </summary>
    public class MobileActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [Header("Theme & Visuals")]
        [SerializeField] private UITheme theme;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text labelText;

        [Header("Alpha States")]
        [SerializeField] private float restAlpha = 0.6f;
        [SerializeField] private float pressedAlpha = 1.0f;
        [SerializeField] private float disabledAlpha = 0.25f;

        private int activePointerId = int.MinValue;
        private bool isInteractable = true;
        private bool isPressed;
        private Coroutine scaleTween;

        public event Action OnPressedDown;
        public event Action OnReleased;

        public bool IsPressed => isPressed;
        public bool IsInteractable => isInteractable;
        public bool ExternalPointerControl { get; set; }

        private void Awake()
        {
            if (theme == null) theme = UITheme.LoadFallback();
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            ApplyVisualState();
        }

        private void OnDisable()
        {
            if (isPressed)
            {
                isPressed = false;
                activePointerId = int.MinValue;
                OnReleased?.Invoke();
            }
            transform.localScale = Vector3.one;
            ApplyVisualState();
        }

        public void SetInteractable(bool interactable)
        {
            if (isInteractable == interactable) return;
            isInteractable = interactable;
            if (!interactable && isPressed)
            {
                isPressed = false;
                activePointerId = int.MinValue;
                OnReleased?.Invoke();
                transform.localScale = Vector3.one;
            }
            ApplyVisualState();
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

        public void OnPointerDown(PointerEventData eventData)
        {
            if (ExternalPointerControl || MobileInputState.IsEditingLayout) return;
            if (!isInteractable || activePointerId != int.MinValue) return;
            activePointerId = eventData.pointerId;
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
            isPressed = false;
            ApplyVisualState();

            float dur = theme != null ? theme.buttonPressDuration : 0.08f;
            UITween.ScaleTo(this, ref scaleTween, transform, transform.localScale, Vector3.one, dur, overshoot: true);

            OnReleased?.Invoke();
        }

        private void ApplyVisualState()
        {
            if (ExternalPointerControl) return;
            if (canvasGroup != null)
            {
                if (!isInteractable) canvasGroup.alpha = disabledAlpha;
                else canvasGroup.alpha = isPressed ? pressedAlpha : restAlpha;
            }
        }
    }
}
