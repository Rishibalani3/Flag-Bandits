using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>Pure timetable math: which breach is coming or running at a given map time. The first one is number 0.</summary>
    public static class WormSchedule
    {
        /// <summary>
        /// True from the start of a breach's warning until afterSeconds after it. secondsUntil counts down to the
        /// breach and is negative once the worm is out.
        /// </summary>
        public static bool TryGetBreach(WormSettings s, float time, float afterSeconds, out int breach, out float secondsUntil)
        {
            breach = Mathf.FloorToInt((time - s.firstBreach + s.warningSeconds) / s.interval);
            secondsUntil = s.firstBreach + breach * s.interval - time;
            return breach >= 0 && secondsUntil >= -afterSeconds;
        }
    }
}
