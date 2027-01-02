using UnityEngine;

namespace FlagBandits.Network
{
    /// <summary>
    /// Tunable defaults and bounds for Quick Play and Private Room lobbies.
    /// Lives under Assets/_Project/Settings/RoomSettings.asset.
    /// </summary>
    [CreateAssetMenu(fileName = "RoomSettings", menuName = "Flag Bandits/Room Settings")]
    public class RoomSettings : ScriptableObject
    {
        [Header("Region & Session")]
        [Tooltip("Photon fixed region so all local dev instances share the same cluster.")]
        public string fixedRegion = "asia";

        [Tooltip("Encrypts everything between the phone and Photon. Needs Photon's DatagramEncryption plugin in the project. Browsers are always encrypted.")]
        public bool encryptTraffic = false;

        [Tooltip("Session property value used to match Quick Play rooms.")]
        public string quickPlayModeTag = "quick";

        [Tooltip("Session property value used to mark Private Rooms.")]
        public string privateModeTag = "private";

        [Header("Private Room Code")]
        [Tooltip("Number of characters in a private room code.")]
        public int roomCodeLength = 5;

        [Tooltip("Characters allowed in generated codes (I and O excluded to avoid confusion).")]
        public string roomCodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ";

        [Header("Maps")]
        [Tooltip("Scene name of the lobby / main menu scene.")]
        public string lobbySceneName = "Lobby";

        [Tooltip("Selectable map scene names (must be added to Build Settings).")]
        public string[] availableMapScenes = new[] { "Map_RuinedTown" };

        [Tooltip("Human-readable labels matching availableMapScenes.")]
        public string[] availableMapLabels = new[] { "Ruined Town" };

        [Tooltip("Largest team on each map, matching availableMapScenes. A map without an entry allows maxTeamSize.")]
        public int[] maxTeamSizePerMap = new[] { 5 };

        [Header("Match Defaults")]
        public int defaultMatchTimeMinutes = 6;
        public int defaultCapturesToWin = 3;
        [Tooltip("Quick Play team size, and the starting team size of a new Private Room.")]
        public int defaultTeamSize = 5;
        public bool defaultBotsEnabled = true;

        [Tooltip("Default bot count per team when creating a Private Room with bots enabled.")]
        public int defaultPrivateBotsPerTeam = 1;

        [Header("Host Setting Bounds")]
        public int minMatchTimeMinutes = 2;
        public int maxMatchTimeMinutes = 15;
        public int minCapturesToWin = 1;
        public int maxCapturesToWin = 10;
        public int minTeamSize = 2;
        [Tooltip("Largest team a Private Room host can pick on any map, see also maxTeamSizePerMap. NetworkRoomState.MaxPlayers must be at least twice this.")]
        public int maxTeamSize = 8;

        [Header("Lobby Start Rules")]
        [Tooltip("Minimum players required to start a private room match (bots count).")]
        public int minPlayersToStartPrivate = 2;

        [Tooltip("Minimum players required to start Quick Play (1 while bots are pending in Phase 7.2).")]
        public int minPlayersToStartQuickPlay = 1;

        [Tooltip("Countdown seconds in Quick Play lobby once at least two players are in.")]
        public float quickPlayCountdownSeconds = 3.0f;

        [Tooltip("Seconds a lone Quick Play player waits for others before starting against bots.")]
        public float quickPlaySoloWaitSeconds = 8.0f;

        [Tooltip("Fixed-name Quick Play rooms tried first so simultaneous players always meet. Extra players use random matching.")]
        public int quickPlaySharedRooms = 2;

        [Header("Joining a Running Match")]
        [Tooltip("Emergency switch. Off = a Quick Play room closes at the match start and stays closed")]
        public bool joinRunningMatches = true;

        [Tooltip("Nobody can enter for the last seconds of a match. The results screen is open again")]
        [Min(0f)] public float joinClosesBeforeEndSeconds = 60f;

        [Tooltip("Seconds a newcomer waits for the host to name their team and spawn spot. After that they pick a team themselves")]
        [Min(0f)] public float joinInfoTimeoutSeconds = 5f;

        [Header("Connection")]
        [Tooltip("Silent extra tries when Photon refuses or times out a connection, before showing the error popup.")]
        [Min(0)] public int connectRetries = 2;

        [Tooltip("Seconds between those tries.")]
        [Min(0f)] public float connectRetryDelaySeconds = 1f;

        [Header("Player Profile")]
        public string playerNamePrefsKey = "FlagBandits_PlayerName";
        public int maxPlayerNameLength = 14;

        public int ClampTimeMinutes(int value) => Mathf.Clamp(value, minMatchTimeMinutes, maxMatchTimeMinutes);
        public int ClampCaptures(int value) => Mathf.Clamp(value, minCapturesToWin, maxCapturesToWin);
        public int QuickPlayMaxPlayers => defaultTeamSize * 2;
        public int PrivateRoomMaxPlayers => maxTeamSize * 2;

        public int GetMaxTeamSize(int mapIndex)
        {
            bool hasEntry = maxTeamSizePerMap != null && mapIndex >= 0 && mapIndex < maxTeamSizePerMap.Length;
            return hasEntry ? Mathf.Clamp(maxTeamSizePerMap[mapIndex], minTeamSize, maxTeamSize) : maxTeamSize;
        }

        public int ClampTeamSize(int value, int mapIndex) => Mathf.Clamp(value, minTeamSize, GetMaxTeamSize(mapIndex));

        public int ClampMapIndex(int index)
        {
            if (availableMapScenes == null || availableMapScenes.Length == 0) return 0;
            return Mathf.Clamp(index, 0, availableMapScenes.Length - 1);
        }

        public string GetMapSceneName(int index)
        {
            if (availableMapScenes == null || availableMapScenes.Length == 0) return "Map_RuinedTown";
            return availableMapScenes[ClampMapIndex(index)];
        }

        public string GetMapLabel(int index)
        {
            if (availableMapLabels != null && availableMapLabels.Length > 0)
            {
                return availableMapLabels[Mathf.Clamp(index, 0, availableMapLabels.Length - 1)];
            }
            return GetMapSceneName(index);
        }
    }
}
