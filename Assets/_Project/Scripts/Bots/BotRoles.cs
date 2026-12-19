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
            int botsBefore = 0;
            foreach (var p in NetworkPlayer.ActivePlayers)
            {
                if (!IsOnTeam(p, team)) continue;
                if (p.IsBot && p.TryGetComponent(out NetworkBot other) && other.BotIndex < bot.BotIndex) botsBefore++;
            }

            int defenders = Mathf.FloorToInt(GetTeamSize(team) * settings.defenderShare);
            return botsBefore < defenders ? BotRole.Defender : BotRole.Attacker;
        }

        /// <summary>Players on the team, humans and bots, dead or alive.</summary>
        public static int GetTeamSize(Team team)
        {
            int size = 0;
            foreach (var p in NetworkPlayer.ActivePlayers)
            {
                if (IsOnTeam(p, team)) size++;
            }
            return size;
        }

        /// <summary>True when the team is big enough for group attacks, escorts and easier carrier escapes.</summary>
        public static bool HasTeamwork(Team team, BotSettings settings)
        {
            return GetTeamSize(team) >= settings.teamworkMinTeamSize;
        }

        /// <summary>
        /// True when enough attackers are within maxDistance of the enemy flag to go in together.
        /// Humans who are that far forward count too, but bots never wait for a human.
        /// </summary>
        public static bool IsAttackGroupReady(Team team, Vector3 enemyFlag, float maxDistance, BotSettings settings)
        {
            int attackers = 0;
            int arrived = 0;
            foreach (var p in NetworkPlayer.ActivePlayers)
            {
                if (!IsOnTeam(p, team)) continue;
                if (p.IsBot)
                {
                    if (!p.TryGetComponent(out NetworkBot bot) || bot.Role != BotRole.Attacker) continue;
                    attackers++;
                }
                if (!p.IsDead && Vector3.Distance(p.transform.position, enemyFlag) <= maxDistance) arrived++;
            }
            return arrived >= Mathf.Min(settings.attackGroupSize, attackers);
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
