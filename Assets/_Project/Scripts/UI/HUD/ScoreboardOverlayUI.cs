using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.UI
{
    /// <summary>
    /// Live match scoreboard overlay (hold Tab on desktop or tap score header on mobile).
    /// Displays Blue ◆ and Orange ▲ columns with Name, K, D, C, and Ping per docs/design/UI_DESIGN.md section 12.
    /// </summary>
    public class ScoreboardOverlayUI : MonoBehaviour
    {
        private struct PlayerStatLine
        {
            public int Kills;
            public int Deaths;
            public int Captures;
        }

        [Header("Theme & References")]
        [SerializeField] private UITheme theme;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text blueRowsText;
        [SerializeField] private TMP_Text orangeRowsText;
        [SerializeField] private TMP_Text blueScoreHeaderText;
        [SerializeField] private TMP_Text orangeScoreHeaderText;

        private readonly Dictionary<int, PlayerStatLine> statsByRawId = new Dictionary<int, PlayerStatLine>();
        private bool toggledOpen;
        private float nextRefreshTime;
        private NetworkMatchManager boundMatch;

        private void Awake()
        {
            if (theme == null) theme = UITheme.LoadFallback();
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void OnEnable()
        {
            HudEvents.OnPlayerKilled += HandlePlayerKilled;
        }

        private void OnDisable()
        {
            HudEvents.OnPlayerKilled -= HandlePlayerKilled;
            if (boundMatch != null) boundMatch.OnMatchRestarted -= HandleMatchRestarted;
            boundMatch = null;
        }

        public void ToggleFromTap()
        {
            toggledOpen = !toggledOpen;
            if (panelRoot != null) panelRoot.SetActive(toggledOpen);
            if (toggledOpen) RefreshRows();
        }

        public void Close()
        {
            toggledOpen = false;
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void Update()
        {
            var match = NetworkMatchManager.Instance;
            if (match != boundMatch)
            {
                if (boundMatch != null) boundMatch.OnMatchRestarted -= HandleMatchRestarted;
                boundMatch = match;
                if (boundMatch != null) boundMatch.OnMatchRestarted += HandleMatchRestarted;
            }

            Keyboard kb = Keyboard.current;
            bool tabHeld = kb != null && kb.tabKey.isPressed;
            bool shouldShow = tabHeld || toggledOpen;

            if (panelRoot != null && panelRoot.activeSelf != shouldShow)
            {
                panelRoot.SetActive(shouldShow);
                if (shouldShow) RefreshRows();
            }

            if (shouldShow && Time.unscaledTime >= nextRefreshTime)
            {
                nextRefreshTime = Time.unscaledTime + 0.25f;
                RefreshRows();
            }
        }

        private void HandlePlayerKilled(KillEventInfo info)
        {
            if (info.KillerRawId != 0 && info.KillerRawId != info.VictimRawId)
            {
                statsByRawId.TryGetValue(info.KillerRawId, out var kStat);
                kStat.Kills++;
                statsByRawId[info.KillerRawId] = kStat;
            }

            if (info.VictimRawId != 0)
            {
                statsByRawId.TryGetValue(info.VictimRawId, out var vStat);
                vStat.Deaths++;
                statsByRawId[info.VictimRawId] = vStat;
            }
        }

        private void HandleMatchRestarted(int round)
        {
            statsByRawId.Clear();
        }

        private void RefreshRows()
        {
            var match = NetworkMatchManager.Instance;
            if (blueScoreHeaderText != null)
            {
                int s = match != null ? match.TeamAScore : 0;
                blueScoreHeaderText.text = $"◆ BLUE  —  {s}";
            }
            if (orangeScoreHeaderText != null)
            {
                int s = match != null ? match.TeamBScore : 0;
                orangeScoreHeaderText.text = $"▲ ORANGE  —  {s}";
            }

            var blueLines = new System.Text.StringBuilder();
            var orangeLines = new System.Text.StringBuilder();
            blueLines.AppendLine("<b>PLAYER                  K   D   PING</b>");
            orangeLines.AppendLine("<b>PLAYER                  K   D   PING</b>");

            var runner = RoomManager.ActiveRunner;
            int localPing = 0;
            if (runner != null && runner.IsRunning)
            {
                localPing = Mathf.RoundToInt((float)(runner.GetPlayerRtt(runner.LocalPlayer) * 1000.0));
            }

            var players = Object.FindObjectsByType<NetworkPlayer>(FindObjectsSortMode.None);
            foreach (var p in players)
            {
                if (p == null || p.Object == null || !p.Object.IsValid) continue;

                int rawId = (int)p.Object.Id.Raw;
                statsByRawId.TryGetValue(rawId, out var stat);

                string name = string.IsNullOrEmpty(p.DisplayName) ? "Player" : p.DisplayName;
                if (p.IsBot && !name.Contains("BOT")) name += " [BOT]";
                if (name.Length > 20) name = name.Substring(0, 20);

                string pingStr = p.IsBot ? "BOT" : (p == NetworkPlayer.LocalHumanPlayer ? $"{localPing}ms" : "—");
                string row = $"{name,-21} {stat.Kills,3} {stat.Deaths,3} {pingStr,6}";

                if (p.PlayerTeam == Team.TeamA) blueLines.AppendLine(row);
                else if (p.PlayerTeam == Team.TeamB) orangeLines.AppendLine(row);
            }

            if (blueRowsText != null) blueRowsText.text = blueLines.ToString();
            if (orangeRowsText != null) orangeRowsText.text = orangeLines.ToString();
        }
    }
}
