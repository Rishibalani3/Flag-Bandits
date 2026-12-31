using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Identifies a team's base territory, holding the flag pedestal and spawn point.
    /// Used for CTF flag capture triggers, flag return pedestals, and team spawn anchoring.
    /// </summary>
    public class TeamBaseZone : MonoBehaviour
    {
        [Header("Team Identification")]
        [SerializeField] private Team team = Team.TeamA;

        [Header("Pedestal & Spawn References")]
        [SerializeField] private Transform flagPedestal;
        [SerializeField] private Transform[] spawnPoints;

        public Team Team => team;
        public Transform FlagPedestal => flagPedestal != null ? flagPedestal : transform;
        public Transform SpawnPoint => GetSpawnPoint(0);
        public int SpawnPointCount => spawnPoints != null ? spawnPoints.Length : 0;

        /// <summary>
        /// Returns the spawn Transform for the given zero-based team slot index.
        /// Falls back to index 0 or the base transform if unassigned.
        /// </summary>
        public Transform GetSpawnPoint(int slot)
        {
            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                int index = slot >= 0 ? (slot % spawnPoints.Length) : 0;
                if (spawnPoints[index] != null)
                {
                    return spawnPoints[index];
                }

                for (int i = 0; i < spawnPoints.Length; i++)
                {
                    if (spawnPoints[i] != null)
                    {
                        return spawnPoints[i];
                    }
                }
            }

            return transform;
        }

        // Four more spots around the two outermost spawn points, so 8v8 teams don't spawn inside each other.
        private const int ExtraSpawnSlots = 4;
        private const float ExtraSpawnSideStep = 2.5f;
        private const float ExtraSpawnForwardStep = 1.8f;

        public int SpawnSlotCount => SpawnPointCount >= 3 ? SpawnPointCount + ExtraSpawnSlots : SpawnPointCount;

        /// <summary>Spawn position for a team slot. Slots past the placed spawn points use the extra spots.</summary>
        public void GetSpawnPose(int slot, out Vector3 position, out Quaternion rotation)
        {
            int slots = Mathf.Max(1, SpawnSlotCount);
            slot = slot >= 0 ? slot % slots : 0;

            int extra = slot - SpawnPointCount;
            Transform spawn = GetSpawnPoint(extra < 0 ? slot : SpawnPointCount - 2 + extra % 2);
            position = spawn.position;
            rotation = spawn.rotation;
            if (extra < 0) return;

            if (extra < 2) position += (spawn.position - GetSpawnPoint(0).position).normalized * ExtraSpawnSideStep;
            else position += spawn.forward * ExtraSpawnForwardStep;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = team == Team.TeamA
                ? new Color(0.2f, 0.5f, 1f, 0.35f)
                : new Color(1f, 0.25f, 0.25f, 0.35f);
            Gizmos.DrawWireCube(transform.position, transform.localScale);
        }
    }
}
