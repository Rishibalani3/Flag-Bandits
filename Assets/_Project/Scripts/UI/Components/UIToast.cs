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

        private Coroutine activeRoutine;

        private void Awake()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (theme == null) theme = UITheme.LoadFallback();
        }

        public void Show(string message, float durationOverride = -1f)
        {
            if (messageText != null) messageText.text = message ?? string.Empty;
            gameObject.SetActive(true);

            if (activeRoutine != null) StopCoroutine(activeRoutine);
            float hold = durationOverride > 0f ? durationOverride : (theme != null ? theme.toastHoldSeconds : 2f);
            activeRoutine = StartCoroutine(ToastRoutine(hold));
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

            float elapsed = 0f;
            const float fade = 0.14f;
            while (elapsed < fade)
            {
                elapsed += Time.unscaledDeltaTime;
                if (canvasGroup != null) canvasGroup.alpha = Mathf.Clamp01(elapsed / fade);
                yield return null;
            }
            if (canvasGroup != null) canvasGroup.alpha = 1f;

            float waited = 0f;
            while (waited < holdSeconds)
            {
                waited += Time.unscaledDeltaTime;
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
