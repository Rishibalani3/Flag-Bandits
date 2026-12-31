using Fusion;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Seconds since the current round started, the same on every client. Map events such as the train are
    /// worked out from this, so nothing about them is sent over the network.
    /// </summary>
    public static class MapClock
    {
        /// <summary>True while a round is being played (not on the results screen).</summary>
        public static bool IsRoundLive => TryGetMatch(out var match) && match.State == MatchState.Playing;

        /// <summary>Time of the current network tick. Use it for rules and hits.</summary>
        public static bool TryGetTickTime(out float seconds)
        {
            seconds = 0f;
            if (!TryGetMatch(out var match)) return false;
            seconds = (match.Runner.Tick - match.RoundStartTick) * match.Runner.DeltaTime;
            return true;
        }

        /// <summary>Smooth time between ticks, matching how the local player is drawn. Use it for visuals.</summary>
        public static bool TryGetRenderTime(out float seconds)
        {
            seconds = 0f;
            if (!TryGetMatch(out var match)) return false;
            seconds = (float)(match.Runner.LocalRenderTime - (double)match.RoundStartTick * match.Runner.DeltaTime);
            return true;
        }

        private static bool TryGetMatch(out NetworkMatchManager match)
        {
            match = NetworkMatchManager.Instance;
            return match != null
                && match.Object != null
                && match.Object.IsValid
                && match.Runner != null
                && match.Runner.IsRunning
                && match.RoundStartTick > 0;
        }
    }
}
