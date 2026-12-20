using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace FlagBandits.UI
{
    /// <summary>
    /// Full-width event banner that slides down from the top, holds 2s, and slides back out.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class UIBanner : MonoBehaviour
    {
        [SerializeField] private UITheme theme;
        [SerializeField] private RectTransform panelRect;
        [SerializeField] private Image background;
        [SerializeField] private Image shapeIcon;
        [SerializeField] private TMP_Text bannerText;
        [SerializeField] private float shownOffsetY = -20f;
        [SerializeField] private float hiddenOffsetY = 240f;

        private Coroutine activeTween;

        private void Awake()
        {
            if (panelRect == null) panelRect = GetComponent<RectTransform>();
            if (theme == null) theme = UITheme.LoadFallback();
        }

        public void Show(string message, Color bgColor, Sprite iconSprite = null)
        {
            if (theme == null) theme = UITheme.LoadFallback();
            if (panelRect == null) panelRect = GetComponent<RectTransform>();

            if (bannerText != null) bannerText.text = message ?? string.Empty;
            if (background != null) background.color = bgColor;
            if (shapeIcon != null)
            {
                shapeIcon.sprite = iconSprite;
                shapeIcon.gameObject.SetActive(iconSprite != null);
                if (theme != null) shapeIcon.color = theme.text;
            }

            gameObject.SetActive(true);
            float slide = theme != null ? theme.bannerSlideDuration : 0.22f;
            float hold = theme != null ? theme.bannerHoldSeconds : 2f;

            UITween.PlayBannerSlide(this, ref activeTween, panelRect, hiddenOffsetY, shownOffsetY, slide, hold, () =>
            {
                activeTween = null;
                gameObject.SetActive(false);
            });
        }
    }
}
