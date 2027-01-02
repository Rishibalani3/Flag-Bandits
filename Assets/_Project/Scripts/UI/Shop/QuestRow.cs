using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace FlagBandits.UI
{
    /// <summary>One daily quest: text, progress bar, and its coins or the claim button.</summary>
    public class QuestRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private Image progressFill;
        [SerializeField] private UIButtonWidget claimButton;
        [SerializeField] private GameObject reward;
        [SerializeField] private TMP_Text rewardText;

        public void Show(string text, int progress, int goal, int coins, UIStrings strings, Action onClaim)
        {
            bool done = progress >= goal;
            title.text = text;
            progressText.text = string.Format(strings.chestProgressFormat, progress, goal);
            progressFill.fillAmount = goal > 0 ? Mathf.Clamp01(progress / (float)goal) : 0f;

            reward.SetActive(!done);
            rewardText.text = coins.ToString();
            claimButton.gameObject.SetActive(done);
            claimButton.SetText(strings.claimButton);
            claimButton.BindClick(onClaim);
        }
    }
}
