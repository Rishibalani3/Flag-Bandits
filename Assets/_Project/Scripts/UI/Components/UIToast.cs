using System.Collections;
using UnityEngine;
using TMPro;

namespace FlagBandits.UI
{
    /// <summary>
    /// Top-center transient toast message (defaults to 2s hold from UITheme.toastHoldSeconds).
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class UIToast : MonoBehaviour
    {
        [SerializeField] private UITheme theme;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text messageText;

        // Size limits for toasts built in code (1920x1080 reference). Prefab toasts keep their own size.
        private const float MinWidth = 640f;
        private const float MaxWidth = 1400f;
        private const float MinHeight = 96f;

        private Coroutine activeRoutine;
        private float holdRemaining;
        private bool fitToText;

        public bool IsShowing => activeRoutine != null;

        private void Awake()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (theme == null) theme = UITheme.LoadFallback();
        }

        private void OnDisable()
        {
            // Disabling the object also stops its coroutine.
            activeRoutine = null;
        }

        /// <summary>Wires a toast that was built in code. It resizes to fit each message.</summary>
        internal void Bind(UITheme uiTheme, CanvasGroup group, TMP_Text message)
        {
            theme = uiTheme;
            canvasGroup = group;
            messageText = message;
            fitToText = true;
        }

        public void Show(string message, float durationOverride = -1f)
        {
            if (messageText != null) messageText.text = message ?? string.Empty;
            gameObject.SetActive(true);
            if (fitToText) FitToText();

            if (activeRoutine != null) StopCoroutine(activeRoutine);
            float hold = durationOverride > 0f ? durationOverride : (theme != null ? theme.toastHoldSeconds : 2f);
            activeRoutine = StartCoroutine(ToastRoutine(hold));
        }

        /// <summary>Starts the fade-out now, so a waiting toast can follow.</summary>
        public void EndHold()
        {
            holdRemaining = 0f;
        }

        private void FitToText()
        {
            // The text is stretched inside the card, so its negative sizeDelta is the padding.
            Vector2 padding = -messageText.rectTransform.sizeDelta;
            Vector2 preferred = messageText.GetPreferredValues(messageText.text, MaxWidth - padding.x, 0f);
            ((RectTransform)transform).sizeDelta = new Vector2(
                Mathf.Clamp(Mathf.Ceil(preferred.x) + padding.x, MinWidth, MaxWidth),
                Mathf.Max(MinHeight, Mathf.Ceil(preferred.y) + padding.y));
        }

        public void HideImmediate()
        {
            if (activeRoutine != null)
            {
                StopCoroutine(activeRoutine);
                activeRoutine = null;
            }
            if (canvasGroup != null) canvasGroup.alpha = 0f;
            gameObject.SetActive(false);
        }

        private IEnumerator ToastRoutine(float holdSeconds)
        {
            if (canvasGroup != null) canvasGroup.alpha = 0f;
            holdRemaining = holdSeconds;

            float elapsed = 0f;
            const float fade = 0.14f;
            while (elapsed < fade)
            {
                elapsed += Time.unscaledDeltaTime;
                if (canvasGroup != null) canvasGroup.alpha = Mathf.Clamp01(elapsed / fade);
                yield return null;
            }
            if (canvasGroup != null) canvasGroup.alpha = 1f;

            while (holdRemaining > 0f)
            {
                holdRemaining -= Time.unscaledDeltaTime;
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < fade)
            {
                elapsed += Time.unscaledDeltaTime;
                if (canvasGroup != null) canvasGroup.alpha = 1f - Mathf.Clamp01(elapsed / fade);
                yield return null;
            }

            activeRoutine = null;
            gameObject.SetActive(false);
        }
    }
}
