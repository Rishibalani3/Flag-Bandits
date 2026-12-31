using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Lifetime totals of the player on this device, shown under Profile and used to ease new players in.
    /// Kept in PlayerPrefs until the game has accounts.
    /// </summary>
    public static class MatchHistory
    {
        private const string MatchesKey = "FB_CompletedMatches";
        private const string WinsKey = "FB_TotalWins";
        private const string KillsKey = "FB_TotalKills";
        private const string DeathsKey = "FB_TotalDeaths";
        private const string FlagsTakenKey = "FB_TotalFlagsTaken";
        private const string CapturesKey = "FB_TotalCaptures";
        private const string BestScoreKey = "FB_BestScore";

        public static int CompletedMatches => PlayerPrefs.GetInt(MatchesKey, 0);
        public static int Wins => PlayerPrefs.GetInt(WinsKey, 0);
        public static int Kills => PlayerPrefs.GetInt(KillsKey, 0);
        public static int Deaths => PlayerPrefs.GetInt(DeathsKey, 0);
        public static int FlagsTaken => PlayerPrefs.GetInt(FlagsTakenKey, 0);
        public static int Captures => PlayerPrefs.GetInt(CapturesKey, 0);
        public static int BestScore => PlayerPrefs.GetInt(BestScoreKey, 0);

        public static void RecordMatch(PlayerStats stats, bool won)
        {
            Add(MatchesKey, 1);
            if (won) Add(WinsKey, 1);
            Add(KillsKey, stats.Kills);
            Add(DeathsKey, stats.Deaths);
            Add(FlagsTakenKey, stats.FlagsTaken);
            Add(CapturesKey, stats.Captures);
            PlayerPrefs.SetInt(BestScoreKey, Mathf.Max(BestScore, stats.Score));
            PlayerPrefs.Save();
        }

        private static void Add(string key, int amount)
        {
            PlayerPrefs.SetInt(key, PlayerPrefs.GetInt(key, 0) + amount);
        }
    }
}
