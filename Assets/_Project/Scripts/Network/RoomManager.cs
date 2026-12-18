using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Fusion;
using Fusion.Photon.Realtime;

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

        public event Action OnStateChanged;

        private NetworkRunner runner;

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

            ClearError();
            ActiveMode = RoomMode.QuickPlay;
            ActiveRoomCode = string.Empty;
            SetState(RoomConnectionState.Connecting, "Finding players...");

            int maxPlayers = settings != null ? settings.defaultTeamSize * 2 : 10;
            string modeTag = settings != null ? settings.quickPlayModeTag : "quick";

            var sessionProps = new Dictionary<string, SessionProperty>
            {
                { "mode", modeTag }
            };

            bool ok = await ConnectAsync(
                sessionName: null, // Fusion Shared Mode auto-matches an open session or creates one.
                isVisible: true,
                enableCreation: true,
                maxPlayers: maxPlayers,
                sessionProperties: sessionProps);

            if (ok)
            {
                ActiveRoomCode = runner.SessionInfo.IsValid ? runner.SessionInfo.Name : string.Empty;
                SetState(RoomConnectionState.InLobby, "Match found! Starting soon...");
            }
        }

        public async void CreatePrivateRoom()
        {
            if (State == RoomConnectionState.Connecting) return;

            ClearError();
            string code = GenerateRoomCode();
            ActiveMode = RoomMode.PrivateRoom;
            ActiveRoomCode = code;
            SetState(RoomConnectionState.Connecting, $"Creating room {code}...");

            int maxPlayers = settings != null ? settings.defaultTeamSize * 2 : 10;
            string modeTag = settings != null ? settings.privateModeTag : "private";

            var sessionProps = new Dictionary<string, SessionProperty>
            {
                { "mode", modeTag }
            };

            bool ok = await ConnectAsync(
                sessionName: code,
                isVisible: false,
                enableCreation: true,
                maxPlayers: maxPlayers,
                sessionProperties: sessionProps);

            if (ok)
            {
                SetState(RoomConnectionState.InLobby, $"Room {code} ready");
            }
        }

        public async void JoinPrivateRoom(string rawCode)
        {
            if (State == RoomConnectionState.Connecting) return;

            ClearError();
            string code = NormalizeCode(rawCode);
            int expectedLen = settings != null ? settings.roomCodeLength : 5;
            if (code.Length != expectedLen)
            {
                SetError($"Enter a {expectedLen}-letter room code.");
                return;
            }

            ActiveMode = RoomMode.PrivateRoom;
            ActiveRoomCode = code;
            SetState(RoomConnectionState.Connecting, $"Joining room {code}...");

            int maxPlayers = settings != null ? settings.defaultTeamSize * 2 : 10;

            bool ok = await ConnectAsync(
                sessionName: code,
                isVisible: false,
                enableCreation: false,
                maxPlayers: maxPlayers,
                sessionProperties: null);

            if (ok)
            {
                SetState(RoomConnectionState.InLobby, $"Joined room {code}");
            }
        }

        public async void LeaveRoom(bool returnToLobbyScene = false)
        {
            RoomLaunchContext.Clear();

            if (runner != null)
            {
                var toShutdown = runner;
                runner = null;
                await toShutdown.Shutdown();
                if (toShutdown != null)
                {
                    Destroy(toShutdown);
                }
            }

            var sceneMgr = GetComponent<NetworkSceneManagerDefault>();
            if (sceneMgr != null)
            {
                Destroy(sceneMgr);
            }

            ActiveMode = RoomMode.None;
            ActiveRoomCode = string.Empty;
            SetState(RoomConnectionState.Idle, string.Empty);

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
            GUIUtility.systemCopyBuffer = ActiveRoomCode;
            StatusMessage = "Code copied!";
            OnStateChanged?.Invoke();
        }

        private async Task<bool> ConnectAsync(
            string sessionName,
            bool isVisible,
            bool enableCreation,
            int maxPlayers,
            Dictionary<string, SessionProperty> sessionProperties)
        {
            await CleanupExistingRunner();

            runner = gameObject.AddComponent<NetworkRunner>();
            runner.ProvideInput = false;

            var sceneMgr = gameObject.GetComponent<NetworkSceneManagerDefault>();
            if (sceneMgr == null)
            {
                sceneMgr = gameObject.AddComponent<NetworkSceneManagerDefault>();
            }

            FusionAppSettings customSettings = null;
            if (PhotonAppSettings.TryGetGlobal(out var globalSettings) && globalSettings != null && globalSettings.AppSettings != null)
            {
                customSettings = globalSettings.AppSettings.GetCopy();
                if (settings != null && !string.IsNullOrEmpty(settings.fixedRegion))
                {
                    customSettings.FixedRegion = settings.fixedRegion;
                }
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

            StartGameResult result = await runner.StartGame(args);
            if (!result.Ok)
            {
                Debug.LogWarning($"[RoomManager] StartGame failed: {result.ShutdownReason} {result.ErrorMessage}");
                await CleanupExistingRunner();

                string friendly = result.ShutdownReason == ShutdownReason.GameNotFound
                    ? "Room not found. Check the 5-letter code."
                    : $"Connection failed: {result.ShutdownReason}";
                SetError(friendly);
                return false;
            }

            if (runner.IsSharedModeMasterClient)
            {
                EnsureRoomStateSpawned();
            }

            return true;
        }

        private void EnsureRoomStateSpawned()
        {
            if (NetworkRoomState.Instance != null && NetworkRoomState.Instance.Object != null && NetworkRoomState.Instance.Object.IsValid)
            {
                return;
            }

            if (roomStatePrefab == null)
            {
                Debug.LogError("[RoomManager] roomStatePrefab is not assigned! Run Flag Bandits -> Setup Lobby (Phase 7.1).");
                return;
            }

            RoomMode mode = ActiveMode;
            string code = ActiveRoomCode;
            runner.Spawn(roomStatePrefab, Vector3.zero, Quaternion.identity, null, (r, obj) =>
            {
                var roomState = obj.GetComponent<NetworkRoomState>();
                if (roomState != null)
                {
                    roomState.InitializeFromMaster(mode, code);
                }
            });
        }

        private async Task CleanupExistingRunner()
        {
            if (runner != null)
            {
                var old = runner;
                runner = null;
                await old.Shutdown();
                if (old != null) Destroy(old);
            }
        }

        public void MarkInMatch()
        {
            SetState(RoomConnectionState.InMatch, string.Empty);
        }

        private void SetState(RoomConnectionState newState, string status)
        {
            State = newState;
            StatusMessage = status;
            OnStateChanged?.Invoke();
        }

        private void SetError(string message)
        {
            LastError = message;
            StatusMessage = message;
            State = RoomConnectionState.Error;
            OnStateChanged?.Invoke();
        }

        public void ClearError()
        {
            LastError = string.Empty;
        }
    }
}
