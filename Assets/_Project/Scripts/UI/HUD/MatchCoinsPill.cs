using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using FlagBandits.Economy;

namespace FlagBandits.UI
{
    /// <summary>
    /// The coins line on the results card: counts up to what the match paid and shows where it came from,
    /// or says why it paid nothing. ResultsOverlayUI adds it to the pill.
    /// </summary>
    public class MatchCoinsPill : MonoBehaviour
    {
        private TMP_Text label;
        private UITheme theme;
        private UIStrings strings;

        public void Bind(TMP_Text text, UITheme uiTheme, UIStrings uiStrings)
        {
            label = text;
            theme = uiTheme;
            strings = uiStrings;
        }

        public void Show(MatchReward reward)
        {
            gameObject.SetActive(true);
            StopAllCoroutines();

            bool paid = reward.outcome == CoinOutcome.Paid;
            label.color = paid ? theme.accent : theme.textDim;
            if (!paid)
            {
                label.text = GetReason(reward.outcome);
                return;
            }

            string details = $"  ({GetDetails(reward)})";
            if (isActiveAndEnabled) StartCoroutine(CountUp(reward.paid, details));
            else SetAmount(reward.paid, details);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private IEnumerator CountUp(int amount, string details)
        {
            float elapsed = 0f;
            while (elapsed < theme.coinCountDuration)
            {
                SetAmount(Mathf.RoundToInt(amount * elapsed / theme.coinCountDuration), details);
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
            SetAmount(amount, details);
        }

        private void SetAmount(int amount, string details)
        {
            label.text = string.Format(strings.coinsFormat, amount) + details;
        }

        private string GetDetails(MatchReward reward)
        {
            // The parts would not add up to the paid amount, so name the reason instead.
            if (reward.WasCapped) return strings.coinsCapped;

            var parts = new List<string> { string.Format(strings.coinsFinishFormat, reward.finishCoins) };
            if (reward.resultCoins > 0)
            {
                string format = reward.result == MatchResult.Win ? strings.coinsWinFormat : strings.coinsDrawFormat;
                parts.Add(string.Format(format, reward.resultCoins));
            }
            if (reward.flagCoins > 0) parts.Add(string.Format(strings.coinsFlagsFormat, reward.flagCoins));
            return string.Join(", ", parts);
        }

        private string GetReason(CoinOutcome outcome)
        {
            switch (outcome)
            {
                case CoinOutcome.WasAway: return strings.coinsWasAway;
                case CoinOutcome.DailyCapReached: return strings.coinsDailyCap;
                default: return strings.coinsJoinedTooLate;
            }
        }
    }
}
