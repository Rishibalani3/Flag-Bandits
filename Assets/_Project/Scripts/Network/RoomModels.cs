using Fusion;
using FlagBandits.Gameplay;

namespace FlagBandits.Network
{
    public enum RoomMode
    {
        None = 0,
        QuickPlay = 1,
        PrivateRoom = 2
    }

    /// <summary>Why joining or staying in a room failed. The UI turns this into a friendly message.</summary>
    public enum RoomFailure
    {
        None = 0,
        NoInternet = 1,
        RoomNotFound = 2,
        RoomFull = 3,
        RoomClosed = 4,
        TimedOut = 5,
        ConnectionLost = 6,
        InvalidCode = 7,
        Other = 8
    }

    public struct LobbyPlayerInfo : INetworkStruct
    {
        public NetworkString<_16> PlayerName;
        public Team AssignedTeam;
        public NetworkBool IsReady;
        public NetworkBool IsHost;
        /// <summary>Badge item network number, 0 = none.</summary>
        public int Badge;
        /// <summary>Own place in the team (0 = first). Nobody else in the team has the same one.</summary>
        public int TeamSlot;
    }

    public struct MatchConfig
    {
        public int MatchDurationSeconds;
        public int ScoreToWin;
        public int TeamSize;
        public bool BotsEnabled;
        public int BotsTeamA;
        public int BotsTeamB;
        public int MapIndex;
        public string RoomCode;
        public RoomMode Mode;

        public int MaxPlayers => TeamSize * 2;
        public int TotalBots => BotsEnabled ? (BotsTeamA + BotsTeamB) : 0;
    }

    /// <summary>
    /// Carries the active Fusion session config and local player team selection
    /// from the Lobby scene into the loaded map scene.
    /// </summary>
    public static class RoomLaunchContext
    {
        public static bool HasActiveSession { get; private set; }
        public static MatchConfig ActiveConfig { get; private set; }
        public static Team LocalAssignedTeam { get; private set; } = Team.None;
        /// <summary>This player's place in their team (0 = first), or -1 when unknown. Picks a free spawn point.</summary>
        public static int LocalTeamSlot { get; private set; } = -1;
        public static string LocalPlayerName { get; private set; } = "Bandit";

        public static void SetActive(MatchConfig config, Team localTeam, int teamSlot, string playerName)
        {
            LocalTeamSlot = teamSlot;
            HasActiveSession = true;
            ActiveConfig = config;
            LocalAssignedTeam = localTeam;
            if (!string.IsNullOrWhiteSpace(playerName))
            {
                LocalPlayerName = playerName.Trim();
            }
        }

        public static void Clear()
        {
            HasActiveSession = false;
            ActiveConfig = default;
            LocalAssignedTeam = Team.None;
            LocalTeamSlot = -1;
        }
    }
}
