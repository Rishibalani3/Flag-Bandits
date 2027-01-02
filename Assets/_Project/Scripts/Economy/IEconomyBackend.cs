using System;
using System.Collections.Generic;

namespace FlagBandits.Economy
{
    /// <summary>
    /// Keeps the player's coins, items, quests, weekly gift and chest. LocalBackend saves on the device for
    /// development; the server version comes in build step 7. Answers come back through a callback because a
    /// server needs time. The game only ever says what happened, never how many coins it wants.
    /// </summary>
    public interface IEconomyBackend
    {
        int Coins { get; }
        bool Owns(string itemId);

        IReadOnlyList<QuestState> Quests { get; }

        /// <summary>Days of this week with a paying match, up to the number the weekly gift needs.</summary>
        int WeekDays { get; }

        /// <summary>Null when no weekly gift waits.</summary>
        string WeeklyGiftClaimId { get; }

        /// <summary>Paying matches towards the next chest.</summary>
        int ChestProgress { get; }
        int ChestsWaiting { get; }

        /// <summary>Null when no chest waits.</summary>
        string ChestClaimId { get; }

        /// <summary>Null before the first paying match and after the gift was given.</summary>
        string WelcomeClaimId { get; }

        /// <summary>Hands out new quests and starts a new week when the day changed. True when something changed.</summary>
        bool Refresh();

        /// <summary>Pays a finished match. The same MatchId again gives the first answer and pays nothing.</summary>
        void ReportMatch(MatchReport report, Action<MatchReward> onDone);

        void BuyWithCoins(string itemId, Action<PurchaseResult> onDone);

        /// <summary>The same claim id again gives the first answer and pays nothing.</summary>
        void Claim(ClaimKind kind, string claimId, Action<ClaimResult> onDone);
    }
}
