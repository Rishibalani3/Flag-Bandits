using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace FlagBandits.UI
{
    /// <summary>
    /// Host setting stepper (- value +) with 120x120 minimum touch targets on minus/plus buttons.
    /// </summary>
    public class UIStepper : MonoBehaviour
    {
        [SerializeField] private UITheme theme;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private TMP_Text valueText;
        [SerializeField] private Button minusButton;
        [SerializeField] private Button plusButton;

        private int minValue;
        private int maxValue = 10;
        private int stepSize = 1;
        private int currentValue;
        private string valueSuffix = string.Empty;
        private bool canInteract = true;

        public int Value => currentValue;
        public event Action<int> OnValueChanged;

        private void Awake()
        {
            if (theme == null) theme = UITheme.LoadFallback();
            if (minusButton != null) minusButton.onClick.AddListener(() => Adjust(-stepSize));
            if (plusButton != null) plusButton.onClick.AddListener(() => Adjust(stepSize));
        }

        public void Configure(string label, int min, int max, int step, int initialValue, string suffix = "")
        {
            minValue = min;
            maxValue = Mathf.Max(min, max);
            stepSize = Mathf.Max(1, step);
            valueSuffix = suffix ?? string.Empty;

            if (labelText != null) labelText.text = label ?? string.Empty;
            SetValue(initialValue, notify: false);
        }

        public void SetValue(int value, bool notify = false)
        {
            int clamped = Mathf.Clamp(value, minValue, maxValue);
            bool changed = clamped != currentValue;
            currentValue = clamped;

            if (valueText != null) valueText.text = currentValue + valueSuffix;
            RefreshButtons();

            if (notify && changed) OnValueChanged?.Invoke(currentValue);
        }

        public void SetInteractable(bool interactable)
        {
            canInteract = interactable;
            RefreshButtons();
        }

        private void Adjust(int delta)
        {
            if (!canInteract) return;
            SetValue(currentValue + delta, notify: true);
        }

        private void RefreshButtons()
        {
            if (minusButton != null) minusButton.interactable = canInteract && currentValue > minValue;
            if (plusButton != null) plusButton.interactable = canInteract && currentValue < maxValue;
        }
    }
}
