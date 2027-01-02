using System;

namespace FlagBandits.Economy
{
    public enum PurchaseResult
    {
        Bought = 0,
        AlreadyOwned = 1,
        NotEnoughCoins = 2,
        NotForSale = 3
    }

    public enum ClaimKind
    {
        Quest = 0,
        WeeklyGift = 1,
        Chest = 2,
        WelcomeGift = 3
    }

    /// <summary>What a claim gave. Saved, so keep the field names.</summary>
    [Serializable]
    public class ClaimResult
    {
        /// <summary>False when there was nothing to claim under that id.</summary>
        public bool ok;
        public int coins;

        /// <summary>The item that was given, or empty.</summary>
        public string itemId;
    }

    /// <summary>One daily quest the player holds. Saved, so keep the field names.</summary>
    [Serializable]
    public class QuestState
    {
        /// <summary>Which quest of EconomySettings.quests this is.</summary>
        public string id;

        /// <summary>Unique per hand-out, so claiming it twice pays once.</summary>
        public string claimId;
        public int progress;
    }
}
