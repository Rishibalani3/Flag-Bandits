using System;

namespace FlagBandits.Economy
{
    /// <summary>Works out the coins of a match. Pure rules: nothing is saved or shown here.</summary>
    public static class MatchCoinRules
    {
        /// <summary>True when enough of the blocks the player was present for had some input.</summary>
        public static bool WasActive(float seconds, int activeBlocks, MatchCoinSettings settings)
        {
            int blocks = (int)Math.Ceiling(seconds / Math.Max(1f, settings.activityBlockSeconds));
            return activeBlocks >= blocks * settings.minActiveShare;
        }

        public static MatchReward Calculate(MatchReport report, MatchCoinSettings settings, int paidToday)
        {
            var reward = new MatchReward { result = report.Result };
            if (report.Seconds < settings.minSeconds)
            {
                reward.outcome = CoinOutcome.JoinedTooLate;
                return reward;
            }
            if (!report.WasActive)
            {
                reward.outcome = CoinOutcome.WasAway;
                return reward;
            }

            int leftToday = settings.dailyCap - paidToday;
            if (leftToday <= 0)
            {
                reward.outcome = CoinOutcome.DailyCapReached;
                return reward;
            }

            int flags = report.Captures * settings.capture
                + report.FlagsTaken * settings.flagTaken
                + report.CarrierKills * settings.carrierStop;

            reward.outcome = CoinOutcome.Paid;
            reward.finishCoins = settings.finish;
            reward.resultCoins = GetResultCoins(report.Result, settings);
            reward.flagCoins = Math.Min(flags, settings.maxFlagCoins);
            reward.paid = Math.Min(reward.finishCoins + reward.resultCoins + reward.flagCoins, leftToday);
            return reward;
        }

        private static int GetResultCoins(MatchResult result, MatchCoinSettings settings)
        {
            switch (result)
            {
                case MatchResult.Win: return settings.win;
                case MatchResult.Draw: return settings.draw;
                default: return 0;
            }
        }
    }
}
