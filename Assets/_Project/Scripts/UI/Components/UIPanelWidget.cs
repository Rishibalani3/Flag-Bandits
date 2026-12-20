using UnityEngine;
using UnityEngine.UI;

namespace FlagBandits.UI
{
    /// <summary>
    /// Themed container panel with optional pop-in motion (scale 0.8 -> 1 in 0.2s with overshoot).
    /// </summary>
    public class UIPanelWidget : MonoBehaviour
    {
        [SerializeField] private UITheme theme;
        [SerializeField] private Image background;
        [SerializeField] private bool popInOnEnable = true;

        private Coroutine popTween;

        private void Awake()
        {
            if (theme == null) theme = UITheme.LoadFallback();
        }

        private void OnEnable()
        {
            if (popInOnEnable) PlayPopIn();
        }

        public void PlayPopIn()
        {
            UITween.PlayPanelPopIn(this, ref popTween, transform, theme);
        }

        public void SetBackgroundColor(Color color)
        {
            if (background != null) background.color = color;
        }
    }
}
