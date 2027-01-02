using System.Threading.Tasks;
using UnityEngine;
using Fusion;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Sits on the cannon mount of a map. The Master Client spawns the cannon on top of it. A new host does it too
    /// when the old one left before it existed.
    /// </summary>
    public class AACannonSpawnPoint : MonoBehaviour
    {
        private const float CheckInterval = 1f;

        [SerializeField] private NetworkObject cannonPrefab;
        [Tooltip("Top of the mount above this object (m)")]
        [SerializeField] private float topOffset = 0.6f;

        private float nextCheckTime;
        private bool wasMissing;
        private bool isSpawning;

        public void Configure(NetworkObject prefab, float mountTopOffset)
        {
            cannonPrefab = prefab;
            topOffset = mountTopOffset;
        }

        private void Update()
        {
            if (isSpawning || Time.unscaledTime < nextCheckTime) return;
            nextCheckTime = Time.unscaledTime + CheckInterval;

            NetworkMatchManager match = NetworkMatchManager.Instance;
            if (match == null || match.Object == null || !match.Object.IsValid || cannonPrefab == null) return;

            NetworkRunner runner = match.Runner;
            bool isMissing = runner.IsSharedModeMasterClient && NetworkAACannon.Active == null;
            bool isSure = isMissing && wasMissing; // a new host may get the old cannon a moment later
            wasMissing = isMissing;
            if (isSure) _ = Spawn(runner);
        }

        private async Task Spawn(NetworkRunner runner)
        {
            isSpawning = true;
            try
            {
                Vector3 position = transform.position + Vector3.up * topOffset;
                await runner.SpawnAsync(cannonPrefab, position, Quaternion.identity, null,
                    (r, obj) => obj.GetComponent<NetworkAACannon>().AnchorPosition = position);
            }
            finally
            {
                isSpawning = false;
            }
        }
    }
}
