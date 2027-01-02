using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AI;
using Fusion;
using FlagBandits.Gameplay;
using FlagBandits.Network;
using FlagBandits.Vehicles;

namespace FlagBandits.Bots
{
    /// <summary>
    /// Keeps both teams even by adding and removing bots. A bot leaves only once the person it makes room for
    /// stands in the map. Present on every client but acts only on the Master Client, so balancing continues
    /// if the host leaves.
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
        private readonly Dictionary<Team, float> tooManySince = new Dictionary<Team, float>();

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
            if (current > wanted) return TryRemoveBot(team);
            tooManySince.Remove(team);
            if (current == wanted) return false;
            _ = SpawnBot(team);
            return true;
        }

        // A bot that vanishes in front of somebody's gun feels like a stolen kill, so a fighting one gets some time.
        private bool TryRemoveBot(Team team)
        {
            if (!tooManySince.TryGetValue(team, out float since)) tooManySince[team] = since = Time.unscaledTime;
            bool mayInterruptFight = Time.unscaledTime - since >= settings.leaveMaxWaitSeconds;
            if (!TryPickLeaver(team, mayInterruptFight, out NetworkPlayer leaver)) return false;
            runner.Despawn(leaver.Object);
            return true;
        }

        private enum LeaveOrder
        {
            Dead = 0,
            Calm = 1,
            Busy = 2
        }

        // Dead bots first, then calm ones, then fighting ones. In each group the one farthest from an enemy.
        // A bot with the flag never leaves: the flag would drop because somebody joined.
        private static bool TryPickLeaver(Team team, bool mayInterruptFight, out NetworkPlayer leaver)
        {
            leaver = null;
            var bestOrder = LeaveOrder.Busy;
            float bestDistance = 0f;
            foreach (var bot in NetworkPlayer.ActivePlayers)
            {
                if (bot == null || !bot.IsBot || bot.PlayerTeam != team || bot.Object == null || !bot.Object.IsValid) continue;
                if (NetworkFlag.IsPlayerCarryingAnyFlag(bot)) continue;

                LeaveOrder order = GetLeaveOrder(bot);
                if (order == LeaveOrder.Busy && !mayInterruptFight) continue;

                float distance = GetNearestEnemyDistance(bot);
                bool isBetter = leaver == null || order < bestOrder || (order == bestOrder && distance > bestDistance);
                if (!isBetter) continue;
                leaver = bot;
                bestOrder = order;
                bestDistance = distance;
            }
            return leaver != null;
        }

        private static LeaveOrder GetLeaveOrder(NetworkPlayer bot)
        {
            if (bot.IsDead) return LeaveOrder.Dead;
            bool isBusy = bot.GetComponent<BotCombat>().IsBusy || NetworkBuggy.TryGetRide(bot, out _, out _);
            return isBusy ? LeaveOrder.Busy : LeaveOrder.Calm;
        }

        private static float GetNearestEnemyDistance(NetworkPlayer bot)
        {
            float nearest = float.MaxValue;
            foreach (var other in NetworkPlayer.ActivePlayers)
            {
                if (other == null || other.Object == null || !other.Object.IsValid) continue;
                if (other.PlayerTeam == bot.PlayerTeam || other.IsDead) continue;
                nearest = Mathf.Min(nearest, Vector3.Distance(bot.transform.position, other.transform.position));
            }
            return nearest;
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
                int count = Mathf.Max(1, zone.SpawnSlotCount);
                zone.GetSpawnPose(count - 1 - botIndex % count, out position, out rotation);
                return true;
            }

            position = Vector3.zero;
            rotation = Quaternion.identity;
            return false;
        }
    }
}
