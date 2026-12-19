using UnityEngine;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.Bots
{
    /// <summary>Where a bot wants to be, and how it should behave on the way.</summary>
    public struct BotGoal
    {
        public Vector3 Position;

        /// <summary>Flag business: when close to the goal, go for it instead of stopping to fight.</summary>
        public bool IsUrgent;

        /// <summary>Direction to watch while standing at the goal. Zero = keep facing the same way.</summary>
        public Vector3 WatchDirection;
    }

    /// <summary>
    /// Picks where a bot should go from its role, the flag states, and nearby weapon pickups.
    /// Decides only; BotMotor moves.
    /// </summary>
    [RequireComponent(typeof(BotPickupFinder))]
    public class BotBrain : MonoBehaviour
    {
        private BotPickupFinder pickupFinder;
        private Vector3 guardPoint;
        private Vector3 guardWatchDirection;
        private float nextGuardMoveTime;

        private void Awake()
        {
            pickupFinder = GetComponent<BotPickupFinder>();
        }

        public void ResetPlans()
        {
            pickupFinder.Clear();
            nextGuardMoveTime = 0f;
        }

        /// <summary>Returns false when the bot has nothing to do and should stand still.</summary>
        public bool TryChooseGoal(NetworkPlayer self, BotRole role, BotLoadout loadout, BotSettings settings, out BotGoal goal)
        {
            goal = new BotGoal { Position = self.transform.position };

            Team enemyTeam = self.PlayerTeam == Team.TeamA ? Team.TeamB : Team.TeamA;
            NetworkFlag ownFlag = NetworkFlag.FindFlag(self.PlayerTeam);
            NetworkFlag enemyFlag = NetworkFlag.FindFlag(enemyTeam);
            if (ownFlag == null || enemyFlag == null) return false;

            // 1. Carrying: run it home.
            if (NetworkFlag.IsPlayerCarryingAnyFlag(self))
            {
                SetUrgent(ref goal, ownFlag.BasePosition);
                return true;
            }

            // 2. Our flag is away: touch it to return it, or chase whoever has it.
            if (ownFlag.State != FlagState.AtBase && ShouldRecoverFlag(self, role, ownFlag, enemyFlag))
            {
                SetUrgent(ref goal, GetFlagPosition(ownFlag));
                return true;
            }

            // 3. Defenders stay home, meeting any enemy who comes close to the flag.
            if (role == BotRole.Defender)
            {
                if (TryFindIntruder(self, ownFlag.BasePosition, settings.guardAlertRadius, out Vector3 intruder))
                {
                    pickupFinder.Clear();
                    goal.Position = intruder;
                    return true;
                }

                UpdateGuardPoint(ownFlag.BasePosition, enemyFlag.BasePosition, settings);
                goal.Position = guardPoint;
                goal.WatchDirection = guardWatchDirection;
                if (pickupFinder.TryGetDetour(self, loadout, guardPoint, settings.defenderMaxDetour, settings, out Vector3 gun))
                {
                    goal.Position = gun;
                }
                return true;
            }

            // 4. A teammate has the enemy flag: escort them.
            if (enemyFlag.State == FlagState.Carried)
            {
                SetUrgent(ref goal, GetFlagPosition(enemyFlag));
                return (goal.Position - self.transform.position).sqrMagnitude > settings.escortDistance * settings.escortDistance;
            }

            // 5. Go and take the enemy flag (at their base or dropped), grabbing a gun if it is on the way.
            Vector3 flagPosition = GetFlagPosition(enemyFlag);
            if (enemyFlag.State == FlagState.AtBase
                && pickupFinder.TryGetDetour(self, loadout, flagPosition, settings.attackerMaxDetour, settings, out Vector3 pickup))
            {
                goal.Position = pickup;
                return true;
            }

            SetUrgent(ref goal, flagPosition);
            return true;
        }

        // Flag business comes first, so leave any claimed pickup to teammates.
        private void SetUrgent(ref BotGoal goal, Vector3 position)
        {
            pickupFinder.Clear();
            goal.Position = position;
            goal.IsUrgent = true;
        }

        // Defenders always chase. Attackers help when nobody else will, when our flag is needed back
        // to score, or when it is the nearer of the two flags.
        private static bool ShouldRecoverFlag(NetworkPlayer self, BotRole role, NetworkFlag ownFlag, NetworkFlag enemyFlag)
        {
            if (role == BotRole.Defender) return true;
            if (enemyFlag.State == FlagState.Carried) return true;
            if (!BotRoles.HasLivingDefender(self.PlayerTeam)) return true;

            Vector3 position = self.transform.position;
            return (GetFlagPosition(ownFlag) - position).sqrMagnitude < (GetFlagPosition(enemyFlag) - position).sqrMagnitude;
        }

        private static bool TryFindIntruder(NetworkPlayer self, Vector3 basePosition, float radius, out Vector3 position)
        {
            position = default;
            float best = radius * radius;
            bool found = false;
            foreach (var p in NetworkPlayer.ActivePlayers)
            {
                if (p == null || p.Object == null || !p.Object.IsValid || p.IsDead) continue;
                if (p.PlayerTeam == Team.None || p.PlayerTeam == self.PlayerTeam) continue;

                float distance = (p.transform.position - basePosition).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                position = p.transform.position;
                found = true;
            }
            return found;
        }

        // Wanders between random posts on the side of the flag that faces the enemy.
        private void UpdateGuardPoint(Vector3 basePosition, Vector3 enemyBase, BotSettings settings)
        {
            if (Time.time < nextGuardMoveTime) return;
            nextGuardMoveTime = Time.time + Random.Range(settings.guardMoveMinSeconds, settings.guardMoveMaxSeconds);

            Vector3 outward = enemyBase - basePosition;
            outward.y = 0f;
            outward.Normalize();

            Vector2 offset = Random.insideUnitCircle * settings.guardRadius;
            guardPoint = basePosition + outward * settings.guardForwardDistance + new Vector3(offset.x, 0f, offset.y);

            float halfArc = settings.guardWatchArcDegrees * 0.5f;
            guardWatchDirection = Quaternion.Euler(0f, Random.Range(-halfArc, halfArc), 0f) * outward;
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
