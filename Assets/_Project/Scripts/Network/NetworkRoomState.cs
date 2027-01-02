using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Fusion;
using FlagBandits.Economy;
using FlagBandits.Gameplay;

namespace FlagBandits.Network
{
    /// <summary>
    /// Master-Client authoritative state of a Quick Play or Private Room, from the lobby to the end of the last match.
    /// Syncs room code, match settings, player list, team assignments, and ready flags.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class NetworkRoomState : NetworkBehaviour
    {
        public static NetworkRoomState Instance { get; private set; }

        /// <summary>The state of the current room, or null while it has not arrived on this client yet.</summary>
        public static NetworkRoomState Active =>
            Instance != null && Instance.Object != null && Instance.Object.IsValid ? Instance : null;

        [SerializeField] private RoomSettings settings;

        [Networked] public NetworkString<_8> RoomCode { get; set; }
        [Networked] public RoomMode Mode { get; set; }
        [Networked] public NetworkBool MatchStarted { get; set; }
        [Networked] public int MatchTimeMinutes { get; set; }
        [Networked] public int CapturesToWin { get; set; }
        [Networked] public int TeamSize { get; set; }
        [Networked] public NetworkBool BotsEnabled { get; set; }
        [Networked] public int BotsTeamA { get; set; }
        [Networked] public int BotsTeamB { get; set; }
        [Networked] public int MapIndex { get; set; }
        [Networked] public TickTimer QuickPlayStartTimer { get; set; }
        /// <summary>True once flags, pickups, doors, mortar and buggies exist, so a new host does not create them again.</summary>
        [Networked] public NetworkBool MapReady { get; private set; }

        /// <summary>Room for the largest Private Room (8v8).</summary>
        public const int MaxPlayers = 16;

        [Networked, Capacity(MaxPlayers)]
        public NetworkDictionary<PlayerRef, LobbyPlayerInfo> Players => default;

        public event Action OnLobbyChanged;

        private const float RegisterRepeatSeconds = 1f;

        public RoomSettings Settings => settings;
        private float nextRegisterTime = 0f;
        private bool localLaunchPrepared = false;
        private float lastHeartbeatCleanup = 0f;

        public void SetSettings(RoomSettings roomSettings)
        {
            settings = roomSettings;
        }

        public void InitializeFromMaster(RoomMode mode, string roomCode)
        {
            if (!HasStateAuthority) return;
            EnsureSettingsLoaded();

            Mode = mode;
            RoomCode = roomCode ?? string.Empty;
            MatchStarted = false;
            MatchTimeMinutes = settings != null ? settings.defaultMatchTimeMinutes : 6;
            CapturesToWin = settings != null ? settings.defaultCapturesToWin : 3;
            TeamSize = settings != null ? settings.defaultTeamSize : 5;
            BotsEnabled = settings != null ? settings.defaultBotsEnabled : true;
            if (mode == RoomMode.PrivateRoom)
            {
                int perTeam = settings != null ? Mathf.Max(0, settings.defaultPrivateBotsPerTeam) : 1;
                BotsTeamA = Mathf.Min(perTeam, TeamSize);
                BotsTeamB = Mathf.Min(perTeam, TeamSize);
            }
            else
            {
                BotsTeamA = 0;
                BotsTeamB = 0;
            }
            MapIndex = 0;

            if (mode == RoomMode.QuickPlay)
            {
                // Wait longer while alone; a second player shortens this in RPC_RegisterPlayer.
                float delay = settings != null ? Mathf.Max(0.5f, settings.quickPlaySoloWaitSeconds) : 8f;
                QuickPlayStartTimer = TickTimer.CreateFromSeconds(Runner, delay);
            }
            else
            {
                QuickPlayStartTimer = TickTimer.None;
            }
        }

        public override void Spawned()
        {
            Instance = this;
            EnsureSettingsLoaded();
            gameObject.name = "NetworkRoomState";

            // Register local player with the Master Client once spawned.
            TryRegisterLocalPlayer();
            OnLobbyChanged?.Invoke();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            // Prune disconnected players periodically.
            if (Time.unscaledTime - lastHeartbeatCleanup > 0.5f)
            {
                lastHeartbeatCleanup = Time.unscaledTime;
                PruneDisconnectedPlayers();
                FollowTeamsInMatch();
                RefreshHostFlag();
                UpdateDoor();
            }

            if (!MatchStarted && Mode == RoomMode.QuickPlay && QuickPlayStartTimer.Expired(Runner))
            {
                int minPlayers = settings != null ? settings.minPlayersToStartQuickPlay : 1;
                if (Players.Count >= minPlayers)
                {
                    StartMatchInternal();
                }
                else
                {
                    float delay = settings != null ? Mathf.Max(0.5f, settings.quickPlayCountdownSeconds) : 3f;
                    QuickPlayStartTimer = TickTimer.CreateFromSeconds(Runner, delay);
                }
            }
        }

        public override void Render()
        {
            TryRegisterLocalPlayer();
            PrepareLocalLaunchContext();
        }

        /// <summary>Called by the Master Client when everything on the map has been created.</summary>
        public void MarkMapReady()
        {
            if (HasStateAuthority) MapReady = true;
        }

        public MatchConfig BuildMatchConfig()
        {
            bool useExplicitBots = Mode == RoomMode.PrivateRoom && BotsEnabled;
            return new MatchConfig
            {
                MatchDurationSeconds = Mathf.Max(60, MatchTimeMinutes * 60),
                ScoreToWin = Mathf.Max(1, CapturesToWin),
                TeamSize = Mathf.Clamp(TeamSize, 1, MaxPlayers / 2),
                BotsEnabled = BotsEnabled,
                BotsTeamA = useExplicitBots ? Mathf.Max(0, BotsTeamA) : 0,
                BotsTeamB = useExplicitBots ? Mathf.Max(0, BotsTeamB) : 0,
                MapIndex = MapIndex,
                RoomCode = RoomCode.ToString(),
                Mode = Mode
            };
        }

        /// <summary>False when a team already has more people than this map allows. Bots don't count, they make room.</summary>
        public bool FitsOnMap(int mapIndex)
        {
            if (settings == null) return true;
            GetTeamCounts(out int teamA, out int teamB);
            return Mathf.Max(teamA, teamB) <= settings.GetMaxTeamSize(mapIndex);
        }

        public int GetMaxBotsForTeam(Team team)
        {
            if (Object == null || !Object.IsValid) return 0;
            GetTeamCounts(out int teamA, out int teamB);
            int humans = (team == Team.TeamA) ? teamA : teamB;
            return Mathf.Max(0, TeamSize - humans);
        }

        public int GetPlayerCount()
        {
            if (Object == null || !Object.IsValid) return 0;
            return Players.Count;
        }

        public void GetTeamCounts(out int teamA, out int teamB)
        {
            teamA = 0;
            teamB = 0;
            if (Object == null || !Object.IsValid) return;

            foreach (var kvp in Players)
            {
                if (kvp.Value.AssignedTeam == Team.TeamA) teamA++;
                else if (kvp.Value.AssignedTeam == Team.TeamB) teamB++;
            }
        }

        public bool AreAllPlayersReady()
        {
            if (Object == null || !Object.IsValid || Players.Count == 0) return false;
            foreach (var kvp in Players)
            {
                if (!kvp.Value.IsReady) return false;
            }
            return true;
        }

        public bool CanStartMatch(out string reason)
        {
            reason = string.Empty;
            if (Object == null || !Object.IsValid)
            {
                reason = "Room not ready";
                return false;
            }
            if (MatchStarted)
            {
                reason = "Starting...";
                return false;
            }
            if (!Runner.IsSharedModeMasterClient)
            {
                reason = "Waiting for host";
                return false;
            }

            if (Mode == RoomMode.PrivateRoom)
            {
                int minPlayers = settings != null ? settings.minPlayersToStartPrivate : 2;
                int botCount = BotsEnabled ? (Mathf.Max(0, BotsTeamA) + Mathf.Max(0, BotsTeamB)) : 0;
                int totalPlayers = Players.Count + botCount;
                if (totalPlayers < minPlayers)
                {
                    reason = $"Need {minPlayers} players ({totalPlayers}/{minPlayers})";
                    return false;
                }
                if (!AreAllPlayersReady())
                {
                    reason = "All players must be Ready";
                    return false;
                }
            }

            return true;
        }

        public float GetQuickPlayRemainingSeconds()
        {
            if (Object == null || !Object.IsValid || Mode != RoomMode.QuickPlay || MatchStarted || Runner == null || !Runner.IsRunning)
            {
                return 0f;
            }
            return QuickPlayStartTimer.RemainingTime(Runner) ?? 0f;
        }

        // Repeats until the own name is in the list: a message to a host who is just leaving gets lost.
        private void TryRegisterLocalPlayer()
        {
            if (Time.unscaledTime < nextRegisterTime || Runner == null || !Runner.IsRunning) return;
            if (Players.ContainsKey(Runner.LocalPlayer)) return;
            nextRegisterTime = Time.unscaledTime + RegisterRepeatSeconds;
            string name = RoomManager.Instance != null ? RoomManager.Instance.PlayerName : "Bandit";
            RPC_RegisterPlayer(Runner.LocalPlayer, name, EconomyService.MyLoadout.Badge);
        }

        public void RequestSetReady(bool isReady)
        {
            if (Object == null || !Object.IsValid) return;
            RPC_SetReady(Runner.LocalPlayer, isReady);
        }

        public void RequestSwapTeam()
        {
            if (Object == null || !Object.IsValid) return;
            RPC_SwapTeam(Runner.LocalPlayer);
        }

        public void RequestUpdateSettings(int timeMinutes, int capturesToWin, int teamSize, bool botsEnabled, int botsTeamA, int botsTeamB, int mapIndex)
        {
            if (Object == null || !Object.IsValid) return;
            RPC_UpdateSettings(timeMinutes, capturesToWin, teamSize, botsEnabled, botsTeamA, botsTeamB, mapIndex);
        }

        public void RequestStartMatch()
        {
            if (Object == null || !Object.IsValid) return;
            RPC_StartMatch();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RegisterPlayer(PlayerRef player, NetworkString<_16> playerName, int badge)
        {
            if (!HasStateAuthority) return;
            if (Players.ContainsKey(player)) return;

            Team assignedTeam = PickTeamFor(player);

            string safeName = playerName.ToString().Trim();
            if (string.IsNullOrEmpty(safeName))
            {
                safeName = $"Bandit {player.PlayerId}";
            }

            Players.Set(player, new LobbyPlayerInfo
            {
                PlayerName = safeName,
                AssignedTeam = assignedTeam,
                IsReady = (Mode == RoomMode.QuickPlay),
                IsHost = (player == Runner.LocalPlayer),
                Badge = badge,
                TeamSlot = GetFreeTeamSlot(assignedTeam, player)
            });

            if (Mode == RoomMode.QuickPlay && !MatchStarted && Players.Count >= 2)
            {
                float countdown = settings != null ? Mathf.Max(0.5f, settings.quickPlayCountdownSeconds) : 3f;
                if ((QuickPlayStartTimer.RemainingTime(Runner) ?? 0f) > countdown)
                {
                    QuickPlayStartTimer = TickTimer.CreateFromSeconds(Runner, countdown);
                }
            }

            ClampBotCounts();
            OnLobbyChanged?.Invoke();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_SetReady(PlayerRef player, NetworkBool isReady)
        {
            if (!HasStateAuthority || MatchStarted) return;
            if (!Players.TryGet(player, out var info)) return;
            info.IsReady = isReady;
            Players.Set(player, info);
            OnLobbyChanged?.Invoke();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_SwapTeam(PlayerRef player)
        {
            if (!HasStateAuthority || MatchStarted) return;
            if (!Players.TryGet(player, out var info)) return;

            Team targetTeam = (info.AssignedTeam == Team.TeamA) ? Team.TeamB : Team.TeamA;
            GetTeamCounts(out int teamA, out int teamB);
            int targetCount = (targetTeam == Team.TeamA) ? teamA : teamB;

            // Enforce per-team max capacity.
            if (targetCount >= TeamSize) return;

            info.AssignedTeam = targetTeam;
            info.TeamSlot = GetFreeTeamSlot(targetTeam, player);
            Players.Set(player, info);
            ClampBotCounts();
            OnLobbyChanged?.Invoke();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_UpdateSettings(int timeMinutes, int capturesToWin, int teamSize, NetworkBool botsEnabled, int botsTeamA, int botsTeamB, int mapIndex, RpcInfo rpcInfo = default)
        {
            if (!HasStateAuthority || MatchStarted) return;

            // Only the current Master Client may edit room settings.
            if (rpcInfo.Source != PlayerRef.None && rpcInfo.Source != Runner.LocalPlayer)
            {
                return;
            }

            EnsureSettingsLoaded();
            if (settings != null)
            {
                MatchTimeMinutes = settings.ClampTimeMinutes(timeMinutes);
                CapturesToWin = settings.ClampCaptures(capturesToWin);
                int newMap = settings.ClampMapIndex(mapIndex);
                if (FitsOnMap(newMap)) MapIndex = newMap;
                TeamSize = settings.ClampTeamSize(teamSize, MapIndex);
            }
            else
            {
                MatchTimeMinutes = Mathf.Clamp(timeMinutes, 2, 15);
                CapturesToWin = Mathf.Clamp(capturesToWin, 1, 10);
                TeamSize = Mathf.Clamp(teamSize, 2, MaxPlayers / 2);
                MapIndex = Mathf.Max(0, mapIndex);
            }

            // A team can't shrink below the people already on it.
            GetTeamCounts(out int humansA, out int humansB);
            TeamSize = Mathf.Max(TeamSize, humansA, humansB);

            BotsEnabled = botsEnabled;
            BotsTeamA = botsTeamA;
            BotsTeamB = botsTeamB;
            ClampBotCounts();
            OnLobbyChanged?.Invoke();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_StartMatch(RpcInfo rpcInfo = default)
        {
            if (!HasStateAuthority || MatchStarted) return;
            if (rpcInfo.Source != PlayerRef.None && rpcInfo.Source != Runner.LocalPlayer)
            {
                return;
            }

            if (!CanStartMatch(out string reason))
            {
                Debug.Log($"[NetworkRoomState] StartMatch blocked: {reason}");
                return;
            }

            StartMatchInternal();
        }

        private void StartMatchInternal()
        {
            if (!HasStateAuthority || MatchStarted) return;

            MatchStarted = true;
            QuickPlayStartTimer = TickTimer.None;
            CloseTeamSlotGaps();
            PrepareLocalLaunchContext();

            UpdateDoor();

            EnsureSettingsLoaded();
            string sceneName = settings != null ? settings.GetMapSceneName(MapIndex) : "Map_RuinedTown";
            int buildIndex = FindSceneBuildIndex(sceneName);
            if (buildIndex < 0)
            {
                Debug.LogError($"[NetworkRoomState] Map scene '{sceneName}' is not in Build Settings! Add it via Flag Bandits -> Setup Lobby (Phase 7.1).");
                return;
            }

            Debug.Log($"[NetworkRoomState] Starting match on '{sceneName}' (Mode: {Mode}, Code: {RoomCode}, Time: {MatchTimeMinutes}m, Captures: {CapturesToWin}, TeamSize: {TeamSize}, Bots: {BotsEnabled} [{BotsTeamA}v{BotsTeamB}])");
            Runner.LoadScene(SceneRef.FromIndex(buildIndex));
        }

        // Someone who joins late has to wait for the host to put them on the list, so this is tried every frame.
        private void PrepareLocalLaunchContext()
        {
            if (localLaunchPrepared || !MatchStarted) return;
            if (Runner == null || !Players.TryGet(Runner.LocalPlayer, out var info)) return;
            localLaunchPrepared = true;
            RoomLaunchContext.SetActive(BuildMatchConfig(), info.AssignedTeam, info.TeamSlot, info.PlayerName.ToString());
        }

        private void PruneDisconnectedPlayers()
        {
            var toRemove = new List<PlayerRef>();
            foreach (var kvp in Players)
            {
                bool active = false;
                foreach (var p in Runner.ActivePlayers)
                {
                    if (p == kvp.Key)
                    {
                        active = true;
                        break;
                    }
                }
                if (!active)
                {
                    toRemove.Add(kvp.Key);
                }
            }

            for (int i = 0; i < toRemove.Count; i++)
            {
                Players.Remove(toRemove[i]);
            }

            if (toRemove.Count > 0)
            {
                ClampBotCounts();
            }
        }

        // Photon only takes this from the Master Client. A new one carries on, because it reads the same clock.
        private void UpdateDoor()
        {
            if (!Runner.SessionInfo.IsValid || settings == null) return;
            bool shouldBeOpen = Mode == RoomMode.PrivateRoom ? IsPrivateRoomOpen() : IsQuickPlayOpen();
            if (Runner.SessionInfo.IsOpen != shouldBeOpen) Runner.SessionInfo.IsOpen = shouldBeOpen;
        }

        // The Photon room always has space for 8v8, so a smaller team size is enforced by closing the door.
        private bool IsPrivateRoomOpen()
        {
            return !MatchStarted && Players.Count < TeamSize * 2;
        }

        private bool IsQuickPlayOpen()
        {
            NetworkMatchManager match = ActiveMatch;
            bool isOnResults = match != null && match.State == MatchState.Ended;
            // While the host still loads the map there is no clock yet, and the whole match is ahead.
            float secondsLeft = match != null ? match.GetRemainingMatchTime() : float.MaxValue;
            return JoinRules.IsQuickPlayOpen(MatchStarted, isOnResults, secondsLeft, settings);
        }

        private static NetworkMatchManager ActiveMatch
        {
            get
            {
                NetworkMatchManager match = NetworkMatchManager.Instance;
                return match != null && match.Object != null && match.Object.IsValid ? match : null;
            }
        }

        private Team PickTeamFor(PlayerRef player)
        {
            // Someone who got no answer in time already plays. They keep the team they picked.
            if (TryGetTeamInMatch(player, out Team current)) return current;

            GetTeamCounts(out int humansA, out int humansB);
            NetworkMatchManager match = ActiveMatch;
            bool isPlaying = match != null && match.State == MatchState.Playing;
            return JoinRules.PickTeam(humansA, humansB, isPlaying ? match.TeamAScore : 0, isPlaying ? match.TeamBScore : 0);
        }

        private static bool TryGetTeamInMatch(PlayerRef player, out Team team)
        {
            team = NetworkPlayer.TryGetPlayer(player, out NetworkPlayer body) ? body.PlayerTeam : Team.None;
            return team != Team.None;
        }

        // The answer to a newcomer can cross with them picking a team alone. The list then follows the player.
        private void FollowTeamsInMatch()
        {
            if (!MatchStarted) return;
            foreach (var kvp in Players)
            {
                if (!TryGetTeamInMatch(kvp.Key, out Team team) || team == kvp.Value.AssignedTeam) continue;
                var updated = kvp.Value;
                updated.AssignedTeam = team;
                updated.TeamSlot = GetFreeTeamSlot(team, kvp.Key);
                Players.Set(kvp.Key, updated);
            }
        }

        private int GetFreeTeamSlot(Team team, PlayerRef player)
        {
            int slot = 0;
            while (IsTeamSlotTaken(team, slot, player)) slot++;
            return slot;
        }

        private bool IsTeamSlotTaken(Team team, int slot, PlayerRef except)
        {
            foreach (var kvp in Players)
            {
                if (kvp.Key != except && kvp.Value.AssignedTeam == team && kvp.Value.TeamSlot == slot) return true;
            }
            return false;
        }

        // People who left the lobby leave gaps. Bots use the spawn spots from the other end, so gaps could make them meet.
        private void CloseTeamSlotGaps()
        {
            int nextA = 0, nextB = 0;
            foreach (var kvp in Players)
            {
                var updated = kvp.Value;
                updated.TeamSlot = updated.AssignedTeam == Team.TeamB ? nextB++ : nextA++;
                Players.Set(kvp.Key, updated);
            }
        }

        private void ClampBotCounts()
        {
            if (!HasStateAuthority || Mode != RoomMode.PrivateRoom) return;

            GetTeamCounts(out int humansA, out int humansB);
            int maxA = Mathf.Max(0, TeamSize - humansA);
            int maxB = Mathf.Max(0, TeamSize - humansB);
            BotsTeamA = Mathf.Clamp(BotsTeamA, 0, maxA);
            BotsTeamB = Mathf.Clamp(BotsTeamB, 0, maxB);
        }

        private void RefreshHostFlag()
        {
            foreach (var kvp in Players)
            {
                bool shouldBeHost = (kvp.Key == Runner.LocalPlayer);
                if (kvp.Value.IsHost != shouldBeHost)
                {
                    var updated = kvp.Value;
                    updated.IsHost = shouldBeHost;
                    Players.Set(kvp.Key, updated);
                }
            }
        }

        private void EnsureSettingsLoaded()
        {
            if (settings == null)
            {
                settings = Resources.Load<RoomSettings>("RoomSettings");
            }
        }

        private static int FindSceneBuildIndex(string sceneName)
        {
            int count = SceneManager.sceneCountInBuildSettings;
            for (int i = 0; i < count; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                string file = System.IO.Path.GetFileNameWithoutExtension(path);
                if (string.Equals(file, sceneName, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
