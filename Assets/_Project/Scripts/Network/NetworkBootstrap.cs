using UnityEngine;
using System.Linq;
using System.Threading.Tasks;
using Fusion;
using Fusion.Photon.Realtime;
using FlagBandits.Gameplay;
using FlagBandits.Bots;
using FlagBandits.Vehicles;

namespace FlagBandits.Network
{
    /// <summary>
    /// Starts Photon Fusion 2 in Shared Mode, joins a fixed dev room,
    /// assigns player team, and spawns this client's player at team base.
    /// </summary>
    public class NetworkBootstrap : MonoBehaviour
    {
        [SerializeField] private NetworkObject playerPrefab;
        [SerializeField] private NetworkObject matchManagerPrefab;
        [SerializeField] private NetworkObject flagBluePrefab;
        [SerializeField] private NetworkObject flagRedPrefab;
        [SerializeField] private NetworkObject pickupPrefab;
        [SerializeField] private NetworkObject doorPrefab;
        [SerializeField] private NetworkObject mortarPrefab;
        [SerializeField] private NetworkObject buggyPrefab;
        [SerializeField] private NetworkObject gadgetsPrefab;
        [SerializeField] private NetworkObject botPrefab;
        [SerializeField] private BotSettings botSettings;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private string sessionName = "dev-room";
        [SerializeField] private string fixedRegion = "asia";
        [SerializeField] private int maxPlayers = 10;
        [SerializeField] private float spawnSpacing = 3f;

        [Header("Debug UI")]
        [SerializeField] private bool showDebugUI = true;

        private NetworkRunner runner;
        private Team localTeam = Team.None;
        private bool hasLocalTeam = false;

        private const float MapCheckInterval = 1f;
        private bool isMapWatched;
        private bool isBuildingMap;
        private bool wasMaster;
        private float nextMapCheckTime;

        private async void Start()
        {
            if (playerPrefab == null)
            {
                Debug.LogError("[NetworkBootstrap] Player prefab not assigned.");
                return;
            }

            if (RoomManager.ActiveRunner != null && RoomManager.ActiveRunner.IsRunning)
            {
                runner = RoomManager.ActiveRunner;
                if (runner.SessionInfo.IsValid && !string.IsNullOrEmpty(runner.SessionInfo.Name))
                {
                    sessionName = runner.SessionInfo.Name;
                }
                Debug.Log($"[NetworkBootstrap] Reusing active Lobby runner for session '{sessionName}' (MasterClient: {runner.IsSharedModeMasterClient})");

                // Wait for Fusion's scene transition to finish before spawning networked prefabs.
                float waitElapsed = 0f;
                while (runner != null && runner.IsRunning && runner.SceneManager != null && runner.SceneManager.IsBusy && waitElapsed < 5f)
                {
                    await Task.Yield();
                    waitElapsed += Time.unscaledDeltaTime;
                }
                await Task.Yield();

                if (runner == null || !runner.IsRunning) return;
                if (RoomManager.Instance != null)
                {
                    RoomManager.Instance.MarkInMatch();
                }
                await WaitForRoomAnswer();
                // The player can leave during the wait. The old runner then still runs for a moment.
                if (this == null || runner == null || !runner.IsRunning || RoomManager.ActiveRunner != runner) return;
            }
            else
            {
                runner = gameObject.AddComponent<NetworkRunner>();
                runner.ProvideInput = false;

                FusionAppSettings customSettings = null;
                if (PhotonAppSettings.TryGetGlobal(out var globalSettings) && globalSettings != null && globalSettings.AppSettings != null)
                {
                    customSettings = globalSettings.AppSettings.GetCopy();
                    if (!string.IsNullOrEmpty(fixedRegion))
                    {
                        customSettings.FixedRegion = fixedRegion;
                    }
                }

                var result = await runner.StartGame(new StartGameArgs
                {
                    GameMode = GameMode.Shared,
                    SessionName = sessionName,
                    PlayerCount = maxPlayers,
                    CustomPhotonAppSettings = customSettings,
                    SceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>()
                });

                if (!result.Ok)
                {
                    Debug.LogError($"[NetworkBootstrap] StartGame failed: {result.ShutdownReason} {result.ErrorMessage}");
                    return;
                }

                string regionInfo = runner.SessionInfo.IsValid ? runner.SessionInfo.Region : fixedRegion;
                Debug.Log($"[NetworkBootstrap] Joined '{sessionName}' (Region: {regionInfo}) as {runner.LocalPlayer} (MasterClient: {runner.IsSharedModeMasterClient})");
            }

            WeaponDrops.SetPrefab(pickupPrefab);

            if (runner.IsSharedModeMasterClient)
            {
                await BuildMapObjects();
            }

            if (runner == null || !runner.IsRunning) return;
            await SpawnLocalPlayer();
            if (this == null || runner == null || !runner.IsRunning) return;
            StartBotManager();
            TellLateJoiner();
            wasMaster = runner.IsSharedModeMasterClient;
            isMapWatched = true;
        }

        private static void TellLateJoiner()
        {
            NetworkMatchManager match = NetworkMatchManager.Instance;
            bool isPlaying = match != null && match.Object != null && match.Object.IsValid && match.State == MatchState.Playing;
            if (isPlaying && RoomManager.Instance != null && RoomManager.Instance.JoinedRunningMatch)
            {
                FlagBandits.UI.ConnectionMessages.ShowJoinedRunningMatch();
            }
        }

        // The host can leave before everything on the map exists. Whoever becomes host next then finishes it.
        private void Update()
        {
            if (!isMapWatched || isBuildingMap || Time.unscaledTime < nextMapCheckTime) return;
            nextMapCheckTime = Time.unscaledTime + MapCheckInterval;
            if (runner == null || !runner.IsRunning) return;

            // A new host waits one check, until Fusion has handed everything over.
            bool isMaster = runner.IsSharedModeMasterClient;
            bool isSettled = isMaster && wasMaster;
            wasMaster = isMaster;
            if (isSettled && NetworkRoomState.Active != null && !NetworkRoomState.Active.MapReady) _ = BuildMapObjects();
        }

        // In a normal start the answer is already here. Someone who joins a running match gets their team,
        // spawn spot and match settings from the host now.
        private static async Task WaitForRoomAnswer()
        {
            RoomSettings settings = RoomManager.Instance != null ? RoomManager.Instance.Settings : null;
            float giveUpAt = Time.realtimeSinceStartup + (settings != null ? settings.joinInfoTimeoutSeconds : 5f);
            while (!RoomLaunchContext.HasActiveSession && Time.realtimeSinceStartup < giveUpAt)
            {
                if (RoomManager.ActiveRunner == null || !RoomManager.ActiveRunner.IsRunning) return;
                await Task.Yield();
            }
            if (!RoomLaunchContext.HasActiveSession) Debug.LogWarning("[NetworkBootstrap] No answer from the host. Picking a team without it.");
        }

        private async Task BuildMapObjects()
        {
            if (NetworkRoomState.Active != null && NetworkRoomState.Active.MapReady) return;

            isBuildingMap = true;
            try
            {
                await EnsureMatchManagerSpawned();
                await EnsureFlagsSpawned();
                await EnsurePickupsSpawned();
                await EnsureDoorsSpawned();
                await EnsureMortarSpawned();
                await EnsureBuggiesSpawned();
                await EnsureGadgetsSpawned();
            }
            finally
            {
                isBuildingMap = false;
            }
            if (NetworkRoomState.Active != null) NetworkRoomState.Active.MarkMapReady();
        }

        // Runs on every client so a new Master Client can keep the teams balanced.
        private void StartBotManager()
        {
            if (this == null || runner == null || !runner.IsRunning) return;
            if (botPrefab == null || botSettings == null) return;
            gameObject.AddComponent<BotManager>().Initialize(runner, botPrefab, botSettings);
        }

        private async Task EnsureMatchManagerSpawned()
        {
            if (NetworkMatchManager.Instance != null) return;
            if (matchManagerPrefab == null)
            {
                Debug.LogWarning("[NetworkBootstrap] MatchManager prefab is not assigned.");
                return;
            }

            await runner.SpawnAsync(matchManagerPrefab, Vector3.zero, Quaternion.identity, null);
        }

        private async Task EnsureFlagsSpawned()
        {
            var zones = FindObjectsByType<TeamBaseZone>(FindObjectsSortMode.None);
            await SpawnFlagForTeamIfMissing(Team.TeamA, flagBluePrefab, zones, 0);
            await SpawnFlagForTeamIfMissing(Team.TeamB, flagRedPrefab, zones, 1);
        }

        private async Task SpawnFlagForTeamIfMissing(Team team, NetworkObject prefab, TeamBaseZone[] zones, int fallbackSpawnIndex)
        {
            if (prefab == null)
            {
                Debug.LogWarning($"[NetworkBootstrap] Flag prefab for {team} is not assigned.");
                return;
            }

            if (NetworkFlag.FindFlag(team) != null)
            {
                return;
            }

            Vector3 pos = Vector3.zero;
            Quaternion rot = Quaternion.identity;
            bool foundBase = false;

            for (int i = 0; i < zones.Length; i++)
            {
                if (zones[i] != null && zones[i].Team == team)
                {
                    pos = zones[i].FlagPedestal.position;
                    rot = zones[i].FlagPedestal.rotation;
                    foundBase = true;
                    break;
                }
            }

            if (!foundBase && spawnPoints != null && fallbackSpawnIndex < spawnPoints.Length && spawnPoints[fallbackSpawnIndex] != null)
            {
                pos = spawnPoints[fallbackSpawnIndex].position;
                pos.y = 0f;
                rot = spawnPoints[fallbackSpawnIndex].rotation;
            }

            await runner.SpawnAsync(prefab, pos, rot, null);
        }

        private async Task EnsurePickupsSpawned()
        {
            var markers = FindObjectsByType<PickupSpawnPoint>(FindObjectsSortMode.None);
            if (markers == null || markers.Length == 0) return;

            if (pickupPrefab == null)
            {
                Debug.LogWarning("[NetworkBootstrap] PickupSpawnPoints found in scene, but pickupPrefab is not assigned.");
                return;
            }

            var existingPickups = NetworkPickup.ActivePickups;
            for (int i = 0; i < markers.Length; i++)
            {
                var marker = markers[i];
                if (marker == null) continue;

                Vector3 pos = marker.transform.position;
                bool alreadyExists = false;
                for (int j = 0; j < existingPickups.Count; j++)
                {
                    var p = existingPickups[j];
                    if (p != null && p.Object != null && p.Object.IsValid && Vector3.SqrMagnitude(p.AnchorPosition - pos) < 0.25f)
                    {
                        alreadyExists = true;
                        break;
                    }
                }
                if (alreadyExists) continue;

                PickupType kind = marker.PickupType;
                await runner.SpawnAsync(pickupPrefab, pos, marker.transform.rotation, null, (r, obj) =>
                {
                    var pickup = obj.GetComponent<NetworkPickup>();
                    if (pickup != null)
                    {
                        pickup.InitializeFromMaster(kind, pos);
                    }
                });
            }
        }

        private async Task EnsureDoorsSpawned()
        {
            var markers = FindObjectsByType<DoorSpawnPoint>(FindObjectsSortMode.None);
            if (markers == null || markers.Length == 0) return;

            if (doorPrefab == null)
            {
                Debug.LogWarning("[NetworkBootstrap] DoorSpawnPoints found in scene, but doorPrefab is not assigned.");
                return;
            }

            var existingDoors = NetworkDoor.ActiveDoors;
            for (int i = 0; i < markers.Length; i++)
            {
                var marker = markers[i];
                if (marker == null) continue;

                Vector3 pos = marker.transform.position;
                bool alreadyExists = false;
                for (int j = 0; j < existingDoors.Count; j++)
                {
                    var d = existingDoors[j];
                    if (d != null && d.Object != null && d.Object.IsValid && Vector3.SqrMagnitude(d.AnchorPosition - pos) < 0.25f)
                    {
                        alreadyExists = true;
                        break;
                    }
                }
                if (alreadyExists) continue;

                string doorId = marker.DoorId;
                await runner.SpawnAsync(doorPrefab, pos, marker.transform.rotation, null, (r, obj) =>
                {
                    var door = obj.GetComponent<NetworkDoor>();
                    if (door != null)
                    {
                        door.InitializeFromMaster(doorId, pos);
                    }
                });
            }
        }

        private async Task EnsureMortarSpawned()
        {
            var marker = FindAnyObjectByType<MortarSpawnPoint>();
            if (marker == null) return;

            if (mortarPrefab == null)
            {
                Debug.LogWarning("[NetworkBootstrap] MortarSpawnPoint found in scene, but mortarPrefab is not assigned.");
                return;
            }

            if (NetworkMortar.Instance != null && NetworkMortar.Instance.Object != null && NetworkMortar.Instance.Object.IsValid)
            {
                return;
            }

            Vector3 basePos = marker.GetMortarBasePosition();
            await runner.SpawnAsync(mortarPrefab, basePos, marker.transform.rotation, null, (r, obj) =>
            {
                var mortar = obj.GetComponent<NetworkMortar>();
                if (mortar != null)
                {
                    mortar.InitializeFromMaster(basePos);
                }
            });
        }

        private async Task EnsureBuggiesSpawned()
        {
            var bays = FindObjectsByType<VehicleBay>(FindObjectsSortMode.None);
            if (bays.Length == 0) return;

            if (buggyPrefab == null)
            {
                Debug.LogWarning("[NetworkBootstrap] VehicleBays found in scene, but buggyPrefab is not assigned.");
                return;
            }
            if (NetworkBuggy.ActiveBuggies.Count > 0) return;

            int teamSize = RoomLaunchContext.HasActiveSession ? RoomLaunchContext.ActiveConfig.TeamSize : 0;
            bool isBigRoom = teamSize >= buggyPrefab.GetComponent<NetworkBuggy>().Settings.thirdBuggyMinTeamSize;
            foreach (var bay in bays)
            {
                if (bay.OnlyForBigTeams && !isBigRoom) continue;
                Vector3 position = bay.transform.position;
                Quaternion rotation = bay.transform.rotation;
                await runner.SpawnAsync(buggyPrefab, position, rotation, null, (r, obj) =>
                {
                    obj.GetComponent<NetworkBuggy>().InitializeFromMaster(position, rotation.eulerAngles.y);
                });
            }
        }

        // One object keeps the pads, mines and oil of the whole map.
        private async Task EnsureGadgetsSpawned()
        {
            if (gadgetsPrefab == null || MapGadgets.Instance != null || FindAnyObjectByType<GadgetPad>() == null) return;
            await runner.SpawnAsync(gadgetsPrefab, Vector3.zero, Quaternion.identity, null);
        }

        // Without a lobby, or when the host gave no answer in time.
        private async Task<(Team team, int slot)> PickTeamAlone()
        {
            // Wait briefly for existing remote players to replicate if joining an active room
            int otherPlayersExpected = Mathf.Max(0, runner.ActivePlayers.Count() - 1);
            float waited = 0f;
            while (otherPlayersExpected > 0 && waited < 0.5f)
            {
                int existing = FindObjectsByType<NetworkPlayer>(FindObjectsSortMode.None).Count(p => !p.IsBot);
                if (existing >= otherPlayersExpected) break;
                float retryAt = Time.realtimeSinceStartup + 0.05f;
                while (Time.realtimeSinceStartup < retryAt) await Task.Yield(); // Task.Delay freezes a web build
                waited += 0.05f;
            }

            int teamACount = 0;
            int teamBCount = 0;
            foreach (var p in FindObjectsByType<NetworkPlayer>(FindObjectsSortMode.None))
            {
                if (p == null || p.IsBot || p.Object == null || !p.Object.IsValid) continue;
                if (p.PlayerTeam == Team.TeamA) teamACount++;
                else if (p.PlayerTeam == Team.TeamB) teamBCount++;
            }

            Team team;
            if (teamACount != teamBCount)
            {
                team = (teamACount < teamBCount) ? Team.TeamA : Team.TeamB;
            }
            else
            {
                // Equal or empty room: alternate by PlayerId (Player 1 -> Team A, Player 2 -> Team B)
                team = (runner.LocalPlayer.PlayerId % 2 == 1) ? Team.TeamA : Team.TeamB;
            }
            return (team, team == Team.TeamA ? teamACount : teamBCount);
        }

        private async Task SpawnLocalPlayer()
        {
            Team assignedTeam = RoomLaunchContext.LocalAssignedTeam;
            int teamSlot = RoomLaunchContext.LocalTeamSlot;
            if (!RoomLaunchContext.HasActiveSession || assignedTeam == Team.None)
            {
                (assignedTeam, teamSlot) = await PickTeamAlone();
                if (this == null || runner == null || !runner.IsRunning) return;
            }

            localTeam = assignedTeam;
            hasLocalTeam = true;

            Vector3 pos = Vector3.zero;
            Quaternion rot = Quaternion.identity;
            bool foundTeamSpawn = false;

            foreach (var zone in FindObjectsByType<TeamBaseZone>(FindObjectsSortMode.None))
            {
                if (zone != null && zone.Team == assignedTeam)
                {
                    zone.GetSpawnPose(teamSlot, out pos, out rot);
                    foundTeamSpawn = true;
                    break;
                }
            }

            if (!foundTeamSpawn)
            {
                if (spawnPoints != null && spawnPoints.Length > 0)
                {
                    // Index 0 = Team A Base (SpawnPoint_A), Index 1 = Team B Base (SpawnPoint_B)
                    int index = (assignedTeam == Team.TeamA) ? 0 : 1;
                    if (index >= spawnPoints.Length) index = 0;
                    pos = spawnPoints[index].position;
                    rot = spawnPoints[index].rotation;
                }
                else
                {
                    int slot = runner.LocalPlayer.PlayerId % 10;
                    pos = Vector3.up + Vector3.right * (slot * spawnSpacing);
                    rot = Quaternion.identity;
                }
            }

            await runner.SpawnAsync(playerPrefab, pos, rot, runner.LocalPlayer, (r, obj) =>
            {
                var netPlayer = obj.GetComponent<NetworkPlayer>();
                if (netPlayer != null)
                {
                    netPlayer.PlayerTeam = assignedTeam;
                }

                var pm = obj.GetComponent<FlagBandits.Player.PlayerMovement>();
                if (pm != null)
                {
                    pm.SetSpawnPoint(pos, rot);
                }
            });
        }

        private void OnGUI()
        {
            if (FlagBandits.UI.HudEvents.IsGameHudActive || !showDebugUI || runner == null) return;

            var richStyle = new GUIStyle(GUI.skin.label) { richText = true };
            string regionStr = runner.SessionInfo.IsValid ? runner.SessionInfo.Region : fixedRegion;

            GUILayout.BeginArea(new Rect(10, 10, 340, 140));
            GUILayout.Label($"<b>Session:</b> {sessionName} ({regionStr})", richStyle);
            GUILayout.Label($"<b>Player:</b> {runner.LocalPlayer}");

            if (!hasLocalTeam)
            {
                GUILayout.Label("<b>Your Team:</b> Connecting...", richStyle);
            }
            else
            {
                string teamColorHex = localTeam == Team.TeamA ? "#4da6ff" : "#ff5555";
                string teamTitle = localTeam == Team.TeamA ? "Team A (Blue)" : "Team B (Red)";
                GUILayout.Label($"<b>Your Team:</b> <color={teamColorHex}><b>{teamTitle}</b></color>", richStyle);
            }

            GUILayout.Label($"<b>Players in room:</b> {runner.ActivePlayers.Count()}");
            GUILayout.Label($"<b>Master Client:</b> {runner.IsSharedModeMasterClient}");
            GUILayout.EndArea();
        }
    }
}
