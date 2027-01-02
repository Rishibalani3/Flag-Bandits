using Fusion;
using UnityEngine;
using FlagBandits.Network;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// The Cracker Bridge of Sky Islands (MAP_SKY_ISLANDS.md section 5.5). Each client reports the first touch of its
    /// own player and draws the stones from the Master Client's touch ticks, so they fall for everyone at once.
    /// </summary>
    public class CrackerBridge : MonoBehaviour
    {
        // The stone is only whole again for a client once the answer has arrived, so don't report it every frame.
        private const float ReportRepeatSeconds = 0.5f;

        [SerializeField] private CrumbleSettings settings;
        [SerializeField] private NetworkObject statePrefab;
        [Tooltip("West to east")]
        [SerializeField] private CrumbleStone[] stones;

        private readonly float[] nextReportTime = new float[CrackerBridgeState.StoneCount];
        private bool spawnRequested;

        public void Configure(CrumbleSettings crumbleSettings, NetworkObject bridgeStatePrefab, CrumbleStone[] bridgeStones)
        {
            settings = crumbleSettings;
            statePrefab = bridgeStatePrefab;
            stones = bridgeStones;
        }

        private void Update()
        {
            CrackerBridgeState state = CrackerBridgeState.Instance;
            if (state == null || state.Object == null || !state.Object.IsValid)
            {
                SpawnStateIfMaster();
                return;
            }
            spawnRequested = false;

            ReportTouches(state);
            for (int i = 0; i < stones.Length; i++)
            {
                stones[i].Show(state.SecondsSinceTouch(i), settings);
            }
        }

        // Waits for the match manager: it exists once the room is joined, on whichever way the map was loaded.
        private void SpawnStateIfMaster()
        {
            var match = NetworkMatchManager.Instance;
            if (spawnRequested || match == null || match.Object == null || !match.Object.IsValid) return;
            if (!match.Runner.IsSharedModeMasterClient) return;

            spawnRequested = true;
            match.Runner.Spawn(statePrefab, Vector3.zero, Quaternion.identity);
        }

        private void ReportTouches(CrackerBridgeState state)
        {
            var players = NetworkPlayer.ActivePlayers;
            for (int p = 0; p < players.Count; p++)
            {
                NetworkPlayer player = players[p];
                if (player == null || player.Object == null || !player.Object.IsValid) continue;
                if (!player.Object.HasStateAuthority || player.IsBot || player.IsDead) continue;
                if (!player.TryGetComponent(out CharacterController body) || !body.enabled || !body.isGrounded) continue;

                Vector3 feet = player.transform.position + body.center + Vector3.down * (body.height * 0.5f);
                for (int i = 0; i < stones.Length; i++)
                {
                    if (Time.time < nextReportTime[i] || state.SecondsSinceTouch(i) >= 0f) continue;
                    if (!stones[i].Supports(feet, body.radius, settings.touchHeight)) continue;

                    nextReportTime[i] = Time.time + ReportRepeatSeconds;
                    state.RPC_Touch(i);
                }
            }
        }
    }
}
