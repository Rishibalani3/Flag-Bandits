using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace FlagBandits.UI
{
    /// <summary>
    /// Modal dialog popup with 60% black dimmer, title, message, and up to two action buttons.
    /// </summary>
    public class UIPopup : MonoBehaviour
    {
        [SerializeField] private UITheme theme;
        [SerializeField] private Image scrim;
        [SerializeField] private RectTransform card;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private UIButtonWidget primaryButton;
        [SerializeField] private UIButtonWidget secondaryButton;

        private Coroutine popTween;

        private void Awake()
        {
            if (theme == null) theme = UITheme.LoadFallback();
            if (scrim != null && theme != null) scrim.color = theme.scrimColor;
        }

        public void Show(
            string title,
            string message,
            string primaryLabel,
            Action onPrimary,
            string secondaryLabel = null,
            Action onSecondary = null)
        {
            gameObject.SetActive(true);
            if (scrim != null && theme != null) scrim.color = theme.scrimColor;
            if (titleText != null) titleText.text = title ?? string.Empty;
            if (messageText != null) messageText.text = message ?? string.Empty;

            if (primaryButton != null)
            {
                primaryButton.gameObject.SetActive(!string.IsNullOrEmpty(primaryLabel));
                primaryButton.SetText(primaryLabel);
                primaryButton.BindClick(() =>
                {
                    Hide();
                    onPrimary?.Invoke();
                });
            }

            if (secondaryButton != null)
            {
                bool showSecondary = !string.IsNullOrEmpty(secondaryLabel);
                secondaryButton.gameObject.SetActive(showSecondary);
                if (showSecondary)
                {
                    secondaryButton.SetText(secondaryLabel);
                    secondaryButton.BindClick(() =>
                    {
                        Hide();
                        onSecondary?.Invoke();
                    });
                }
            }

            if (card != null) UITween.PlayPanelPopIn(this, ref popTween, card, theme);
        }

        public void Hide()
        {
            if (popTween != null)
            {
                StopCoroutine(popTween);
                popTween = null;
            }
            gameObject.SetActive(false);
        }
    }
}
