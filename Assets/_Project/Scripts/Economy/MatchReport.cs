using System;

namespace FlagBandits.Economy
{
    public enum MatchResult
    {
        Loss = 0,
        Draw = 1,
        Win = 2
    }

    /// <summary>
    /// What happened in a finished match. It never holds an amount of coins: the backend works that out.
    /// </summary>
    public struct MatchReport
    {
        /// <summary>Unique per player and round. Sending the same report twice pays once.</summary>
        public string MatchId;
        public float Seconds;
        public bool WasActive;
        public MatchResult Result;
        public bool IsPrivateRoom;
        public int Kills;
        public int CarrierKills;
        public int FlagsTaken;
        public int Captures;
    }

    public enum CoinOutcome
    {
        Paid = 0,
        JoinedTooLate = 1,
        WasAway = 2,
        DailyCapReached = 3
    }

    /// <summary>The coins of one match, split up for the results screen. Saved, so keep the field names.</summary>
    [Serializable]
    public class MatchReward
    {
        public CoinOutcome outcome;
        public MatchResult result;
        public int finishCoins;
        public int resultCoins;
        public int flagCoins;

        /// <summary>What was really added. Less than the sum of the parts when the daily cap was hit.</summary>
        public int paid;

        public bool WasCapped => outcome == CoinOutcome.Paid && paid < finishCoins + resultCoins + flagCoins;
    }
}
