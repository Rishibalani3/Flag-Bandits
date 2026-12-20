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

    public struct LobbyPlayerInfo : INetworkStruct
    {
        public NetworkString<_16> PlayerName;
        public Team AssignedTeam;
        public NetworkBool IsReady;
        public NetworkBool IsHost;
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
        public static string LocalPlayerName { get; private set; } = "Bandit";

        public static void SetActive(MatchConfig config, Team localTeam, string playerName)
        {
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
        }
    }
}
