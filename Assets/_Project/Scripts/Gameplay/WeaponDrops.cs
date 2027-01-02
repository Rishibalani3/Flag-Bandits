using System.Collections.Generic;
using UnityEngine;
using Fusion;
using FlagBandits.Network;
using FlagBandits.Vehicles;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Puts the rifle and shotgun of a dead player on the ground, with the ammo that was left.
    /// Only the Master Client spawns them, because it owns all pickups.
    /// </summary>
    public static class WeaponDrops
    {
        private const float GroundSearchUp = 0.5f;
        private const float GroundSearchDown = 25f;

        private static NetworkObject pickupPrefab;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            pickupPrefab = null;
        }

        /// <summary>Called by every client when the map starts, so a new Master Client can spawn drops too.</summary>
        public static void SetPrefab(NetworkObject prefab)
        {
            pickupPrefab = prefab;
        }

        public static void SpawnFromMaster(NetworkRunner runner, PickupType kind, int ammo, Vector3 deathPosition)
        {
            if (runner == null || !runner.IsSharedModeMasterClient || pickupPrefab == null || ammo <= 0) return;
            if (!TryFindGround(deathPosition, out Vector3 ground)) return;

            PickupSettings settings = pickupPrefab.GetComponent<NetworkPickup>().Settings;
            if (settings == null || !settings.dropWeaponOnDeath) return;

            runner.SpawnAsync(pickupPrefab, ground, Quaternion.identity, null, (r, obj) =>
            {
                obj.GetComponent<NetworkPickup>().InitializeDropped(r, kind, ground, ammo);
            });
        }

        /// <summary>
        /// True when enough newer guns lie around. Keeps the number of objects low on cheap phones. Every dropped gun
        /// asks for itself, because a player can drop two at once and spawning takes a moment.
        /// </summary>
        public static bool IsTooMany(NetworkPickup drop, int limit)
        {
            if (!drop.IsAvailable) return false; // just taken, disappears by itself
            int newer = 0;
            IReadOnlyList<NetworkPickup> pickups = NetworkPickup.ActivePickups;
            for (int i = 0; i < pickups.Count; i++)
            {
                NetworkPickup other = pickups[i];
                if (other == drop || !other.IsDropped || !other.IsAvailable) continue;
                float difference = other.GetRemainingTime() - drop.GetRemainingTime();
                if (difference > 0f || (difference == 0f && other.Object.Id.Raw > drop.Object.Id.Raw)) newer++;
            }
            return newer >= limit;
        }

        private static bool TryFindGround(Vector3 position, out Vector3 ground)
        {
            ground = position;
            float best = float.MaxValue;
            RaycastHit[] hits = Physics.RaycastAll(position + Vector3.up * GroundSearchUp, Vector3.down, GroundSearchDown, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].distance >= best) continue;
                if (hits[i].collider.GetComponentInParent<NetworkPlayer>() != null) continue;
                if (hits[i].collider.GetComponentInParent<NetworkBuggy>() != null) continue;
                best = hits[i].distance;
                ground = hits[i].point;
            }
            return best < float.MaxValue;
        }
    }
}
