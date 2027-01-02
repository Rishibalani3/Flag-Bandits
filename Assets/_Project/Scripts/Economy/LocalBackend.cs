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

        [Serializable]
        private class PaidMatch
        {
            public string id;
            public MatchReward reward;
        }

        [Serializable]
        private class SaveData
        {
            public int coins;
            public int day;
            public int matchCoinsToday;
            public List<PaidMatch> recentMatches = new List<PaidMatch>();
        }

        private readonly EconomySettings settings;
        private readonly SaveData data;

        public int Coins => data.coins;

        public LocalBackend(EconomySettings settings)
        {
            this.settings = settings;
            data = Load();
        }

        public void ReportMatch(MatchReport report, Action<MatchReward> onDone)
        {
            PaidMatch known = data.recentMatches.Find(m => m.id == report.MatchId);
            if (known != null)
            {
                onDone?.Invoke(known.reward);
                return;
            }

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
            Save();
            onDone?.Invoke(reward);
        }

        private void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        private static SaveData Load()
        {
            string json = PlayerPrefs.GetString(SaveKey, string.Empty);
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
