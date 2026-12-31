using UnityEngine;

namespace FlagBandits.Economy
{
    /// <summary>
    /// On/off flags of the shop economy (SHOP_ECONOMY.md section 3). Coin values are added in build step 2.
    /// </summary>
    [CreateAssetMenu(fileName = "EconomySettings", menuName = "Flag Bandits/Economy Settings")]
    public class EconomySettings : ScriptableObject
    {
        [Header("What players can see")]
        [Tooltip("Coins, quests, chest and shop. Keep off until coins are saved on the server (build step 7)")]
        public bool coinsEnabled;

        [Tooltip("Rewarded ad buttons. They also need Coins Enabled")]
        public bool adsEnabled;

        public bool ShowAds => coinsEnabled && adsEnabled;
    }
}
