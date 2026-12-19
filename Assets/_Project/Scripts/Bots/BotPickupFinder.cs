using UnityEngine;
using UnityEngine.AI;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.Bots
{
    /// <summary>
    /// Finds a rifle or shotgun worth a detour, and sticks with it until it is taken.
    /// Teammate bots never head for the same pickup.
    /// </summary>
    public class BotPickupFinder : MonoBehaviour
    {
        private NetworkPickup target;
        private float nextSearchTime;
        private NavMeshPath path;

        private void Awake()
        {
            path = new NavMeshPath();
        }

        public void Clear()
        {
            target = null;
        }

        /// <summary>
        /// True when a pickup adds at most maxDetour meters of walking to the trip to the objective.
        /// </summary>
        public bool TryGetDetour(NetworkPlayer self, BotLoadout loadout, Vector3 objective, float maxDetour, BotSettings settings, out Vector3 position)
        {
            position = default;
            if (!loadout.NeedsWeapon(settings))
            {
                target = null;
                return false;
            }

            if (!IsAvailable(target)) target = null;
            if (target == null && Time.time >= nextSearchTime)
            {
                nextSearchTime = Time.time + settings.pickupSearchInterval;
                target = FindBest(self, objective, maxDetour, settings.navSampleRadius);
            }

            if (target == null) return false;
            position = target.AnchorPosition;
            return true;
        }

        private NetworkPickup FindBest(NetworkPlayer self, Vector3 objective, float maxDetour, float sampleRadius)
        {
            Vector3 start = self.transform.position;
            if (!TryGetPathLength(start, objective, sampleRadius, out float direct)) return null;

            NetworkPickup best = null;
            float bestDetour = maxDetour;
            foreach (var pickup in NetworkPickup.ActivePickups)
            {
                if (!IsAvailable(pickup) || IsClaimedByTeammate(self, pickup)) continue;

                // Straight lines are never longer than paths, so this skips far pickups cheaply.
                Vector3 anchor = pickup.AnchorPosition;
                float shortest = Vector3.Distance(start, anchor) + Vector3.Distance(anchor, objective) - 2f * sampleRadius;
                if (shortest - direct > bestDetour) continue;

                if (!TryGetPathLength(start, anchor, sampleRadius, out float toPickup)) continue;
                if (!TryGetPathLength(anchor, objective, sampleRadius, out float toObjective)) continue;

                float detour = toPickup + toObjective - direct;
                if (detour > bestDetour) continue;
                bestDetour = detour;
                best = pickup;
            }
            return best;
        }

        /// <summary>True for a rifle or shotgun that is on its pad right now.</summary>
        public static bool IsAvailable(NetworkPickup pickup)
        {
            return pickup != null
                && pickup.Object != null
                && pickup.Object.IsValid
                && pickup.IsAvailable
                && BotLoadout.IsUsable(pickup.Kind);
        }

        private static bool IsClaimedByTeammate(NetworkPlayer self, NetworkPickup pickup)
        {
            foreach (var p in NetworkPlayer.ActivePlayers)
            {
                if (p == null || p == self || !p.IsBot || p.Object == null || !p.Object.IsValid) continue;
                if (p.PlayerTeam != self.PlayerTeam || p.IsDead) continue;
                if (p.TryGetComponent(out BotPickupFinder other) && other.target == pickup) return true;
            }
            return false;
        }

        private bool TryGetPathLength(Vector3 from, Vector3 to, float sampleRadius, out float length)
        {
            length = 0f;
            if (!NavMesh.SamplePosition(from, out NavMeshHit start, sampleRadius, NavMesh.AllAreas)) return false;
            if (!NavMesh.SamplePosition(to, out NavMeshHit end, sampleRadius, NavMesh.AllAreas)) return false;
            if (!NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path)) return false;
            if (path.status != NavMeshPathStatus.PathComplete) return false;

            Vector3[] corners = path.corners;
            for (int i = 1; i < corners.Length; i++) length += Vector3.Distance(corners[i - 1], corners[i]);
            return true;
        }
    }
}
