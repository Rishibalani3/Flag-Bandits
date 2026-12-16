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

        private void OnDrawGizmos()
        {
            Gizmos.color = team == Team.TeamA
                ? new Color(0.2f, 0.5f, 1f, 0.35f)
                : new Color(1f, 0.25f, 0.25f, 0.35f);
            Gizmos.DrawWireCube(transform.position, transform.localScale);
        }
    }
}
