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
    /// Displays own team (Blue ◆, left) and enemy (Red ▲, right) columns with name, score, kills, deaths, captures, flags taken and ping per docs/design/UI_DESIGN.md section 12.
    /// </summary>
    public class ScoreboardOverlayUI : MonoBehaviour
    {
        [Header("Theme & References")]
        [SerializeField] private UITheme theme;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text blueRowsText;
        [SerializeField] private TMP_Text orangeRowsText;
        [SerializeField] private TMP_Text blueScoreHeaderText;
        [SerializeField] private TMP_Text orangeScoreHeaderText;

        private const int MaxNameLength = 14;
        // Percent of the row width where each number column starts.
        private const string RowFormat = "{0}<pos=37%>{1}<pos=52%>{2}<pos=59%>{3}<pos=66%>{4}<pos=77%>{5}<pos=92%>{6}";

        private readonly List<NetworkPlayer> sorted = new List<NetworkPlayer>();
        private readonly List<int> blueBadges = new List<int>();
        private readonly List<int> orangeBadges = new List<int>();
        private bool toggledOpen;
        private float nextRefreshTime;

        private void Awake()
        {
            if (theme == null) theme = UITheme.LoadFallback();
            WidenLayout();
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        // Room for the extra columns and eight rows per team.
        private void WidenLayout()
        {
            if (panelRoot != null) ((RectTransform)panelRoot.transform).sizeDelta = new Vector2(1800f, 640f);
            PlaceColumn(blueScoreHeaderText, -430f);
            PlaceColumn(blueRowsText, -430f);
            PlaceColumn(orangeScoreHeaderText, 430f);
            PlaceColumn(orangeRowsText, 430f);
        }

        private static void PlaceColumn(TMP_Text text, float x)
        {
            if (text == null) return;
            RectTransform rt = text.rectTransform;
            rt.anchoredPosition = new Vector2(x, rt.anchoredPosition.y);
            rt.sizeDelta = new Vector2(810f, rt.sizeDelta.y);
            text.textWrappingMode = TextWrappingModes.NoWrap;
        }

        public void ToggleFromTap()
        {
            toggledOpen = !toggledOpen;
            if (panelRoot != null) panelRoot.SetActive(toggledOpen);
            CrosshairUI.SetVisible(!toggledOpen);
            if (toggledOpen) RefreshRows();
        }

        public void Close()
        {
            toggledOpen = false;
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            bool tabHeld = kb != null && kb.tabKey.isPressed;
            bool shouldShow = tabHeld || toggledOpen;

            if (panelRoot != null && panelRoot.activeSelf != shouldShow)
            {
                panelRoot.SetActive(shouldShow);
                CrosshairUI.SetVisible(!shouldShow);
                if (shouldShow) RefreshRows();
            }

            if (shouldShow && Time.unscaledTime >= nextRefreshTime)
            {
                nextRefreshTime = Time.unscaledTime + 0.25f;
                RefreshRows();
            }
        }

        private void RefreshRows()
        {
            var match = NetworkMatchManager.Instance;
            bool hasMatch = match != null && match.Object != null && match.Object.IsValid;
            int teamAScore = hasMatch ? match.TeamAScore : 0;
            int teamBScore = hasMatch ? match.TeamBScore : 0;
            if (blueScoreHeaderText != null)
            {
                int s = TeamView.IsSwapped ? teamBScore : teamAScore;
                blueScoreHeaderText.text = $"BLUE  —  {s}";
            }
            if (orangeScoreHeaderText != null)
            {
                int s = TeamView.IsSwapped ? teamAScore : teamBScore;
                orangeScoreHeaderText.text = $"RED  —  {s}";
            }

            var blueLines = new System.Text.StringBuilder();
            var orangeLines = new System.Text.StringBuilder();
            string header = "<size=80%><b>" + string.Format(RowFormat, "PLAYER", "SCORE", "K", "D", "CAPS", "TAKEN", "PING") + "</b></size>";
            blueLines.AppendLine(header);
            orangeLines.AppendLine(header);

            sorted.Clear();
            blueBadges.Clear();
            orangeBadges.Clear();
            foreach (var p in NetworkPlayer.ActivePlayers)
            {
                if (p != null && p.Object != null && p.Object.IsValid) sorted.Add(p);
            }
            sorted.Sort((a, b) => GetScore(b).CompareTo(GetScore(a)));

            foreach (var p in sorted)
            {
                string row = BuildRow(p);
                Team shownTeam = TeamView.ToDisplay(p.PlayerTeam);
                if (shownTeam == Team.TeamA)
                {
                    blueLines.AppendLine(row);
                    blueBadges.Add(p.Cosmetics.Badge);
                }
                else if (shownTeam == Team.TeamB)
                {
                    orangeLines.AppendLine(row);
                    orangeBadges.Add(p.Cosmetics.Badge);
                }
            }

            if (blueRowsText != null) blueRowsText.text = blueLines.ToString();
            if (orangeRowsText != null) orangeRowsText.text = orangeLines.ToString();
            ScoreboardBadges.Show(blueRowsText, blueBadges);
            ScoreboardBadges.Show(orangeRowsText, orangeBadges);
        }

        private static int GetScore(NetworkPlayer p)
        {
            return p.TryGetComponent(out PlayerStats stats) ? stats.Score : 0;
        }

        private string BuildRow(NetworkPlayer p)
        {
            string name = string.IsNullOrEmpty(p.DisplayName) ? "Player" : p.DisplayName;
            if (name.Length > MaxNameLength) name = name.Substring(0, MaxNameLength);
            name = $"<noparse>{name}</noparse>"; // players pick their names, so never read them as rich text

            string ping = p.IsBot ? "BOT" : (p.PingMs > 0 ? p.PingMs.ToString() : "—");
            string row = p.TryGetComponent(out PlayerStats stats)
                ? string.Format(RowFormat, name, stats.Score, stats.Kills, stats.Deaths, stats.Captures, stats.FlagsTaken, ping)
                : string.Format(RowFormat, name, 0, 0, 0, 0, 0, ping);

            bool isMe = p == NetworkPlayer.LocalHumanPlayer;
            return isMe && theme != null ? $"<color=#{ColorUtility.ToHtmlStringRGB(theme.accent)}>{row}</color>" : row;
        }
    }
}
