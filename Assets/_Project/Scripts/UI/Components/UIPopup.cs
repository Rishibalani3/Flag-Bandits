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
        private Action secondaryAction;
        private TMP_Text primaryLabelText;
        private TMP_Text secondaryLabelText;

        public bool IsOpen => gameObject.activeSelf;
        public event Action OnHidden;

        private void Awake()
        {
            if (theme == null) theme = UITheme.LoadFallback();
            if (scrim != null && theme != null) scrim.color = theme.scrimColor;
        }

        /// <summary>
        /// Wires a popup that was built in code. Its labels are passed in because UIButtonWidget only knows
        /// the label assigned in its prefab.
        /// </summary>
        internal void Bind(
            UITheme uiTheme,
            Image scrimImage,
            RectTransform cardRect,
            TMP_Text title,
            TMP_Text message,
            UIButtonWidget primary,
            TMP_Text primaryLabel,
            UIButtonWidget secondary,
            TMP_Text secondaryLabel)
        {
            theme = uiTheme;
            scrim = scrimImage;
            card = cardRect;
            titleText = title;
            messageText = message;
            primaryButton = primary;
            primaryLabelText = primaryLabel;
            secondaryButton = secondary;
            secondaryLabelText = secondaryLabel;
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
            secondaryAction = string.IsNullOrEmpty(secondaryLabel) ? null : onSecondary;
            if (scrim != null && theme != null) scrim.color = theme.scrimColor;
            if (titleText != null) titleText.text = title ?? string.Empty;
            if (messageText != null) messageText.text = message ?? string.Empty;

            if (primaryButton != null)
            {
                primaryButton.gameObject.SetActive(!string.IsNullOrEmpty(primaryLabel));
                primaryButton.SetText(primaryLabel);
                if (primaryLabelText != null) primaryLabelText.text = primaryLabel;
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
                    if (secondaryLabelText != null) secondaryLabelText.text = secondaryLabel;
                    secondaryButton.BindClick(Dismiss);
                }
            }

            if (card != null) UITween.PlayPanelPopIn(this, ref popTween, card, theme);
        }

        /// <summary>Same as pressing the secondary button. A one-button popup just closes.</summary>
        public void Dismiss()
        {
            Action action = secondaryAction;
            Hide();
            action?.Invoke();
        }

        public void Hide()
        {
            bool wasOpen = IsOpen;
            secondaryAction = null;
            if (popTween != null)
            {
                StopCoroutine(popTween);
                popTween = null;
            }
            gameObject.SetActive(false);
            if (wasOpen) OnHidden?.Invoke();
        }
    }
}
