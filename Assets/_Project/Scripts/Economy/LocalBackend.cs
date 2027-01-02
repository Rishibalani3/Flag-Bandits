using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlagBandits.Economy
{
    /// <summary>
    /// Development only: keeps coins in PlayerPrefs, where a player could edit them. Players must not see
    /// coins until the server version exists.
    /// </summary>
    public class LocalBackend : IEconomyBackend
    {
        public const string SaveKey = "FB_LocalEconomy";
        private const int RememberedMatches = 20;
        private const int RememberedClaims = 30;
        private const string WelcomeId = "welcome";

        [Serializable]
        private class PaidMatch
        {
            public string id;
            public MatchReward reward;
        }

        [Serializable]
        private class DoneClaim
        {
            public string id;
            public ClaimResult result;
        }

        [Serializable]
        private class SaveData
        {
            public int coins;
            public int day;
            public int matchCoinsToday;
            public List<PaidMatch> recentMatches = new List<PaidMatch>();
            public List<string> ownedItems = new List<string>();

            public int questDay; // day of the last hand-out, 0 = never
            public List<QuestState> quests = new List<QuestState>();

            public int week;
            public List<int> weekDays = new List<int>();
            public List<string> waitingGifts = new List<string>();

            public int chestProgress;
            public int chestsWaiting;
            public int chestsOpened;

            public int paidMatches;
            public bool welcomeClaimed;

            public int claimSerial;
            public List<DoneClaim> recentClaims = new List<DoneClaim>();
        }

        private readonly EconomySettings settings;
        private readonly CosmeticCatalog catalog;
        private readonly string saveKey;
        private readonly SaveData data;

        public int Coins => data.coins;
        public IReadOnlyList<QuestState> Quests => data.quests;

        public int WeekDays => data.week == UtcDay.WeekOf(UtcDay.Today)
            ? Math.Min(data.weekDays.Count, settings.weeklyGiftDays) : 0;

        public string WeeklyGiftClaimId => data.waitingGifts.Count > 0 ? data.waitingGifts[0] : null;
        public int ChestProgress => data.chestProgress;
        public int ChestsWaiting => data.chestsWaiting;
        public string ChestClaimId => data.chestsWaiting > 0 ? $"chest#{data.chestsOpened + 1}" : null;
        public string WelcomeClaimId => data.paidMatches > 0 && !data.welcomeClaimed ? WelcomeId : null;

        /// <param name="saveKey">Another key keeps a check apart from the real test coins.</param>
        public LocalBackend(EconomySettings settings, CosmeticCatalog catalog, string saveKey = SaveKey)
        {
            this.settings = settings;
            this.catalog = catalog;
            this.saveKey = saveKey;
            data = Load(saveKey);
        }

        public bool Owns(string itemId)
        {
            return !string.IsNullOrEmpty(itemId) && data.ownedItems.Contains(itemId);
        }

        public bool Refresh()
        {
            int today = UtcDay.Today;
            bool changed = false;

            int week = UtcDay.WeekOf(today);
            if (data.week != week)
            {
                data.week = week;
                data.weekDays.Clear();
                changed = true;
            }

            if (data.questDay == 0 || today > data.questDay)
            {
                int days = data.questDay == 0 ? 1 : today - data.questDay;
                QuestRules.HandOut(data.quests, days, settings, count => UnityEngine.Random.Range(0, count), ref data.claimSerial);
                data.questDay = today;
                changed = true;
            }
            else if (today < data.questDay)
            {
                data.questDay = today; // only a test clock goes back
                changed = true;
            }

            if (changed) Save();
            return changed;
        }

        public void ReportMatch(MatchReport report, Action<MatchReward> onDone)
        {
            PaidMatch known = data.recentMatches.Find(m => m.id == report.MatchId);
            if (known != null)
            {
                onDone?.Invoke(known.reward);
                return;
            }

            Refresh();
            if (data.day != UtcDay.Today)
            {
                data.day = UtcDay.Today;
                data.matchCoinsToday = 0;
            }

            MatchReward reward = MatchCoinRules.Calculate(report, settings.match, data.matchCoinsToday);
            data.coins += reward.paid;
            data.matchCoinsToday += reward.paid;
            data.recentMatches.Add(new PaidMatch { id = report.MatchId, reward = reward });
            if (data.recentMatches.Count > RememberedMatches) data.recentMatches.RemoveAt(0);

            // Quests still pay after the daily limit, so a full-length active match always counts for them.
            if (reward.outcome == CoinOutcome.Paid || reward.outcome == CoinOutcome.DailyCapReached)
            {
                QuestRules.Advance(data.quests, report, settings);
            }
            if (reward.outcome == CoinOutcome.Paid) CountPaidMatch();

            Save();
            onDone?.Invoke(reward);
        }

        public void BuyWithCoins(string itemId, Action<PurchaseResult> onDone)
        {
            CosmeticItem item = catalog != null ? catalog.Find(itemId) : null;
            PurchaseResult result;
            if (item == null || item.priceType != CosmeticPriceType.Coins) result = PurchaseResult.NotForSale;
            else if (Owns(itemId)) result = PurchaseResult.AlreadyOwned;
            else if (data.coins < catalog.GetPrice(item)) result = PurchaseResult.NotEnoughCoins;
            else
            {
                data.coins -= catalog.GetPrice(item);
                data.ownedItems.Add(itemId);
                Save();
                result = PurchaseResult.Bought;
            }
            onDone?.Invoke(result);
        }

        public void Claim(ClaimKind kind, string claimId, Action<ClaimResult> onDone)
        {
            DoneClaim done = data.recentClaims.Find(c => c.id == claimId);
            if (done != null)
            {
                onDone?.Invoke(done.result);
                return;
            }

            ClaimResult result = string.IsNullOrEmpty(claimId) ? null : Give(kind, claimId);
            if (result == null)
            {
                onDone?.Invoke(new ClaimResult());
                return;
            }

            result.ok = true;
            data.coins += result.coins;
            if (!string.IsNullOrEmpty(result.itemId) && !Owns(result.itemId)) data.ownedItems.Add(result.itemId);
            data.recentClaims.Add(new DoneClaim { id = claimId, result = result });
            if (data.recentClaims.Count > RememberedClaims) data.recentClaims.RemoveAt(0);
            Save();
            onDone?.Invoke(result);
        }

#if UNITY_EDITOR
        public void AddCoinsForTesting(int amount)
        {
            data.coins = Math.Max(0, data.coins + amount);
            Save();
        }

        public void GrantForTesting(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || Owns(itemId)) return;
            data.ownedItems.Add(itemId);
            Save();
        }
#endif

        // Null when there is nothing to claim under this id.
        private ClaimResult Give(ClaimKind kind, string claimId)
        {
            switch (kind)
            {
                case ClaimKind.Quest:
                    QuestState state = data.quests.Find(q => q.claimId == claimId);
                    QuestDefinition quest = state != null ? QuestRules.Find(settings, state.id) : null;
                    if (quest == null || state.progress < quest.goal) return null;
                    data.quests.Remove(state);
                    return new ClaimResult { coins = settings.questCoins };

                case ClaimKind.WeeklyGift:
                    return data.waitingGifts.Remove(claimId) ? new ClaimResult { coins = settings.weeklyGiftCoins } : null;

                case ClaimKind.Chest:
                    if (claimId != ChestClaimId) return null;
                    data.chestsWaiting--;
                    data.chestsOpened++;
                    return OpenChest();

                case ClaimKind.WelcomeGift:
                    if (claimId != WelcomeClaimId) return null;
                    data.welcomeClaimed = true;
                    return new ClaimResult { coins = settings.welcomeGiftCoins, itemId = settings.welcomeGiftItemId };

                default:
                    return null;
            }
        }

        private void CountPaidMatch()
        {
            data.paidMatches++;

            data.chestProgress++;
            if (data.chestProgress >= Math.Max(1, settings.matchesPerChest))
            {
                data.chestProgress = 0;
                data.chestsWaiting++;
            }

            if (data.weekDays.Contains(UtcDay.Today)) return;
            data.weekDays.Add(UtcDay.Today);
            if (data.weekDays.Count == settings.weeklyGiftDays)
            {
                data.claimSerial++;
                data.waitingGifts.Add($"week#{data.claimSerial}");
            }
        }

        private ClaimResult OpenChest()
        {
            switch (ChestRules.Pick(UnityEngine.Random.Range(0, ChestRules.TotalChance(settings)), settings))
            {
                case ChestContent.SmallCoins: return new ClaimResult { coins = settings.chestSmallCoins };
                case ChestContent.BigCoins: return new ClaimResult { coins = settings.chestBigCoins };
            }

            var missing = new List<CosmeticItem>();
            if (catalog != null)
            {
                foreach (CosmeticItem item in catalog.items)
                {
                    if (item != null && item.priceType == CosmeticPriceType.Coins && item.rarity == CosmeticRarity.Common
                        && !Owns(item.id)) missing.Add(item);
                }
            }
            if (missing.Count == 0) return new ClaimResult { coins = settings.chestNoItemCoins };
            return new ClaimResult { itemId = missing[UnityEngine.Random.Range(0, missing.Count)].id };
        }

        private void Save()
        {
            PlayerPrefs.SetString(saveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        private static SaveData Load(string key)
        {
            string json = PlayerPrefs.GetString(key, string.Empty);
            if (string.IsNullOrEmpty(json)) return new SaveData();
            try
            {
                return JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("[LocalBackend] The saved coins could not be read. Starting from 0.");
                return new SaveData();
            }
        }
    }
}
