using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace FlagBandits.UI
{
    /// <summary>
    /// Reusable button component shared by PrimaryButton, SecondaryButton, and IconButton prefabs.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class UIButtonWidget : MonoBehaviour
    {
        [SerializeField] private UITheme theme;
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text label;

        public Button Button => button;

        private void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (theme == null) theme = UITheme.LoadFallback();
        }

        public void SetText(string text)
        {
            if (label != null) label.text = text;
        }

        public void SetIcon(Sprite sprite)
        {
            if (icon == null) return;
            icon.sprite = sprite;
            icon.gameObject.SetActive(sprite != null);
        }

        public void SetColors(Color bgColor, Color contentColor)
        {
            if (background != null) background.color = bgColor;
            if (label != null) label.color = contentColor;
            if (icon != null) icon.color = contentColor;
        }

        public void SetInteractable(bool interactable)
        {
            if (button != null) button.interactable = interactable;
        }

        public void BindClick(Action onClick)
        {
            if (button == null) button = GetComponent<Button>();
            if (button == null) return;
            button.onClick.RemoveAllListeners();
            if (onClick != null) button.onClick.AddListener(() => onClick());
        }
    }
}
