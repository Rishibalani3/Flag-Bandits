using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Economy;

namespace FlagBandits.UI
{
    /// <summary>
    /// Daily quests, weekly gift and Bandit Chest (SHOP_ECONOMY.md 7.4), with the chest's own popup and its
    /// odds (5.5).
    /// </summary>
    public class QuestsPanel : MonoBehaviour
    {
        [SerializeField] private UITheme theme;
        [SerializeField] private UIStrings strings;
        [SerializeField] private UIButtonWidget closeButton;

        [Header("Quests")]
        [SerializeField] private ScrollRect questScroll;
        [SerializeField] private QuestRow rowPrefab;
        [SerializeField] private TMP_Text noQuestsText;

        [Header("Weekly gift")]
        [SerializeField] private Image[] dayDots;
        [SerializeField] private TMP_Text weeklyHint;
        [SerializeField] private UIButtonWidget weeklyClaimButton;

        [Header("Chest")]
        [SerializeField] private TMP_Text chestProgressText;
        [SerializeField] private UIButtonWidget chestOpenButton;
        [SerializeField] private UIButtonWidget oddsButton;

        [Header("Chest popup")]
        [SerializeField] private GameObject chestPopup;
        [SerializeField] private RectTransform chestCard;
        [SerializeField] private Image chestResultIcon;
        [SerializeField] private TMP_Text chestResultText;
        [SerializeField] private UIButtonWidget chestNiceButton;
        [SerializeField] private UIButtonWidget chestOddsButton;

        private readonly List<QuestRow> rows = new List<QuestRow>();
        private Coroutine popTween;

        public void Bind(Action onClose)
        {
            closeButton.BindClick(onClose);
            weeklyClaimButton.BindClick(() => Claim(ClaimKind.WeeklyGift, EconomyService.WeeklyGiftClaimId));
            chestOpenButton.BindClick(OpenChest);
            oddsButton.BindClick(ShowOdds);
            chestOddsButton.BindClick(ShowOdds);
            chestNiceButton.BindClick(() => chestPopup.SetActive(false));
        }

        private void OnEnable()
        {
            EconomyService.OnChanged += Refresh;
        }

        private void OnDisable()
        {
            EconomyService.OnChanged -= Refresh;
        }

        public void Open()
        {
            gameObject.SetActive(true);
            chestPopup.SetActive(false);
            EconomyService.Refresh();
            Refresh();
            questScroll.verticalNormalizedPosition = 1f;
        }

        public void Close()
        {
            chestPopup.SetActive(false);
            gameObject.SetActive(false);
        }

        /// <summary>Closes the chest popup first. False when the panel itself should close.</summary>
        public bool CloseChestPopup()
        {
            if (!chestPopup.activeSelf) return false;
            chestPopup.SetActive(false);
            return true;
        }

        private void Refresh()
        {
            ShowQuests();
            ShowWeeklyGift();
            ShowChest();
        }

        private void ShowQuests()
        {
            EconomySettings settings = EconomyLocator.Settings;
            int used = 0;
            foreach (QuestState state in EconomyService.Quests)
            {
                QuestDefinition quest = Array.Find(settings.quests, q => q.id == state.id);
                if (quest == null) continue;
                if (used == rows.Count) rows.Add(Instantiate(rowPrefab, questScroll.content));
                QuestRow row = rows[used++];
                row.gameObject.SetActive(true);
                string claimId = state.claimId;
                row.Show(quest.text, state.progress, quest.goal, settings.questCoins, strings, () => Claim(ClaimKind.Quest, claimId));
            }
            for (int i = used; i < rows.Count; i++) rows[i].gameObject.SetActive(false);

            noQuestsText.gameObject.SetActive(used == 0);
            noQuestsText.text = strings.noQuests;
        }

        private void ShowWeeklyGift()
        {
            int days = EconomyService.WeekDays;
            for (int i = 0; i < dayDots.Length; i++)
            {
                bool done = i < days;
                dayDots[i].sprite = done ? theme.checkSprite : theme.ringSprite;
                dayDots[i].color = done ? theme.success : theme.textDim;
            }

            bool waiting = EconomyService.WeeklyGiftClaimId != null;
            weeklyClaimButton.gameObject.SetActive(waiting);
            weeklyClaimButton.SetText(strings.claimButton);
            weeklyHint.text = strings.weeklyGiftHint;
        }

        private void ShowChest()
        {
            EconomySettings settings = EconomyLocator.Settings;
            chestProgressText.text = string.Format(strings.chestProgressFormat, EconomyService.ChestProgress, settings.matchesPerChest);
            chestOpenButton.gameObject.SetActive(EconomyService.ChestsWaiting > 0);
            chestOpenButton.SetText(strings.openButton);
        }

        private void Claim(ClaimKind kind, string claimId)
        {
            if (claimId == null) return;
            EconomyService.Claim(kind, claimId, result =>
            {
                if (result.ok) AppDialogs.ShowToast(string.Format(strings.coinsReceivedFormat, result.coins));
            });
        }

        private void OpenChest()
        {
            string claimId = EconomyService.ChestClaimId;
            if (claimId == null) return;
            EconomyService.Claim(ClaimKind.Chest, claimId, result =>
            {
                if (!result.ok) return;
                CosmeticItem item = string.IsNullOrEmpty(result.itemId) ? null : EconomyLocator.Catalog.Find(result.itemId);
                chestResultIcon.sprite = item != null ? item.icon : theme.coinSprite;
                chestResultIcon.color = item != null ? Color.white : theme.accent;
                chestResultText.text = item != null
                    ? string.Format(strings.chestGaveItemFormat, item.displayName)
                    : string.Format(strings.chestGaveCoinsFormat, result.coins);
                chestPopup.SetActive(true);
                UITween.PlayPanelPopIn(this, ref popTween, chestCard, theme);
            });
        }

        private void ShowOdds()
        {
            EconomySettings settings = EconomyLocator.Settings;
            int total = Mathf.Max(1, ChestRules.TotalChance(settings));
            var text = new StringBuilder();
            text.AppendLine(string.Format(strings.oddsCoinsFormat, settings.chestSmallCoins, 100 * settings.chestSmallChance / total));
            text.AppendLine(string.Format(strings.oddsCoinsFormat, settings.chestBigCoins, 100 * settings.chestBigChance / total));
            text.AppendLine(string.Format(strings.oddsItemFormat, 100 * settings.chestItemChance / total));
            text.Append(string.Format(strings.oddsNoItemFormat, settings.chestNoItemCoins));
            AppDialogs.ShowPopup(strings.oddsTitle, text.ToString(), strings.closeButton, null);
        }
    }
}
