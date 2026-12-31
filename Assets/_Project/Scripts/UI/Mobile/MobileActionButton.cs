using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace FlagBandits.UI
{
    /// <summary>
    /// Semi-transparent (player-chosen opacity) circular/pill touch action button that brightens (100%)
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

        // Disabled buttons fade with the chosen opacity: 25% alpha at the default 60%.
        private const float DisabledShare = 0.25f / MobileControlLayoutStore.DefaultOpacity;

        private int activePointerId = int.MinValue;
        private bool isInteractable = true;
        private bool isPressed;
        private Coroutine scaleTween;
        private float baseScale = 1f;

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
            CancelPress();
        }

        /// <summary>
        /// Sets the player's chosen size. Press animations scale relative to it, and the touch area
        /// never drops below the theme's minimum target even when the button is drawn smaller.
        /// </summary>
        public void SetBaseScale(float scale)
        {
            baseScale = Mathf.Max(0.1f, scale);
            if (!isPressed) RestoreScale();

            if (backgroundImage == null) return;
            Vector2 minTarget = MobileUiFactory.ResolveTheme(theme).minTouchTarget / baseScale;
            Vector2 grow = Vector2.Max(Vector2.zero, minTarget - backgroundImage.rectTransform.rect.size) * 0.5f;
            backgroundImage.raycastPadding = new Vector4(-grow.x, -grow.y, -grow.x, -grow.y);
        }

        /// <summary>Sets how visible the button is at rest. Pressed stays fully visible.</summary>
        public void SetOpacity(float opacity)
        {
            restAlpha = opacity;
            disabledAlpha = opacity * DisabledShare;
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>(); // may run before Awake
            ApplyVisualState();
        }

        /// <summary>Lets go of the button as if the finger had lifted.</summary>
        public void CancelPress()
        {
            bool wasPressed = isPressed;
            isPressed = false;
            activePointerId = int.MinValue;
            RestoreScale();
            ApplyVisualState();
            if (wasPressed) OnReleased?.Invoke();
        }

        private void RestoreScale()
        {
            if (scaleTween != null)
            {
                StopCoroutine(scaleTween);
                scaleTween = null;
            }
            transform.localScale = Vector3.one * baseScale;
        }

        public void SetInteractable(bool interactable)
        {
            if (isInteractable == interactable) return;
            isInteractable = interactable;
            if (!interactable && isPressed) CancelPress();
            ApplyVisualState();
        }

        public void SetLabel(string text)
        {
            if (labelText != null && labelText.text != text)
            {
                labelText.text = text;
            }
        }

        /// <summary>Drops the caption and centres the icon, for buttons whose icon says it all.</summary>
        public void ShowIconOnly()
        {
            if (iconImage == null) return;
            if (labelText != null) labelText.gameObject.SetActive(false);
            iconImage.rectTransform.anchoredPosition = Vector2.zero;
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
            UITween.ScaleTo(this, ref scaleTween, transform, transform.localScale, Vector3.one * (baseScale * scale), dur, overshoot: false);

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
            UITween.ScaleTo(this, ref scaleTween, transform, transform.localScale, Vector3.one * baseScale, dur, overshoot: true);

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
