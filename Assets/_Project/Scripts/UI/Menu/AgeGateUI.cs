using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using FlagBandits.Economy;

namespace FlagBandits.UI
{
    /// <summary>
    /// The age question and the blocked screen (SHOP_ECONOMY.md section 7.6). Shown by MenuController after
    /// the splash. The chosen month and year live only in the two dropdowns.
    /// </summary>
    public class AgeGateUI : MonoBehaviour
    {
        [SerializeField] private UITheme theme;
        [SerializeField] private UIStrings strings;

        [Header("Question")]
        [SerializeField] private RectTransform questionGroup;
        [SerializeField] private TMP_Text questionText;
        [SerializeField] private TMP_Dropdown monthDropdown;
        [SerializeField] private TMP_Dropdown yearDropdown;
        [SerializeField] private TMP_Text monthPlaceholder;
        [SerializeField] private TMP_Text yearPlaceholder;
        [SerializeField] private UIButtonWidget continueButton;

        [Header("Blocked")]
        [SerializeField] private RectTransform blockedGroup;
        [SerializeField] private TMP_Text blockedText;
        [SerializeField] private UIButtonWidget closeButton;

        private const int NothingChosen = -1; // the dropdowns then show their placeholder

        private Coroutine popTween;
        private Action allowedAction;
        private int firstYear;

        /// <summary>Shows the blocked screen or the question. onAllowed runs once the player may play.</summary>
        public void Open(Action onAllowed, Action onClose)
        {
            if (theme == null) theme = UITheme.LoadFallback();
            allowedAction = onAllowed;
            gameObject.SetActive(true);

            continueButton.BindClick(HandleContinue);
            closeButton.BindClick(onClose);
            // A web page cannot close itself.
            closeButton.gameObject.SetActive(Application.platform != RuntimePlatform.WebGLPlayer);

            if (AgeGate.IsBlocked) ShowBlocked();
            else ShowQuestion();
        }

        /// <summary>Back button: closes an open list. False when no list was open.</summary>
        public bool TryCloseList()
        {
            if (!monthDropdown.IsExpanded && !yearDropdown.IsExpanded) return false;
            monthDropdown.Hide();
            yearDropdown.Hide();
            return true;
        }

        private void ShowQuestion()
        {
            blockedGroup.gameObject.SetActive(false);
            questionGroup.gameObject.SetActive(true);

            questionText.text = strings.ageQuestion;
            monthPlaceholder.text = strings.monthPlaceholder;
            yearPlaceholder.text = strings.yearPlaceholder;
            continueButton.SetText(strings.continueButton);

            firstYear = DateTime.Now.Year;
            var years = new List<string>();
            for (int i = 0; i <= AgeGateSettings.Current.yearsInList; i++) years.Add((firstYear - i).ToString());
            Fill(monthDropdown, new List<string>(strings.monthNames));
            Fill(yearDropdown, years);

            RefreshContinue();
            UITween.PlayPanelPopIn(this, ref popTween, questionGroup, theme);
        }

        private void ShowBlocked()
        {
            questionGroup.gameObject.SetActive(false);
            blockedGroup.gameObject.SetActive(true);
            blockedText.text = strings.ageBlocked;
            closeButton.SetText(strings.closeButton);
            UITween.PlayPanelPopIn(this, ref popTween, blockedGroup, theme);
        }

        private void Fill(TMP_Dropdown dropdown, List<string> options)
        {
            dropdown.onValueChanged.RemoveAllListeners();
            dropdown.ClearOptions();
            dropdown.AddOptions(options);
            dropdown.SetValueWithoutNotify(NothingChosen);
            dropdown.onValueChanged.AddListener(_ => RefreshContinue());
        }

        private void RefreshContinue()
        {
            continueButton.SetInteractable(monthDropdown.value > NothingChosen && yearDropdown.value > NothingChosen);
        }

        private void HandleContinue()
        {
            if (monthDropdown.value <= NothingChosen || yearDropdown.value <= NothingChosen) return;

            if (!AgeGate.Submit(monthDropdown.value + 1, firstYear - yearDropdown.value))
            {
                ShowBlocked();
                return;
            }
            gameObject.SetActive(false);
            allowedAction?.Invoke();
        }
    }
}
