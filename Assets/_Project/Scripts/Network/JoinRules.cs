using FlagBandits.Gameplay;

namespace FlagBandits.Network
{
    /// <summary>Rules for people who join while a match runs. Pure logic: nothing is synced or shown here.</summary>
    public static class JoinRules
    {
        /// <summary>The smaller team. With equal teams the one that is behind, then Team A.</summary>
        public static Team PickTeam(int humansA, int humansB, int capturesA, int capturesB)
        {
            if (humansA != humansB) return humansA < humansB ? Team.TeamA : Team.TeamB;
            return capturesB < capturesA ? Team.TeamB : Team.TeamA;
        }

        /// <summary>
        /// May new people enter a Quick Play room? Closed for the last seconds of a match, because nobody wants to
        /// lose a match they saw for 20 seconds. Open again on the results screen, where the next one starts for everyone.
        /// </summary>
        public static bool IsQuickPlayOpen(bool matchStarted, bool isOnResults, float secondsLeft, RoomSettings settings)
        {
            if (!matchStarted) return true;
            if (!settings.joinRunningMatches) return false;
            return isOnResults || secondsLeft > settings.joinClosesBeforeEndSeconds;
        }

        /// <summary>
        /// Does a finished match count in the profile? Always for people who were there from the start. Others need
        /// as much time as for coins, so a short look at a lost match is not a defeat.
        /// </summary>
        public static bool CountsInProfile(float arrivedAfterSeconds, float playedSeconds, float graceSeconds, float minSeconds)
        {
            return arrivedAfterSeconds <= graceSeconds || playedSeconds >= minSeconds;
        }
    }
}
