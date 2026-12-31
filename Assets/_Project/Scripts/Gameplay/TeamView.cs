using System;
using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Local-only colour perspective: the viewer's own team is always shown as Blue and the enemy as Red.
    /// Game logic, scores and networking keep using the real Team; only visuals go through this class.
    /// </summary>
    public static class TeamView
    {
        public static Team LocalTeam { get; private set; } = Team.None;

        /// <summary>True when this client plays on TeamB, so the two teams swap sides visually.</summary>
        public static bool IsSwapped => LocalTeam == Team.TeamB;

        /// <summary>Raised when the local team changes. Anything that caches a team colour must refresh.</summary>
        public static event Action OnChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            LocalTeam = Team.None;
            OnChanged = null;
        }

        public static void SetLocalTeam(Team team)
        {
            if (LocalTeam == team) return;
            LocalTeam = team;
            OnChanged?.Invoke();
        }

        /// <summary>
        /// Real team to display team (TeamA = blue / left side, TeamB = red / right side).
        /// The mapping is its own inverse, so it also turns a display side back into the real team.
        /// </summary>
        public static Team ToDisplay(Team team)
        {
            if (!IsSwapped) return team;
            if (team == Team.TeamA) return Team.TeamB;
            if (team == Team.TeamB) return Team.TeamA;
            return team;
        }
    }
}
