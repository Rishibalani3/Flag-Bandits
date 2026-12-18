using UnityEngine;
using Fusion;
using FlagBandits.Gameplay;

namespace FlagBandits.Network
{
    /// <summary>
    /// Lightweight functional lobby harness for Phase 7.1 testing (Quick Play,
    /// Private 5-letter room codes, host settings, team swap, ready/start).
    /// Will be replaced by the full uGUI menus from docs/design/UI_DESIGN.md in Phase 8b.
    /// </summary>
    public class LobbyDebugUI : MonoBehaviour
    {
        private string nameInput = string.Empty;
        private string codeInput = string.Empty;
        private bool initializedName = false;

        private void OnGUI()
        {
            var mgr = RoomManager.Instance;
            if (mgr == null)
            {
                GUILayout.Label("RoomManager not found. Run Flag Bandits -> Setup Lobby (Phase 7.1).");
                return;
            }

            if (!initializedName)
            {
                nameInput = mgr.PlayerName;
                initializedName = true;
            }

            // Full-screen dim backdrop matching UITheme bg (#1B1F3B)
            GUI.color = new Color32(0x1B, 0x1F, 0x3B, 0xFF);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float panelW = Mathf.Min(760f, Screen.width - 40f);
            float panelH = Mathf.Min(560f, Screen.height - 40f);
            var rect = new Rect((Screen.width - panelW) * 0.5f, (Screen.height - panelH) * 0.5f, panelW, panelH);

            GUILayout.BeginArea(rect, GUI.skin.box);
            GUILayout.Space(8);

            var titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            GUILayout.Label("FLAG BANDITS — LOBBY (Phase 7.1 Test UI)", titleStyle);
            GUILayout.Space(8);

            if (mgr.State == RoomConnectionState.Idle || mgr.State == RoomConnectionState.Error)
            {
                DrawMainMenu(mgr);
            }
            else if (mgr.State == RoomConnectionState.Connecting)
            {
                DrawConnecting(mgr);
            }
            else if (mgr.State == RoomConnectionState.InLobby)
            {
                DrawInLobby(mgr);
            }

            GUILayout.EndArea();
        }

        private void DrawMainMenu(RoomManager mgr)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Player Name:", GUILayout.Width(110));
            nameInput = GUILayout.TextField(nameInput, 14, GUILayout.Width(220));
            if (GUILayout.Button("Save", GUILayout.Width(80)))
            {
                mgr.SetPlayerName(nameInput);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(16);

            if (GUILayout.Button("QUICK PLAY (Auto-match)", GUILayout.Height(48)))
            {
                mgr.SetPlayerName(nameInput);
                mgr.StartQuickPlay();
            }

            GUILayout.Space(16);
            GUILayout.Label("PRIVATE ROOM", GUI.skin.box);
            GUILayout.Space(6);

            if (GUILayout.Button("CREATE PRIVATE ROOM (5-Letter Code)", GUILayout.Height(40)))
            {
                mgr.SetPlayerName(nameInput);
                mgr.CreatePrivateRoom();
            }

            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Join Code:", GUILayout.Width(90));
            codeInput = RoomManager.NormalizeCode(GUILayout.TextField(codeInput, 5, GUILayout.Width(140)));
            if (GUILayout.Button("JOIN ROOM", GUILayout.Height(32), GUILayout.Width(140)))
            {
                mgr.SetPlayerName(nameInput);
                mgr.JoinPrivateRoom(codeInput);
            }
            GUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(mgr.LastError))
            {
                GUILayout.Space(12);
                var errStyle = new GUIStyle(GUI.skin.label) { richText = true };
                GUILayout.Label($"<color=#ff4d5e><b>{mgr.LastError}</b></color>", errStyle);
            }
        }

        private void DrawConnecting(RoomManager mgr)
        {
            GUILayout.Space(40);
            var style = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
            GUILayout.Label(string.IsNullOrEmpty(mgr.StatusMessage) ? "Connecting..." : mgr.StatusMessage, style);
            GUILayout.Space(24);
            if (GUILayout.Button("CANCEL", GUILayout.Height(36)))
            {
                mgr.LeaveRoom(false);
            }
        }

        private void DrawInLobby(RoomManager mgr)
        {
            var room = NetworkRoomState.Instance;
            if (room == null || room.Object == null || !room.Object.IsValid)
            {
                GUILayout.Label("Syncing room state...");
                if (GUILayout.Button("Leave")) mgr.LeaveRoom(false);
                return;
            }

            var runner = RoomManager.ActiveRunner;
            bool isHost = runner != null && runner.IsSharedModeMasterClient;
            var rich = new GUIStyle(GUI.skin.label) { richText = true };

            // Header bar
            GUILayout.BeginHorizontal();
            string modeLabel = room.Mode == RoomMode.QuickPlay ? "QUICK PLAY" : $"PRIVATE CODE: <b>{room.RoomCode}</b>";
            GUILayout.Label(modeLabel, rich);
            if (room.Mode == RoomMode.PrivateRoom && GUILayout.Button("Copy Code", GUILayout.Width(95)))
            {
                mgr.CopyRoomCodeToClipboard();
            }
            if (GUILayout.Button("Leave", GUILayout.Width(80)))
            {
                mgr.LeaveRoom(false);
                GUILayout.EndHorizontal();
                return;
            }
            GUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(mgr.StatusMessage))
            {
                GUILayout.Label($"<color=#b8c0e0>{mgr.StatusMessage}</color>", rich);
            }

            if (room.Mode == RoomMode.QuickPlay)
            {
                float rem = room.GetQuickPlayRemainingSeconds();
                GUILayout.Space(12);
                GUILayout.Label($"<b>Starting match in {rem:F1}s...</b>  (Players: {room.GetPlayerCount()})", rich);
                GUILayout.Space(8);
            }

            GUILayout.Space(8);

            // Team Columns
            GUILayout.BeginHorizontal();
            DrawTeamColumn(room, Team.TeamA, "BLUE ◆", "#2D8CFF");
            GUILayout.Space(12);
            DrawTeamColumn(room, Team.TeamB, "ORANGE ▲", "#FF8A1F");
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            if (GUILayout.Button("⇄ Swap Team", GUILayout.Height(30), GUILayout.Width(160)))
            {
                room.RequestSwapTeam();
            }

            // Host settings (Private Room)
            if (room.Mode == RoomMode.PrivateRoom)
            {
                GUILayout.Space(10);
                DrawHostSettings(room, isHost, rich);
                GUILayout.Space(12);
                DrawPrivateActions(room, runner, isHost, rich);
            }
        }

        private void DrawTeamColumn(NetworkRoomState room, Team team, string header, string hexColor)
        {
            var rich = new GUIStyle(GUI.skin.label) { richText = true };
            GUILayout.BeginVertical(GUI.skin.box, GUILayout.MinHeight(140));
            GUILayout.Label($"<color={hexColor}><b>{header}</b></color>", rich);

            int count = 0;
            foreach (var kvp in room.Players)
            {
                if (kvp.Value.AssignedTeam != team) continue;
                count++;
                string hostTag = kvp.Value.IsHost ? " [HOST]" : "";
                string readyTag = kvp.Value.IsReady ? "<color=#3DDC84>✓</color>" : "<color=#b8c0e0>...</color>";
                GUILayout.Label($"{readyTag} {kvp.Value.PlayerName}{hostTag}", rich);
            }

            if (count == 0)
            {
                GUILayout.Label("<color=#b8c0e0>(empty)</color>", rich);
            }
            GUILayout.EndVertical();
        }

        private void DrawHostSettings(NetworkRoomState room, bool isHost, GUIStyle rich)
        {
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label(isHost ? "<b>Host Settings (Editable)</b>" : "<b>Host Settings (Read-only)</b>", rich);

            int timeMin = room.MatchTimeMinutes;
            int caps = room.CapturesToWin;
            int teamSize = room.TeamSize;
            bool bots = room.BotsEnabled;
            int mapIdx = room.MapIndex;
            string mapName = room.Settings != null ? room.Settings.GetMapLabel(mapIdx) : "Ruined Town";

            bool changed = false;

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Map: {mapName}", GUILayout.Width(180));
            if (isHost && GUILayout.Button("Next Map", GUILayout.Width(90)))
            {
                int count = room.Settings != null && room.Settings.availableMapScenes != null
                    ? room.Settings.availableMapScenes.Length
                    : 1;
                mapIdx = (mapIdx + 1) % Mathf.Max(1, count);
                changed = true;
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Time: {timeMin} min", GUILayout.Width(120));
            if (isHost && GUILayout.Button("-", GUILayout.Width(32))) { timeMin--; changed = true; }
            if (isHost && GUILayout.Button("+", GUILayout.Width(32))) { timeMin++; changed = true; }

            GUILayout.Space(20);
            GUILayout.Label($"Captures: {caps}", GUILayout.Width(100));
            if (isHost && GUILayout.Button("-", GUILayout.Width(32))) { caps--; changed = true; }
            if (isHost && GUILayout.Button("+", GUILayout.Width(32))) { caps++; changed = true; }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Team Size: {teamSize}", GUILayout.Width(120));
            if (isHost && GUILayout.Button("-", GUILayout.Width(32))) { teamSize--; changed = true; }
            if (isHost && GUILayout.Button("+", GUILayout.Width(32))) { teamSize++; changed = true; }

            GUILayout.Space(20);
            GUILayout.Label($"Bots: {(bots ? "ON" : "OFF")}", GUILayout.Width(80));
            if (isHost && GUILayout.Button("Toggle", GUILayout.Width(70))) { bots = !bots; changed = true; }
            GUILayout.EndHorizontal();

            if (changed && isHost)
            {
                room.RequestUpdateSettings(timeMin, caps, teamSize, bots, mapIdx);
            }

            GUILayout.EndVertical();
        }

        private void DrawPrivateActions(NetworkRoomState room, NetworkRunner runner, bool isHost, GUIStyle rich)
        {
            bool localReady = false;
            if (runner != null && room.Players.TryGet(runner.LocalPlayer, out var myInfo))
            {
                localReady = myInfo.IsReady;
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(localReady ? "UNREADY" : "READY", GUILayout.Height(40)))
            {
                room.RequestSetReady(!localReady);
            }

            if (isHost)
            {
                bool canStart = room.CanStartMatch(out string reason);
                GUI.enabled = canStart;
                if (GUILayout.Button("START MATCH", GUILayout.Height(40)))
                {
                    room.RequestStartMatch();
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();

                if (!canStart && !string.IsNullOrEmpty(reason))
                {
                    GUILayout.Label($"<color=#FFC93C>{reason}</color>", rich);
                }
            }
            else
            {
                GUILayout.EndHorizontal();
                GUILayout.Label("<color=#b8c0e0>Waiting for host to start...</color>", rich);
            }
        }
    }
}
