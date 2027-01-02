using UnityEngine;
using FlagBandits.Gameplay;
using FlagBandits.Network;
using FlagBandits.Vehicles;

namespace FlagBandits.Bots
{
    /// <summary>
    /// Lets a bot ride as the gunner while a human teammate drives: finds the seat, gets in, and gets out for flag
    /// business or when the ride is going nowhere. Runs only on the client that owns the bot.
    /// </summary>
    [RequireComponent(typeof(NetworkPlayer))]
    public class BotPassenger : MonoBehaviour
    {
        private const float RequestInterval = 0.4f;

        private NetworkPlayer self;
        private NetworkBuggy wanted;
        private NetworkBuggy current;
        private float nextRequestTime;
        private float noRideUntil;
        private bool mayReturnWithFlag; // it only got out for flag business
        private float movedTime;
        private float drivenTime;

        private void Awake()
        {
            self = GetComponent<NetworkPlayer>();
        }

        /// <summary>It just got out next to a flag, so it deals with that one before chasing its own across the map.</summary>
        public bool HasFlagBusinessHere => mayReturnWithFlag && Time.time < noRideUntil;

        public void Clear()
        {
            wanted = null;
            current = null;
            noRideUntil = 0f;
            mayReturnWithFlag = false;
        }

        // ---- On foot ----

        /// <summary>
        /// True when the bot should go and take a gunner's seat nearby instead of walking to its objective. Asks for
        /// the seat as soon as the buggy is in reach.
        /// </summary>
        public bool TryGetSeatGoal(Vector3 objective, bool isCarrying, BotSettings settings, out Vector3 position)
        {
            position = default;
            current = null;
            bool isNearObjective = GetFlatDistance(transform.position, objective) <= settings.rideLeaveDistance;
            bool isWaiting = Time.time < noRideUntil && !(isCarrying && mayReturnWithFlag);
            if (isNearObjective || isWaiting)
            {
                wanted = null;
                return false;
            }

            if (!IsWorthTaking(wanted, settings)) wanted = FindRide(settings);
            if (wanted == null) return false;

            position = wanted.transform.position;
            if (wanted.GetDistance(transform.position) <= wanted.Settings.enterRadius && Time.time >= nextRequestTime)
            {
                nextRequestTime = Time.time + RequestInterval;
                wanted.RPC_RequestSeat(self.Object.Id);
            }
            return true;
        }

        private NetworkBuggy FindRide(BotSettings settings)
        {
            NetworkBuggy best = null;
            float bestDistance = float.MaxValue;
            var buggies = NetworkBuggy.ActiveBuggies;
            for (int i = 0; i < buggies.Count; i++)
            {
                NetworkBuggy buggy = buggies[i];
                if (!IsWorthTaking(buggy, settings) || IsClaimedByTeammate(buggy)) continue;
                float distance = buggy.GetDistance(transform.position);
                if (distance >= bestDistance) continue;
                best = buggy;
                bestDistance = distance;
            }
            return best;
        }

        private bool IsWorthTaking(NetworkBuggy buggy, BotSettings settings)
        {
            return buggy != null && buggy.Object != null && buggy.Object.IsValid
                && buggy.HasSeatFor(self, out _)
                && Mathf.Abs(buggy.Speed) <= settings.rideBoardSpeed
                && buggy.GetDistance(transform.position) <= settings.rideSearchRadius;
        }

        private bool IsClaimedByTeammate(NetworkBuggy buggy)
        {
            foreach (var p in NetworkPlayer.ActivePlayers)
            {
                if (p == null || p == self || !p.IsBot || p.IsDead || p.PlayerTeam != self.PlayerTeam) continue;
                if (p.TryGetComponent(out BotPassenger other) && other.wanted == buggy) return true;
            }
            return false;
        }

        // ---- In the buggy ----

        /// <summary>Gets out when it is time to. Call it while the bot sits in this buggy.</summary>
        public void TickRide(NetworkBuggy ride, bool isCarrying, BotSettings settings)
        {
            wanted = null;
            if (ride != current)
            {
                current = ride;
                movedTime = drivenTime = Time.time;
            }
            if (ride.DriverId.IsValid) drivenTime = Time.time;
            if (Mathf.Abs(ride.Speed) > settings.rideStandingSpeed) movedTime = Time.time;
            if (Mathf.Abs(ride.Speed) > settings.rideLeaveSpeed || Time.time < nextRequestTime) return;

            bool isGoingNowhere = Time.time - drivenTime > settings.rideDriverlessSeconds || Time.time - movedTime > settings.rideStandingSeconds;
            if (!isGoingNowhere && !IsAtFlagBusiness(isCarrying, settings)) return;

            nextRequestTime = Time.time + RequestInterval;
            noRideUntil = Time.time + settings.rideAgainSeconds;
            mayReturnWithFlag = !isGoingNowhere;
            ride.RPC_LeaveSeat(self.Object.Id);
        }

        private bool IsAtFlagBusiness(bool isCarrying, BotSettings settings)
        {
            NetworkFlag ownFlag = NetworkFlag.FindFlag(self.PlayerTeam);
            NetworkFlag enemyFlag = NetworkFlag.FindFlag(self.PlayerTeam == Team.TeamA ? Team.TeamB : Team.TeamA);
            if (ownFlag == null || enemyFlag == null) return false;

            if (isCarrying) return IsClose(ownFlag.BasePosition, settings);
            if (enemyFlag.State != FlagState.Carried && IsClose(enemyFlag.WorldAnchorPosition, settings)) return true;
            return ownFlag.State == FlagState.Dropped && IsClose(ownFlag.WorldAnchorPosition, settings);
        }

        private bool IsClose(Vector3 point, BotSettings settings) => GetFlatDistance(transform.position, point) <= settings.rideLeaveDistance;

        private static float GetFlatDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }
}
