using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AI;
using Fusion;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.Bots
{
    /// <summary>
    /// Keeps both teams even by adding and removing bots. Present on every client but acts only on
    /// the Master Client, so balancing continues if the host leaves.
    /// </summary>
    public class BotManager : MonoBehaviour
    {
        private const int DefaultMaxTeamSize = 5;
        private const float SpawnNavCheckRadius = 2f;

        private NetworkRunner runner;
        private NetworkObject botPrefab;
        private BotSettings settings;
        private float nextCheckTime;
        private float humanWaitTime;
        private bool isSpawning;
        private bool wasMaster;

        private bool BotsEnabled => RoomLaunchContext.HasActiveSession
            ? RoomLaunchContext.ActiveConfig.BotsEnabled
            : settings.spawnWithoutLobby;

        private int MaxTeamSize => RoomLaunchContext.HasActiveSession && RoomLaunchContext.ActiveConfig.TeamSize > 0
            ? RoomLaunchContext.ActiveConfig.TeamSize
            : DefaultMaxTeamSize;

        private bool UseExplicitPrivateBotCounts => RoomLaunchContext.HasActiveSession
            && RoomLaunchContext.ActiveConfig.Mode == RoomMode.PrivateRoom;

        public void Initialize(NetworkRunner activeRunner, NetworkObject prefab, BotSettings botSettings)
        {
            runner = activeRunner;
            botPrefab = prefab;
            settings = botSettings;
        }

        private void Update()
        {
            if (settings == null || botPrefab == null || isSpawning) return;
            if (Time.unscaledTime < nextCheckTime) return;
            nextCheckTime = Time.unscaledTime + settings.balanceInterval;

            if (runner == null || !runner.IsRunning || !BotsEnabled) return;

            bool isMaster = runner.IsSharedModeMasterClient;
            bool justBecameMaster = isMaster && !wasMaster;
            wasMaster = isMaster;
            if (!isMaster) return;

            // Spawning while Fusion is still handing over Master Client objects logs snapshot errors.
            if (justBecameMaster)
            {
                nextCheckTime = Time.unscaledTime + settings.hostTakeoverDelay;
                return;
            }

            Balance();
        }

        private void Balance()
        {
            int humansA = 0, humansB = 0, botsA = 0, botsB = 0;
            foreach (var p in NetworkPlayer.ActivePlayers)
            {
                if (p == null || p.Object == null || !p.Object.IsValid) continue;
                bool isA = p.PlayerTeam == Team.TeamA;
                if (p.IsBot) { if (isA) botsA++; else botsB++; }
                else { if (isA) humansA++; else humansB++; }
            }

            // Give connected humans time to load in before bots take their places.
            if (humansA + humansB < runner.ActivePlayers.Count())
            {
                humanWaitTime += settings.balanceInterval;
                if (humanWaitTime < settings.humanLoadGraceSeconds) return;
            }
            else
            {
                humanWaitTime = 0f;
            }

            GetWantedBotCounts(humansA, humansB, out int wantedA, out int wantedB);
            if (BalanceTeam(Team.TeamA, wantedA, botsA)) return;
            BalanceTeam(Team.TeamB, wantedB, botsB);
        }

        private void GetWantedBotCounts(int humansA, int humansB, out int wantedA, out int wantedB)
        {
            if (UseExplicitPrivateBotCounts)
            {
                // Private Rooms respect the host's per-team bot settings, capped by available team slots.
                var cfg = RoomLaunchContext.ActiveConfig;
                wantedA = Mathf.Clamp(cfg.BotsTeamA, 0, Mathf.Max(0, MaxTeamSize - humansA));
                wantedB = Mathf.Clamp(cfg.BotsTeamB, 0, Mathf.Max(0, MaxTeamSize - humansB));
                return;
            }

            // Quick Play (and playing the map directly) evens out both teams.
            int teamSize = Mathf.Min(MaxTeamSize, Mathf.Max(humansA, humansB, settings.minPlayersPerTeam));
            wantedA = Mathf.Max(0, teamSize - humansA);
            wantedB = Mathf.Max(0, teamSize - humansB);
        }

        private bool BalanceTeam(Team team, int wanted, int current)
        {
            if (current == wanted) return false;
            if (current > wanted) RemoveBot(team);
            else _ = SpawnBot(team);
            return true;
        }

        private void RemoveBot(Team team)
        {
            NetworkPlayer pick = null;
            foreach (var p in NetworkPlayer.ActivePlayers)
            {
                if (p == null || !p.IsBot || p.PlayerTeam != team) continue;
                // Prefer a bot that is not holding the flag.
                if (pick == null || NetworkFlag.IsPlayerCarryingAnyFlag(pick)) pick = p;
            }
            if (pick != null) runner.Despawn(pick.Object);
        }

        private async Task SpawnBot(Team team)
        {
            int index = FindFreeBotIndex(team);
            if (!TryGetSpawn(team, index, out Vector3 position, out Quaternion rotation)
                || !NavMesh.SamplePosition(position, out _, SpawnNavCheckRadius, NavMesh.AllAreas))
            {
                Debug.LogWarning("[BotManager] No team spawn on a NavMesh in this scene. Bots are disabled.");
                enabled = false;
                return;
            }

            isSpawning = true;
            try
            {
                await runner.SpawnAsync(botPrefab, position, rotation, null, (r, obj) =>
                {
                    obj.GetComponent<NetworkPlayer>().PlayerTeam = team;
                    obj.GetComponent<NetworkBot>().BotIndex = index;
                });
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
            }
            finally
            {
                isSpawning = false;
            }
        }

        private static int FindFreeBotIndex(Team team)
        {
            int index = 0;
            while (NetworkPlayer.ActivePlayers.Any(p =>
                p != null && p.IsBot && p.PlayerTeam == team && p.GetComponent<NetworkBot>().BotIndex == index))
            {
                index++;
            }
            return index;
        }

        /// <summary>Bots use team spawn points from the last one backwards; humans use them from the first.</summary>
        public static bool TryGetSpawn(Team team, int botIndex, out Vector3 position, out Quaternion rotation)
        {
            foreach (var zone in FindObjectsByType<TeamBaseZone>(FindObjectsSortMode.None))
            {
                if (zone.Team != team) continue;
                int count = Mathf.Max(1, zone.SpawnPointCount);
                Transform spawn = zone.GetSpawnPoint(count - 1 - botIndex % count);
                position = spawn.position;
                rotation = spawn.rotation;
                return true;
            }

            position = Vector3.zero;
            rotation = Quaternion.identity;
            return false;
        }
    }
}
