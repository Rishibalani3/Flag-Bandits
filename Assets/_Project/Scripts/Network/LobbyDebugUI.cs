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
        public static bool SuppressDefaultUI { get; set; }

        private string nameInput = string.Empty;
        private string codeInput = string.Empty;
        private bool initializedName = false;
        private Vector2 lobbyScroll;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            SuppressDefaultUI = false;
        }

        private void OnGUI()
        {
            if (SuppressDefaultUI) return;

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

            float panelW = Mathf.Min(780f, Screen.width - 32f);
            float panelH = Mathf.Min(650f, Screen.height - 24f);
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
            if (GUILayout.Button("← BACK TO MAIN MENU", GUILayout.Height(30), GUILayout.Width(200)))
            {
                var menu = Object.FindAnyObjectByType<FlagBandits.UI.MenuController>();
                if (menu != null) menu.ReturnFromPrivateRoomBridge();
                return;
            }
            GUILayout.Space(8);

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

            // Scrollable lobby body so private settings and Start Match stay accessible on small viewports.
            lobbyScroll = GUILayout.BeginScrollView(lobbyScroll);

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

            GUILayout.EndScrollView();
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

            if (room.BotsEnabled)
            {
                if (room.Mode == RoomMode.PrivateRoom)
                {
                    int botCount = (team == Team.TeamA) ? room.BotsTeamA : room.BotsTeamB;
                    for (int i = 0; i < botCount; i++)
                    {
                        count++;
                        GUILayout.Label($"<color=#3DDC84>✓</color> <color=#b8c0e0>[BOT] Bot {i + 1}</color>", rich);
                    }
                }
                else
                {
                    GUILayout.Label("<color=#b8c0e0><i>+ Bot auto-fill (even teams)</i></color>", rich);
                }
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
            int botsA = room.BotsTeamA;
            int botsB = room.BotsTeamB;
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
            DrawIntStepper($"Time: {timeMin} min", ref timeMin, isHost, ref changed, 120);
            GUILayout.Space(20);
            DrawIntStepper($"Captures: {caps}", ref caps, isHost, ref changed, 100);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            DrawIntStepper($"Team Size: {teamSize}", ref teamSize, isHost, ref changed, 120);
            GUILayout.Space(20);
            GUILayout.Label($"Bots: {(bots ? "ON" : "OFF")}", GUILayout.Width(80));
            if (isHost && GUILayout.Button("Toggle", GUILayout.Width(70)))
            {
                bots = !bots;
                if (bots && botsA == 0 && botsB == 0)
                {
                    int perTeam = room.Settings != null ? Mathf.Max(0, room.Settings.defaultPrivateBotsPerTeam) : 1;
                    botsA = Mathf.Min(perTeam, room.GetMaxBotsForTeam(Team.TeamA));
                    botsB = Mathf.Min(perTeam, room.GetMaxBotsForTeam(Team.TeamB));
                }
                changed = true;
            }
            GUILayout.EndHorizontal();

            if (bots)
            {
                int maxA = room.GetMaxBotsForTeam(Team.TeamA);
                int maxB = room.GetMaxBotsForTeam(Team.TeamB);
                int totalBots = botsA + botsB;
                int maxTotal = maxA + maxB;

                GUILayout.BeginHorizontal();
                GUILayout.Label($"Total Bots: {totalBots}/{maxTotal}", GUILayout.Width(120));
                if (isHost)
                {
                    GUI.enabled = totalBots > 0;
                    if (GUILayout.Button("-", GUILayout.Width(32)))
                    {
                        if (botsB >= botsA && botsB > 0) botsB--;
                        else if (botsA > 0) botsA--;
                        changed = true;
                    }
                    GUI.enabled = totalBots < maxTotal;
                    if (GUILayout.Button("+", GUILayout.Width(32)))
                    {
                        bool canA = botsA < maxA;
                        bool canB = botsB < maxB;
                        if (canA && (!canB || botsA <= botsB)) botsA++;
                        else if (canB) botsB++;
                        changed = true;
                    }
                    GUI.enabled = true;
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                DrawIntStepper($"Blue Bots: {botsA}/{maxA}", ref botsA, isHost, ref changed, 130, 0, maxA);
                GUILayout.Space(12);
                DrawIntStepper($"Red Bots: {botsB}/{maxB}", ref botsB, isHost, ref changed, 130, 0, maxB);
                GUILayout.EndHorizontal();
            }
            else
            {
                GUILayout.Label("<color=#b8c0e0>Bots disabled (humans only)</color>", rich);
            }

            if (changed && isHost)
            {
                room.RequestUpdateSettings(timeMin, caps, teamSize, bots, botsA, botsB, mapIdx);
            }

            GUILayout.EndVertical();
        }

        private static void DrawIntStepper(string label, ref int value, bool editable, ref bool changed, int labelWidth, int? min = null, int? max = null)
        {
            GUILayout.Label(label, GUILayout.Width(labelWidth));
            if (!editable) return;
            bool prevEnabled = GUI.enabled;
            GUI.enabled = prevEnabled && (!min.HasValue || value > min.Value);
            if (GUILayout.Button("-", GUILayout.Width(32))) { value--; changed = true; }
            GUI.enabled = prevEnabled && (!max.HasValue || value < max.Value);
            if (GUILayout.Button("+", GUILayout.Width(32))) { value++; changed = true; }
            GUI.enabled = prevEnabled;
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
