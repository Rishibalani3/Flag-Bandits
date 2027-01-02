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

        /// <summary>Teammate with the flag to stay close to, or null when not escorting.</summary>
        public NetworkPlayer EscortedCarrier;
    }

    /// <summary>
    /// Picks where a bot should go from its role, the flag states, and nearby weapon pickups.
    /// Decides only; BotMotor moves.
    /// </summary>
    [RequireComponent(typeof(BotPickupFinder))]
    [RequireComponent(typeof(BotPassenger))]
    public class BotBrain : MonoBehaviour
    {
        private BotPickupFinder pickupFinder;
        private BotPassenger passenger;
        private Vector3 guardPoint;
        private Vector3 guardWatchDirection;
        private float nextGuardMoveTime;
        private bool isRallying;
        private bool hasRallied;
        private Vector3 rallyPoint;
        private float rallyEndTime;

        private void Awake()
        {
            pickupFinder = GetComponent<BotPickupFinder>();
            passenger = GetComponent<BotPassenger>();
        }

        public void ResetPlans()
        {
            pickupFinder.Clear();
            passenger.Clear();
            nextGuardMoveTime = 0f;
            ResetRally();
        }

        private void ResetRally()
        {
            isRallying = false;
            hasRallied = false;
        }

        /// <summary>Returns false when the bot has nothing to do and should stand still.</summary>
        public bool TryChooseGoal(NetworkPlayer self, BotRole role, BotLoadout loadout, BotSettings settings, out BotGoal goal)
        {
            goal = new BotGoal { Position = self.transform.position };

            Team enemyTeam = self.PlayerTeam == Team.TeamA ? Team.TeamB : Team.TeamA;
            NetworkFlag ownFlag = NetworkFlag.FindFlag(self.PlayerTeam);
            NetworkFlag enemyFlag = NetworkFlag.FindFlag(enemyTeam);
            if (ownFlag == null || enemyFlag == null) return false;
            if (enemyFlag.State != FlagState.AtBase) ResetRally();

            // 1. Carrying: run it home.
            if (NetworkFlag.IsPlayerCarryingAnyFlag(self))
            {
                SetUrgent(ref goal, passenger.TryGetSeatGoal(ownFlag.BasePosition, true, settings, out Vector3 seat) ? seat : ownFlag.BasePosition);
                return true;
            }

            // 2. A human teammate waits in a buggy nearby: be their gunner, unless the job is right here.
            bool takesNearFlag = passenger.HasFlagBusinessHere && IsNearer(self, enemyFlag, ownFlag) && enemyFlag.State != FlagState.Carried;
            bool mustRecover = ownFlag.State != FlagState.AtBase && !takesNearFlag && ShouldRecoverFlag(self, role, ownFlag, enemyFlag, settings);
            if (role == BotRole.Attacker)
            {
                Vector3 destination = mustRecover ? GetFlagPosition(ownFlag)
                    : enemyFlag.State == FlagState.Carried ? ownFlag.BasePosition
                    : GetFlagPosition(enemyFlag);
                if (passenger.TryGetSeatGoal(destination, false, settings, out Vector3 gunnerSeat))
                {
                    SetUrgent(ref goal, gunnerSeat);
                    return true;
                }
            }

            // 3. Our flag is away: touch it to return it, or chase whoever has it.
            if (mustRecover)
            {
                SetUrgent(ref goal, GetFlagPosition(ownFlag));
                return true;
            }

            // 4. Defenders stay home, meeting any enemy who comes close to the flag.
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

            // 5. A teammate has the enemy flag: escort them.
            if (enemyFlag.State == FlagState.Carried)
            {
                SetUrgent(ref goal, GetFlagPosition(enemyFlag));
                if (BotRoles.HasTeamwork(self.PlayerTeam, settings)
                    && NetworkPlayer.TryGetPlayer(enemyFlag.CarrierId, out var carrier))
                {
                    goal.EscortedCarrier = carrier;
                }
                return (goal.Position - self.transform.position).sqrMagnitude > settings.escortDistance * settings.escortDistance;
            }

            // 6. Go and take the enemy flag (at their base or dropped), grabbing a gun if it is on the way.
            Vector3 flagPosition = GetFlagPosition(enemyFlag);
            if (enemyFlag.State == FlagState.AtBase
                && pickupFinder.TryGetDetour(self, loadout, flagPosition, settings.attackerMaxDetour, settings, out Vector3 pickup))
            {
                goal.Position = pickup;
                return true;
            }

            // 7. Wait for the other attackers before entering the enemy base.
            if (enemyFlag.State == FlagState.AtBase && ShouldWaitForGroup(self, flagPosition, ownFlag.BasePosition, settings))
            {
                goal.Position = rallyPoint;
                goal.WatchDirection = flagPosition - self.transform.position;
                return true;
            }

            SetUrgent(ref goal, flagPosition);
            return true;
        }

        // Waits once per attack: after going in, a bot does not stop again until it dies or the flag moves.
        private bool ShouldWaitForGroup(NetworkPlayer self, Vector3 enemyFlag, Vector3 ownBase, BotSettings settings)
        {
            if (hasRallied || !BotRoles.HasTeamwork(self.PlayerTeam, settings)) return false;

            // Long maps: wait just outside the own base. The normal distance could be past the middle, under mortar fire.
            float fromHome = Vector3.Distance(ownBase, enemyFlag) - settings.rallyFromHome;
            bool isLongMap = fromHome > settings.rallyDistance + settings.rallySlack;
            float rallyDistance = isLongMap ? fromHome : settings.rallyDistance;
            if (!isRallying)
            {
                float distance = Vector3.Distance(self.transform.position, enemyFlag);
                if (distance > rallyDistance) return false;
                // Already far ahead on a long map, for example after a buggy ride: don't stop in the open.
                if (isLongMap && distance < rallyDistance - settings.rallySlack)
                {
                    hasRallied = true;
                    return false;
                }
                isRallying = true;
                rallyPoint = self.transform.position;
                rallyEndTime = Time.time + settings.rallyMaxSeconds;
            }

            float arrivedDistance = rallyDistance + settings.rallySlack;
            if (Time.time < rallyEndTime && !BotRoles.IsAttackGroupReady(self.PlayerTeam, enemyFlag, arrivedDistance, settings)) return true;

            isRallying = false;
            hasRallied = true;
            return false;
        }

        // Flag business comes first, so leave any claimed pickup to teammates.
        private void SetUrgent(ref BotGoal goal, Vector3 position)
        {
            pickupFinder.Clear();
            goal.Position = position;
            goal.IsUrgent = true;
        }

        // Defenders always chase. Attackers help when nobody else will or when our flag is the nearer
        // of the two. Small teams also drop everything once they need our flag back to score; bigger
        // teams leave that to the defenders, so the carrier keeps its escort.
        private static bool ShouldRecoverFlag(NetworkPlayer self, BotRole role, NetworkFlag ownFlag, NetworkFlag enemyFlag, BotSettings settings)
        {
            if (role == BotRole.Defender) return true;
            if (enemyFlag.State == FlagState.Carried && !BotRoles.HasTeamwork(self.PlayerTeam, settings)) return true;
            return !BotRoles.HasLivingDefender(self.PlayerTeam) || IsNearer(self, ownFlag, enemyFlag);
        }

        private static bool IsNearer(NetworkPlayer self, NetworkFlag flag, NetworkFlag other)
        {
            Vector3 position = self.transform.position;
            return (GetFlagPosition(flag) - position).sqrMagnitude < (GetFlagPosition(other) - position).sqrMagnitude;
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
