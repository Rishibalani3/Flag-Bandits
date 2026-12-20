using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace FlagBandits.UI
{
    /// <summary>
    /// Theme-driven toggle button with icon + color feedback (color + check/cross icon, never color alone).
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class UIToggle : MonoBehaviour
    {
        [SerializeField] private UITheme theme;
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private Image pillBackground;
        [SerializeField] private Image stateIcon;
        [SerializeField] private TMP_Text stateText;

        private bool currentValue;
        private bool canInteract = true;

        public bool Value => currentValue;
        public event Action<bool> OnValueChanged;

        private void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (theme == null) theme = UITheme.LoadFallback();
            if (button != null) button.onClick.AddListener(ToggleValue);
            RefreshVisual();
        }

        public void Configure(string label, bool initialValue)
        {
            if (labelText != null) labelText.text = label ?? string.Empty;
            SetValue(initialValue, notify: false);
        }

        public void SetValue(bool value, bool notify = false)
        {
            bool changed = currentValue != value;
            currentValue = value;
            RefreshVisual();
            if (notify && changed) OnValueChanged?.Invoke(currentValue);
        }

        public void SetInteractable(bool interactable)
        {
            canInteract = interactable;
            if (button != null) button.interactable = interactable;
        }

        private void ToggleValue()
        {
            if (!canInteract) return;
            SetValue(!currentValue, notify: true);
        }

        private void RefreshVisual()
        {
            if (theme == null) theme = UITheme.LoadFallback();

            if (pillBackground != null && theme != null)
            {
                pillBackground.color = currentValue ? theme.success : theme.panelLight;
            }
            if (stateIcon != null && theme != null)
            {
                stateIcon.sprite = currentValue ? theme.checkSprite : theme.crossSprite;
                stateIcon.color = currentValue ? theme.darkTextOnAccent : theme.textDim;
            }
            if (stateText != null && theme != null)
            {
                stateText.text = currentValue ? "ON" : "OFF";
                stateText.color = currentValue ? theme.darkTextOnAccent : theme.textDim;
            }
        }
    }
}
