using System.Globalization;
using UnityEngine;
using TMPro;
using FlagBandits.Economy;

namespace FlagBandits.UI
{
    /// <summary>The coin balance in a corner of the menu and shop screens.</summary>
    public class CoinPill : MonoBehaviour
    {
        [SerializeField] private TMP_Text amount;

        /// <summary>Coin numbers look the same everywhere, such as 2,500.</summary>
        public static string Format(int coins)
        {
            return coins.ToString("N0", CultureInfo.InvariantCulture);
        }

        private void OnEnable()
        {
            EconomyService.OnChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            EconomyService.OnChanged -= Refresh;
        }

        private void Refresh()
        {
            if (amount != null) amount.text = Format(EconomyService.Coins);
        }
    }
}
