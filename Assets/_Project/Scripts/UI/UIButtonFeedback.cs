using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FlagBandits.UI
{
    /// <summary>
    /// Cartoony press/release scale bounce driven by UITheme motion settings.
    /// Scales down to 0.92 in 0.08s on press and bounces back on release.
    /// </summary>
    public class UIButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private UITheme theme;
        [SerializeField] private Transform target;

        private Selectable selectable;
        private Coroutine activeTween;
        private bool isPressed;

        private void Awake()
        {
            selectable = GetComponent<Selectable>();
            if (target == null) target = transform;
            if (theme == null) theme = UITheme.LoadFallback();
        }

        private void OnDisable()
        {
            if (activeTween != null)
            {
                StopCoroutine(activeTween);
                activeTween = null;
            }
            isPressed = false;
            if (target != null) target.localScale = Vector3.one;
        }

        public void SetTheme(UITheme uiTheme)
        {
            theme = uiTheme;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (selectable != null && !selectable.IsInteractable()) return;
            isPressed = true;

            float pressScale = theme != null ? theme.buttonPressScale : 0.92f;
            float duration = theme != null ? theme.buttonPressDuration : 0.08f;
            Transform t = target != null ? target : transform;

            UITween.ScaleTo(this, ref activeTween, t, t.localScale, Vector3.one * pressScale, duration, overshoot: false);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ReleaseScale();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            ReleaseScale();
        }

        private void ReleaseScale()
        {
            if (!isPressed) return;
            isPressed = false;

            float duration = theme != null ? theme.buttonPressDuration : 0.08f;
            Transform t = target != null ? target : transform;
            UITween.ScaleTo(this, ref activeTween, t, t.localScale, Vector3.one, duration * 1.4f, overshoot: true);
        }
    }
}
