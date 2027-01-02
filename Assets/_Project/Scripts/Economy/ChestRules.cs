namespace FlagBandits.Economy
{
    public enum ChestContent
    {
        SmallCoins = 0,
        BigCoins = 1,
        Item = 2
    }

    /// <summary>What a Bandit Chest holds (SHOP_ECONOMY.md section 5.5). Pure rules, so they can be checked.</summary>
    public static class ChestRules
    {
        public static int TotalChance(EconomySettings settings)
        {
            return settings.chestSmallChance + settings.chestBigChance + settings.chestItemChance;
        }

        /// <param name="roll">0 up to, not including, TotalChance.</param>
        public static ChestContent Pick(int roll, EconomySettings settings)
        {
            if (roll < settings.chestSmallChance) return ChestContent.SmallCoins;
            return roll < settings.chestSmallChance + settings.chestBigChance ? ChestContent.BigCoins : ChestContent.Item;
        }
    }
}
