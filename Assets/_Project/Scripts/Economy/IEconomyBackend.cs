using System;

namespace FlagBandits.Economy
{
    /// <summary>
    /// Keeps the player's coins. LocalBackend saves on the device for development; the server version
    /// comes in build step 7. Answers come back through a callback because a server needs time.
    /// </summary>
    public interface IEconomyBackend
    {
        int Coins { get; }

        /// <summary>Pays a finished match. The same MatchId again gives the first answer and pays nothing.</summary>
        void ReportMatch(MatchReport report, Action<MatchReward> onDone);
    }
}
