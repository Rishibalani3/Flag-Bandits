using System;
using System.Collections;
using UnityEngine;

namespace FlagBandits.UI
{
    /// <summary>
    /// Lightweight unscaled-time coroutine tweens matching docs/design/UI_DESIGN.md motion timings.
    /// Zero third-party dependencies.
    /// </summary>
    public static class UITween
    {
        public static Coroutine ScaleTo(
            MonoBehaviour host,
            ref Coroutine activeHandle,
            Transform target,
            Vector3 fromScale,
            Vector3 toScale,
            float duration,
            bool overshoot = false,
            Action onComplete = null)
        {
            if (host == null || target == null) return null;
            if (activeHandle != null) host.StopCoroutine(activeHandle);

            if (!host.isActiveAndEnabled || duration <= 0f)
            {
                target.localScale = toScale;
                onComplete?.Invoke();
                activeHandle = null;
                return null;
            }

            activeHandle = host.StartCoroutine(ScaleRoutine(target, fromScale, toScale, duration, overshoot, onComplete));
            return activeHandle;
        }

        public static Coroutine PlayPanelPopIn(MonoBehaviour host, ref Coroutine activeHandle, Transform target, UITheme theme)
        {
            float start = theme != null ? theme.panelPopStartScale : 0.8f;
            float duration = theme != null ? theme.panelPopDuration : 0.2f;
            return ScaleTo(host, ref activeHandle, target, Vector3.one * start, Vector3.one, duration, overshoot: true);
        }

        public static Coroutine PlayBannerSlide(
            MonoBehaviour host,
            ref Coroutine activeHandle,
            RectTransform target,
            float hiddenY,
            float shownY,
            float slideDuration,
            float holdSeconds,
            Action onComplete = null)
        {
            if (host == null || target == null) return null;
            if (activeHandle != null) host.StopCoroutine(activeHandle);

            if (!host.isActiveAndEnabled)
            {
                SetAnchoredY(target, hiddenY);
                onComplete?.Invoke();
                activeHandle = null;
                return null;
            }

            activeHandle = host.StartCoroutine(BannerRoutine(target, hiddenY, shownY, slideDuration, holdSeconds, onComplete));
            return activeHandle;
        }

        public static Coroutine FadeCanvasGroup(
            MonoBehaviour host,
            ref Coroutine activeHandle,
            CanvasGroup group,
            float fromAlpha,
            float toAlpha,
            float duration,
            Action onComplete = null)
        {
            if (host == null || group == null) return null;
            if (activeHandle != null) host.StopCoroutine(activeHandle);

            if (!host.isActiveAndEnabled || duration <= 0f)
            {
                group.alpha = toAlpha;
                onComplete?.Invoke();
                activeHandle = null;
                return null;
            }

            activeHandle = host.StartCoroutine(FadeRoutine(group, fromAlpha, toAlpha, duration, onComplete));
            return activeHandle;
        }

        private static IEnumerator ScaleRoutine(
            Transform target,
            Vector3 fromScale,
            Vector3 toScale,
            float duration,
            bool overshoot,
            Action onComplete)
        {
            float elapsed = 0f;
            target.localScale = fromScale;

            while (elapsed < duration)
            {
                if (target == null) yield break;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = overshoot ? EaseOutBack(t) : EaseOutQuad(t);
                target.localScale = Vector3.LerpUnclamped(fromScale, toScale, eased);
                yield return null;
            }

            if (target != null) target.localScale = toScale;
            onComplete?.Invoke();
        }

        private static IEnumerator BannerRoutine(
            RectTransform target,
            float hiddenY,
            float shownY,
            float slideDuration,
            float holdSeconds,
            Action onComplete)
        {
            yield return MoveAnchoredYRoutine(target, hiddenY, shownY, slideDuration, overshoot: true);

            float waited = 0f;
            while (waited < holdSeconds)
            {
                if (target == null) yield break;
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            yield return MoveAnchoredYRoutine(target, shownY, hiddenY, slideDuration, overshoot: false);
            onComplete?.Invoke();
        }

        private static IEnumerator MoveAnchoredYRoutine(
            RectTransform target,
            float fromY,
            float toY,
            float duration,
            bool overshoot)
        {
            float elapsed = 0f;
            SetAnchoredY(target, fromY);

            if (duration <= 0f)
            {
                SetAnchoredY(target, toY);
                yield break;
            }

            while (elapsed < duration)
            {
                if (target == null) yield break;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = overshoot ? EaseOutBack(t) : EaseOutQuad(t);
                SetAnchoredY(target, Mathf.LerpUnclamped(fromY, toY, eased));
                yield return null;
            }

            if (target != null) SetAnchoredY(target, toY);
        }

        private static IEnumerator FadeRoutine(CanvasGroup group, float fromAlpha, float toAlpha, float duration, Action onComplete)
        {
            float elapsed = 0f;
            group.alpha = fromAlpha;

            while (elapsed < duration)
            {
                if (group == null) yield break;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                group.alpha = Mathf.Lerp(fromAlpha, toAlpha, EaseOutQuad(t));
                yield return null;
            }

            if (group != null) group.alpha = toAlpha;
            onComplete?.Invoke();
        }

        private static void SetAnchoredY(RectTransform rect, float y)
        {
            if (rect == null) return;
            Vector2 pos = rect.anchoredPosition;
            pos.y = y;
            rect.anchoredPosition = pos;
        }

        public static float EaseOutQuad(float t)
        {
            float inv = 1f - t;
            return 1f - inv * inv;
        }

        public static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float x = t - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }
    }
}
