using UnityEngine;

namespace FlagBandits.Economy
{
    /// <summary>
    /// On/off flags and coin values of the shop economy (SHOP_ECONOMY.md sections 3 and 5).
    /// Quests, weekly gift, chest and welcome gift are used from build step 5.
    /// </summary>
    [CreateAssetMenu(fileName = "EconomySettings", menuName = "Flag Bandits/Economy Settings")]
    public class EconomySettings : ScriptableObject
    {
        /// <summary>Editor only: shows coins without touching this asset, so a test cannot end up in a build.</summary>
        public const string EditorTestKey = "FB_ShowCoinsInEditor";

        [Header("What players can see")]
        [Tooltip("Coins, quests, chest and shop. Keep off until coins are saved on the server (build step 7)")]
        public bool coinsEnabled;

        [Tooltip("Rewarded ad buttons. They also need Coins Enabled")]
        public bool adsEnabled;

        [Tooltip("Items for real money. They also need Coins Enabled")]
        public bool moneyShopEnabled;

        [Tooltip("Swap a quest for another by watching an ad. Planned to stay off")]
        public bool questSwapEnabled;

        [Header("Match coins")]
        public MatchCoinSettings match = new MatchCoinSettings();

        [Header("Daily quests")]
        public int questCoins = 30;
        public int newQuestsPerDay = 3;
        public int maxOpenQuests = 6;

        [Tooltip("The easy quest that normally comes first")]
        public string firstQuestId = "q_finish";

        public QuestDefinition[] quests =
        {
            new QuestDefinition("q_finish", "Finish 2 matches", 2, QuestCounter.Matches),
            new QuestDefinition("q_take", "Take the enemy flag 2 times", 2, QuestCounter.FlagsTaken),
            new QuestDefinition("q_capture", "Capture 1 flag", 1, QuestCounter.Captures),
            new QuestDefinition("q_stop", "Stop 1 flag carrier", 1, QuestCounter.CarrierKills),
            new QuestDefinition("q_kills", "Get 5 kills", 5, QuestCounter.Kills),
            new QuestDefinition("q_private", "Finish 1 match in a Private Room", 1, QuestCounter.PrivateMatches)
        };

        [Header("Weekly gift")]
        public int weeklyGiftDays = 3;
        public int weeklyGiftCoins = 100;

        [Header("Bandit Chest")]
        public int matchesPerChest = 5;
        public int chestSmallCoins = 40;
        public int chestBigCoins = 80;

        [Tooltip("Instead of an item, when the player owns every common coin item")]
        public int chestNoItemCoins = 250;

        [Tooltip("Percent. Small, big and item chance must add up to 100")]
        public int chestSmallChance = 70;
        public int chestBigChance = 25;
        public int chestItemChance = 5;

        [Header("Welcome gift")]
        public int welcomeGiftCoins = 150;

        [Tooltip("Item given with the coins")]
        public string welcomeGiftItemId = "badge_rookie";

        public bool ShowCoins
        {
            get
            {
#if UNITY_EDITOR
                if (UnityEditor.EditorPrefs.GetBool(EditorTestKey, false)) return true;
#endif
                return coinsEnabled;
            }
        }

        public bool ShowAds => ShowCoins && adsEnabled;

        /// <summary>The web version never sells for money.</summary>
        public bool ShowMoneyShop => ShowCoins && moneyShopEnabled && Application.platform != RuntimePlatform.WebGLPlayer;
    }
}
