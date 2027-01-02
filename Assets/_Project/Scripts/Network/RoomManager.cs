using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Fusion;
using Fusion.Photon.Realtime;
using FlagBandits.Gameplay;

namespace FlagBandits.Network
{
    public enum RoomConnectionState
    {
        Idle = 0,
        Connecting = 1,
        InLobby = 2,
        InMatch = 3,
        Error = 4
    }

    /// <summary>
    /// Persistent Photon Fusion 2 Shared Mode session manager for Quick Play
    /// and Private 5-letter room codes. Lives across Lobby -> Map scene loads.
    /// </summary>
    public class RoomManager : MonoBehaviour
    {
        public static RoomManager Instance { get; private set; }
        public static NetworkRunner ActiveRunner => Instance != null ? Instance.runner : null;

        [SerializeField] private RoomSettings settings;
        [SerializeField] private NetworkObject roomStatePrefab;

        public RoomSettings Settings => settings;
        public RoomConnectionState State { get; private set; } = RoomConnectionState.Idle;
        public string StatusMessage { get; private set; } = string.Empty;
        public string LastError { get; private set; } = string.Empty;
        public string PlayerName { get; private set; } = "Bandit";
        public string ActiveRoomCode { get; private set; } = string.Empty;
        public RoomMode ActiveMode { get; private set; } = RoomMode.None;

        public RoomFailure LastFailure { get; private set; } = RoomFailure.None;
        public bool CanRetry => lastAction != null;

        /// <summary>The match was already running when this player got into the room.</summary>
        public bool JoinedRunningMatch { get; private set; }

        public event Action OnStateChanged;

        /// <summary>An established lobby or match dropped unexpectedly. The manager is already Idle.</summary>
        public event Action<RoomFailure> OnConnectionLost;
        /// <summary>
        /// Display name and team of a remote player who entered. During a match it is sent when they stand in the map,
        /// not already while they load.
        /// </summary>
        public event Action<string, Team> OnPlayerJoinedRoom;
        /// <summary>Display name of a remote player who left, in the lobby or in a match.</summary>
        public event Action<string> OnPlayerLeftRoom;

        private const string QuickPlayRoomPrefix = "QUICK-";
        private const float RosterPollInterval = 0.5f;
        private const int FirstPlayerId = 1;
        private const float RoomStateArrivalSeconds = 5f;

        private NetworkRunner runner;
        // Holds the runner. Fusion destroys the runner's whole GameObject when a session ends or drops,
        // so the runner must never sit on this manager.
        private GameObject runnerHost;
        private Action lastAction;
        private int connectAttempt; // bumped by every connect or leave, so a cancelled attempt cannot report back
        private float nextRosterPollTime;
        private bool rosterPrimed;
        private float roomStateMissingSince = -1f;
        private bool sawWaitingRoom;
        private readonly Dictionary<PlayerRef, string> roster = new Dictionary<PlayerRef, string>();
        private readonly List<PlayerRef> rosterLeavers = new List<PlayerRef>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (settings == null)
            {
                settings = Resources.Load<RoomSettings>("RoomSettings");
            }

            LoadPlayerName();
        }

        private void Update()
        {
            bool established = State == RoomConnectionState.InLobby || State == RoomConnectionState.InMatch;
            if (!established) return;

            if (runner == null || !runner.IsRunning)
            {
                HandleConnectionLost();
                return;
            }

            WatchForRunningMatch();
            if (Time.unscaledTime < nextRosterPollTime) return;
            nextRosterPollTime = Time.unscaledTime + RosterPollInterval;
            PollRoster();
            ReplaceLostRoomState();
        }

        // Runs after the session is gone without the player asking for it.
        private void HandleConnectionLost()
        {
            connectAttempt++;
            runner = null;
            if (runnerHost != null) Destroy(runnerHost);
            runnerHost = null;
            Debug.LogWarning("[RoomManager] Connection to the room was lost.");

            RoomLaunchContext.Clear();
            ResetRoster();
            ActiveMode = RoomMode.None;
            ActiveRoomCode = string.Empty;
            SetState(RoomConnectionState.Idle, string.Empty);

            bool offline = Application.internetReachability == NetworkReachability.NotReachable;
            OnConnectionLost?.Invoke(offline ? RoomFailure.NoInternet : RoomFailure.ConnectionLost);
        }

        // Whoever never saw the room waiting came too late for the start. The map can begin to load before the
        // room state arrives, so a loading scene counts as well.
        private void WatchForRunningMatch()
        {
            if (State != RoomConnectionState.InLobby || sawWaitingRoom || JoinedRunningMatch) return;
            NetworkRoomState room = NetworkRoomState.Active;
            if (room != null && !room.MatchStarted) sawWaitingRoom = true;
            else if (room != null || runner.IsSceneManagerBusy) JoinedRunningMatch = true;
        }

        // Compares the active players with the last poll. Names replicate a moment after a player
        // connects, so someone new is announced only once their name is known.
        private void PollRoster()
        {
            rosterLeavers.Clear();
            foreach (var known in roster)
            {
                bool stillHere = false;
                foreach (var p in runner.ActivePlayers)
                {
                    if (p == known.Key) { stillHere = true; break; }
                }
                if (!stillHere) rosterLeavers.Add(known.Key);
            }

            foreach (var left in rosterLeavers)
            {
                string name = roster[left];
                roster.Remove(left);
                OnPlayerLeftRoom?.Invoke(name);
            }

            foreach (var p in runner.ActivePlayers)
            {
                if (p == runner.LocalPlayer || roster.ContainsKey(p) || !TryGetNewcomer(p, out string name, out Team team)) continue;
                roster[p] = name;
                // Players who were already in the room when we arrived are not news.
                if (rosterPrimed) OnPlayerJoinedRoom?.Invoke(name, team);
            }

            if (roster.Count >= CountRemotePlayers()) rosterPrimed = true;
        }

        private int CountRemotePlayers()
        {
            int count = 0;
            foreach (var p in runner.ActivePlayers)
            {
                if (p != runner.LocalPlayer) count++;
            }
            return count;
        }

        // In the lobby a player counts as soon as they are on the list, in a match once they stand in the map.
        private bool TryGetNewcomer(PlayerRef player, out string name, out Team team)
        {
            name = null;
            team = Team.None;
            NetworkRoomState room = NetworkRoomState.Active;
            if (NetworkPlayer.TryGetPlayer(player, out NetworkPlayer body))
            {
                name = body.PlayerName.ToString();
                team = body.PlayerTeam;
            }
            else if (State == RoomConnectionState.InLobby && room != null && room.Players.TryGet(player, out var info))
            {
                name = info.PlayerName.ToString();
                team = info.AssignedTeam;
            }
            return !string.IsNullOrEmpty(name);
        }

        private void ResetRoster()
        {
            roster.Clear();
            rosterPrimed = false;
            nextRosterPollTime = 0f;
            roomStateMissingSince = -1f;
            sawWaitingRoom = false;
            JoinedRunningMatch = false;
        }

        /// <summary>Repeats the last Quick Play, create or join request.</summary>
        public void RetryLastAction()
        {
            lastAction?.Invoke();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void SetPlayerName(string newName)
        {
            int maxLen = settings != null ? settings.maxPlayerNameLength : 14;
            string cleaned = string.IsNullOrWhiteSpace(newName) ? "Bandit" : newName.Trim();
            if (cleaned.Length > maxLen) cleaned = cleaned.Substring(0, maxLen);

            PlayerName = cleaned;
            string key = settings != null ? settings.playerNamePrefsKey : "FlagBandits_PlayerName";
            PlayerPrefs.SetString(key, PlayerName);
            PlayerPrefs.Save();
            OnStateChanged?.Invoke();
        }

        private void LoadPlayerName()
        {
            string key = settings != null ? settings.playerNamePrefsKey : "FlagBandits_PlayerName";
            if (PlayerPrefs.HasKey(key))
            {
                PlayerName = PlayerPrefs.GetString(key);
            }
            else
            {
                PlayerName = $"Bandit{UnityEngine.Random.Range(100, 999)}";
            }
        }

        public async void StartQuickPlay()
        {
            if (State == RoomConnectionState.Connecting) return;

            lastAction = StartQuickPlay;
            ClearError();
            ActiveMode = RoomMode.QuickPlay;
            ActiveRoomCode = string.Empty;
            SetState(RoomConnectionState.Connecting, "Finding players...");

            int maxPlayers = settings != null ? settings.QuickPlayMaxPlayers : 10;
            string modeTag = settings != null ? settings.quickPlayModeTag : "quick";

            var sessionProps = new Dictionary<string, SessionProperty>
            {
                { "mode", modeTag }
            };

            // Joining a fixed name is atomic on the Photon server, so players who press PLAY at the same
            // moment always meet. Random matching alone lets each of them create a separate room.
            // Once the shared rooms are full, random matching has plenty of open rooms to pick from.
            int sharedRooms = settings != null ? Mathf.Max(0, settings.quickPlaySharedRooms) : 2;
            bool ok = false;
            for (int i = 1; i <= sharedRooms + 1; i++)
            {
                bool isLastTry = i > sharedRooms;
                var result = await ConnectAsync(
                    sessionName: isLastTry ? null : QuickPlayRoomPrefix + i,
                    isVisible: true,
                    enableCreation: true,
                    maxPlayers: maxPlayers,
                    sessionProperties: sessionProps,
                    reportRoomUnavailable: isLastTry);

                if (result == ConnectResult.RoomUnavailable) continue;
                ok = result == ConnectResult.Connected;
                break;
            }

            if (ok)
            {
                ActiveRoomCode = runner.SessionInfo.IsValid ? runner.SessionInfo.Name : string.Empty;
                SetState(RoomConnectionState.InLobby, "Match found! Starting soon...");
            }
        }

        public async void CreatePrivateRoom()
        {
            if (State == RoomConnectionState.Connecting) return;

            lastAction = CreatePrivateRoom;
            ClearError();
            string code = GenerateRoomCode();
            ActiveMode = RoomMode.PrivateRoom;
            ActiveRoomCode = code;
            SetState(RoomConnectionState.Connecting, $"Creating room {code}...");

            int maxPlayers = settings != null ? settings.PrivateRoomMaxPlayers : 16;
            string modeTag = settings != null ? settings.privateModeTag : "private";

            var sessionProps = new Dictionary<string, SessionProperty>
            {
                { "mode", modeTag }
            };

            var result = await ConnectAsync(
                sessionName: code,
                isVisible: false,
                enableCreation: true,
                maxPlayers: maxPlayers,
                sessionProperties: sessionProps);

            if (result == ConnectResult.Connected)
            {
                SetState(RoomConnectionState.InLobby, $"Room {code} ready");
            }
        }

        public async void JoinPrivateRoom(string rawCode)
        {
            if (State == RoomConnectionState.Connecting) return;

            lastAction = () => JoinPrivateRoom(rawCode);
            ClearError();
            string code = NormalizeCode(rawCode);
            int expectedLen = settings != null ? settings.roomCodeLength : 5;
            if (code.Length != expectedLen)
            {
                ActiveMode = RoomMode.PrivateRoom;
                SetError(RoomFailure.InvalidCode, $"Enter a {expectedLen}-letter room code.");
                return;
            }

            ActiveMode = RoomMode.PrivateRoom;
            ActiveRoomCode = code;
            SetState(RoomConnectionState.Connecting, $"Joining room {code}...");

            int maxPlayers = settings != null ? settings.PrivateRoomMaxPlayers : 16;

            var result = await ConnectAsync(
                sessionName: code,
                isVisible: false,
                enableCreation: false,
                maxPlayers: maxPlayers,
                sessionProperties: null);

            if (result == ConnectResult.Connected)
            {
                SetState(RoomConnectionState.InLobby, $"Joined room {code}");
            }
        }

        public async void LeaveRoom(bool returnToLobbyScene = false)
        {
            connectAttempt++;
            RoomLaunchContext.Clear();
            ResetRoster();
            // Leave the established state first, so the shutdown below is not mistaken for a lost connection.
            ActiveMode = RoomMode.None;
            ActiveRoomCode = string.Empty;
            SetState(RoomConnectionState.Idle, string.Empty);

            // Detach both now: a new connect may start while the old runner is still shutting down.
            var oldRunner = runner;
            var oldHost = runnerHost;
            runner = null;
            runnerHost = null;
            await ShutdownRunner(oldRunner, oldHost);

            if (returnToLobbyScene)
            {
                string lobbyScene = settings != null ? settings.lobbySceneName : "Lobby";
                if (Application.CanStreamedLevelBeLoaded(lobbyScene))
                {
                    SceneManager.LoadScene(lobbyScene);
                }
            }
        }

        public string GenerateRoomCode()
        {
            string alphabet = settings != null && !string.IsNullOrEmpty(settings.roomCodeAlphabet)
                ? settings.roomCodeAlphabet
                : "ABCDEFGHJKLMNPQRSTUVWXYZ";
            int len = settings != null ? Mathf.Max(4, settings.roomCodeLength) : 5;

            var sb = new StringBuilder(len);
            for (int i = 0; i < len; i++)
            {
                sb.Append(alphabet[UnityEngine.Random.Range(0, alphabet.Length)]);
            }
            return sb.ToString();
        }

        public static string NormalizeCode(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
            var sb = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = char.ToUpperInvariant(raw[i]);
                if (char.IsLetterOrDigit(c))
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        public void CopyRoomCodeToClipboard()
        {
            if (string.IsNullOrEmpty(ActiveRoomCode)) return;
            FlagBandits.UI.SystemClipboard.Copy(ActiveRoomCode);
            StatusMessage = "Code copied!";
            OnStateChanged?.Invoke();
        }

        private enum ConnectResult
        {
            Connected,
            RoomUnavailable, // full or closed, and the caller wants to try another room
            Failed,
            Cancelled
        }

        private async Task<ConnectResult> ConnectAsync(
            string sessionName,
            bool isVisible,
            bool enableCreation,
            int maxPlayers,
            Dictionary<string, SessionProperty> sessionProperties,
            bool reportRoomUnavailable = true)
        {
            int attempt = ++connectAttempt;
            int retriesLeft = settings != null ? settings.connectRetries : 2;
            float retryDelay = settings != null ? settings.connectRetryDelaySeconds : 1f;

            while (true)
            {
                var (result, failure) = await TryConnectAsync(
                    attempt, sessionName, isVisible, enableCreation, maxPlayers, sessionProperties);
                if (result != ConnectResult.Failed) return result;

                bool unavailable = failure == RoomFailure.RoomFull || failure == RoomFailure.RoomClosed;
                if (unavailable && !reportRoomUnavailable) return ConnectResult.RoomUnavailable;

                // Photon sometimes drops a new connection for no lasting reason. A quick retry normally works.
                bool canRetry = failure == RoomFailure.Other || failure == RoomFailure.TimedOut;
                if (!canRetry || retriesLeft <= 0)
                {
                    SetError(failure, DescribeFailure(failure));
                    return ConnectResult.Failed;
                }

                retriesLeft--;
                float retryAt = Time.realtimeSinceStartup + retryDelay;
                while (Time.realtimeSinceStartup < retryAt) await Task.Yield();
                if (attempt != connectAttempt) return ConnectResult.Cancelled;
            }
        }

        // One connection attempt. Reports the reason instead of showing it, so the caller can retry.
        private async Task<(ConnectResult result, RoomFailure failure)> TryConnectAsync(
            int attempt,
            string sessionName,
            bool isVisible,
            bool enableCreation,
            int maxPlayers,
            Dictionary<string, SessionProperty> sessionProperties)
        {
            if (Application.internetReachability == NetworkReachability.NotReachable)
            {
                return (ConnectResult.Failed, RoomFailure.NoInternet);
            }

            await CleanupExistingRunner();
            if (attempt != connectAttempt) return (ConnectResult.Cancelled, RoomFailure.None);
            ResetRoster();
            RoomLaunchContext.Clear(); // the match waits for the data of this room, not of the last one

            var newHost = new GameObject("RoomNetworkRunner");
            DontDestroyOnLoad(newHost);
            runnerHost = newHost;

            var newRunner = newHost.AddComponent<NetworkRunner>();
            runner = newRunner;
            runner.ProvideInput = false;

            var sceneMgr = newHost.AddComponent<NetworkSceneManagerDefault>();

            FusionAppSettings customSettings = null;
            if (PhotonAppSettings.TryGetGlobal(out var globalSettings) && globalSettings != null && globalSettings.AppSettings != null)
            {
                customSettings = globalSettings.AppSettings.GetCopy();
                if (settings != null && !string.IsNullOrEmpty(settings.fixedRegion))
                {
                    customSettings.FixedRegion = settings.fixedRegion;
                }
                if (settings != null && settings.encryptTraffic) EncryptTraffic(customSettings);
            }

            var args = new StartGameArgs
            {
                GameMode = GameMode.Shared,
                SessionName = sessionName,
                PlayerCount = maxPlayers,
                IsVisible = isVisible,
                IsOpen = true,
                EnableClientSessionCreation = enableCreation,
                SessionProperties = sessionProperties,
                CustomPhotonAppSettings = customSettings,
                SceneManager = sceneMgr
            };

            StartGameResult result = await newRunner.StartGame(args);
            if (attempt != connectAttempt)
            {
                // The player pressed cancel or started something else while this was connecting.
                await ShutdownRunner(newRunner, newHost);
                return (ConnectResult.Cancelled, RoomFailure.None);
            }

            if (!result.Ok)
            {
                Debug.LogWarning($"[RoomManager] StartGame failed: {result.ShutdownReason} {result.ErrorMessage}");
                await CleanupExistingRunner();
                if (attempt != connectAttempt) return (ConnectResult.Cancelled, RoomFailure.None);
                return (ConnectResult.Failed, ToFailure(result.ShutdownReason));
            }

            // Only the first player creates the room state. If the host left at this very moment, we can be the
            // Master Client of a room that already has one: it just has not arrived here yet.
            if (runner.IsSharedModeMasterClient && runner.LocalPlayer.PlayerId == FirstPlayerId)
            {
                EnsureRoomStateSpawned();
            }

            return (ConnectResult.Connected, RoomFailure.None);
        }

        // The first player can vanish before the room state exists. Without one a lobby would never start.
        private void ReplaceLostRoomState()
        {
            bool isMissing = State == RoomConnectionState.InLobby && runner.IsSharedModeMasterClient
                && NetworkRoomState.Active == null && !runner.IsSceneManagerBusy;
            if (!isMissing)
            {
                roomStateMissingSince = -1f;
                return;
            }

            if (roomStateMissingSince < 0f) roomStateMissingSince = Time.unscaledTime;
            if (Time.unscaledTime - roomStateMissingSince < RoomStateArrivalSeconds) return;
            roomStateMissingSince = -1f;
            EnsureRoomStateSpawned();
        }

        private static RoomFailure ToFailure(ShutdownReason reason)
        {
            if (Application.internetReachability == NetworkReachability.NotReachable) return RoomFailure.NoInternet;
            switch (reason)
            {
                case ShutdownReason.GameNotFound: return RoomFailure.RoomNotFound;
                case ShutdownReason.GameIsFull: return RoomFailure.RoomFull;
                case ShutdownReason.GameClosed: return RoomFailure.RoomClosed;
                case ShutdownReason.ConnectionTimeout:
                case ShutdownReason.OperationTimeout:
                case ShutdownReason.PhotonCloudTimeout: return RoomFailure.TimedOut;
                default: return RoomFailure.Other;
            }
        }

        // Short fallback text; the themed popups use ConnectionMessages.
        private static string DescribeFailure(RoomFailure failure)
        {
            switch (failure)
            {
                case RoomFailure.NoInternet: return "No internet connection.";
                case RoomFailure.RoomNotFound: return "Room not found. Check the code.";
                case RoomFailure.RoomFull: return "That room is full.";
                case RoomFailure.RoomClosed: return "That match has already started.";
                case RoomFailure.TimedOut: return "The connection timed out.";
                default: return "Could not connect. Please try again.";
            }
        }

        private void EnsureRoomStateSpawned()
        {
            if (NetworkRoomState.Active != null) return;

            if (roomStatePrefab == null)
            {
                Debug.LogError("[RoomManager] roomStatePrefab is not assigned! Run Flag Bandits -> Setup Lobby (Phase 7.1).");
                return;
            }

            RoomMode mode = ActiveMode;
            string code = ActiveRoomCode;
            // Without this flag Fusion destroys it together with the Lobby scene, and nobody knows the teams during the match.
            runner.Spawn(roomStatePrefab, Vector3.zero, Quaternion.identity, null, (r, obj) =>
            {
                var roomState = obj.GetComponent<NetworkRoomState>();
                if (roomState != null)
                {
                    roomState.InitializeFromMaster(mode, code);
                }
            }, NetworkSpawnFlags.DontDestroyOnLoad);
        }

        private async Task CleanupExistingRunner()
        {
            var oldRunner = runner;
            var oldHost = runnerHost;
            runner = null;
            runnerHost = null;
            await ShutdownRunner(oldRunner, oldHost);
        }

        // Never throws: leaving must always finish, even when the connection is already broken.
        private static async Task ShutdownRunner(NetworkRunner oldRunner, GameObject oldHost)
        {
            try
            {
                if (oldRunner != null && !oldRunner.IsShutdown) await oldRunner.Shutdown();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[RoomManager] Shutdown failed: {e.Message}");
            }
            if (oldHost != null) Destroy(oldHost);
        }

        public void MarkInMatch()
        {
            if (!sawWaitingRoom) JoinedRunningMatch = true;
            SetState(RoomConnectionState.InMatch, string.Empty);
        }

        private void SetState(RoomConnectionState newState, string status)
        {
            State = newState;
            StatusMessage = status;
            OnStateChanged?.Invoke();
        }

        private void SetError(RoomFailure failure, string message)
        {
            LastFailure = failure;
            LastError = message;
            StatusMessage = message;
            State = RoomConnectionState.Error;
            OnStateChanged?.Invoke();
        }

        public void ClearError()
        {
            LastError = string.Empty;
            LastFailure = RoomFailure.None;
        }

        // The values come from Photon's page for Fusion 2 "Connection Encryption". A browser uses a secure connection anyway.
        private static void EncryptTraffic(FusionAppSettings appSettings)
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            appSettings.Protocol = global::Photon.Client.ConnectionProtocol.Udp;
            appSettings.Port = 443;
            appSettings.AuthMode = global::Photon.Realtime.AuthModeOption.AuthOnceWss;
            appSettings.encryptionMode = global::Photon.Realtime.EncryptionMode.DatagramEncryptionGCM;
#endif
        }
    }
}
