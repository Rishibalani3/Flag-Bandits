using UnityEngine;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.Bots
{
    /// <summary>
    /// Picks where a bot should go from the current flag states. Decides only; BotMotor moves.
    /// </summary>
    public class BotBrain : MonoBehaviour
    {
        /// <summary>Returns false when the bot has nothing to do and should stand still.</summary>
        public bool TryChooseGoal(NetworkPlayer self, BotSettings settings, out Vector3 goal)
        {
            goal = self.transform.position;

            Team enemyTeam = self.PlayerTeam == Team.TeamA ? Team.TeamB : Team.TeamA;
            NetworkFlag ownFlag = NetworkFlag.FindFlag(self.PlayerTeam);
            NetworkFlag enemyFlag = NetworkFlag.FindFlag(enemyTeam);
            if (ownFlag == null || enemyFlag == null) return false;

            // 1. Carrying: run it home.
            if (NetworkFlag.IsPlayerCarryingAnyFlag(self))
            {
                goal = ownFlag.BasePosition;
                return true;
            }

            // 2. Our flag is away: touch it to return it, or chase whoever has it.
            if (ownFlag.State != FlagState.AtBase)
            {
                goal = GetFlagPosition(ownFlag);
                return true;
            }

            // 3. A teammate has the enemy flag: escort them.
            if (enemyFlag.State == FlagState.Carried)
            {
                goal = GetFlagPosition(enemyFlag);
                return (goal - self.transform.position).sqrMagnitude > settings.escortDistance * settings.escortDistance;
            }

            // 4. Go and take the enemy flag (at their base or dropped).
            goal = GetFlagPosition(enemyFlag);
            return true;
        }

        private static Vector3 GetFlagPosition(NetworkFlag flag)
        {
            if (flag.State == FlagState.Carried && NetworkPlayer.TryGetPlayer(flag.CarrierId, out var carrier))
            {
                return carrier.transform.position;
            }
            return flag.WorldAnchorPosition;
        }
    }
}
