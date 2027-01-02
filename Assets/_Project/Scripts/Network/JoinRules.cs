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
    }
}
