using UnityEngine;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.Bots
{
    public enum BotRole
    {
        Attacker = 0,
        Defender = 1
    }

    /// <summary>
    /// Decides which bots defend. Worked out from the current team list instead of stored, so roles
    /// stay correct when players join or leave and when another client becomes Master Client.
    /// </summary>
    public static class BotRoles
    {
        /// <summary>The bots with the lowest BotIndex on each team defend; the rest attack.</summary>
        public static BotRole GetRole(NetworkBot bot, Team team, BotSettings settings)
        {
            int teamSize = 0;
            int botsBefore = 0;
            foreach (var p in NetworkPlayer.ActivePlayers)
            {
                if (!IsOnTeam(p, team)) continue;
                teamSize++;
                if (p.IsBot && p.TryGetComponent(out NetworkBot other) && other.BotIndex < bot.BotIndex) botsBefore++;
            }

            int defenders = Mathf.FloorToInt(teamSize * settings.defenderShare);
            return botsBefore < defenders ? BotRole.Defender : BotRole.Attacker;
        }

        public static bool HasLivingDefender(Team team)
        {
            foreach (var p in NetworkPlayer.ActivePlayers)
            {
                if (!IsOnTeam(p, team) || !p.IsBot || p.IsDead) continue;
                if (p.TryGetComponent(out NetworkBot bot) && bot.Role == BotRole.Defender) return true;
            }
            return false;
        }

        private static bool IsOnTeam(NetworkPlayer p, Team team)
        {
            return p != null && p.Object != null && p.Object.IsValid && p.PlayerTeam == team;
        }
    }
}
