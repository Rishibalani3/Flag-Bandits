using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.UI
{
    /// <summary>
    /// End-of-match Results overlay (Phase 8b Step 4, UI_DESIGN.md section 13).
    /// Displays VICTORY / DEFEAT / DRAW, final scores, MVP card, placeholder coins,
    /// [2x COINS — watch ad] stub, [PLAY AGAIN], and [MENU].
    /// </summary>
    public class ResultsOverlayUI : MonoBehaviour
    {
        [Header("Theme & Strings")]
        [SerializeField] private UITheme theme;
        [SerializeField] private UIStrings strings;

        [Header("Root & Panel")]
        [SerializeField] private GameObject overlayRoot;
        [SerializeField] private RectTransform cardPanel;
        [SerializeField] private Image headerBanner;
        [SerializeField] private TMP_Text outcomeTitleText;
        [SerializeField] private TMP_Text blueFinalScoreText;
        [SerializeField] private TMP_Text orangeFinalScoreText;

        [Header("MVP & Rewards")]
        [SerializeField] private UIPlayerCard mvpPlayerCard;
        [SerializeField] private TMP_Text mvpStatsText;
        [SerializeField] private TMP_Text coinsEarnedText;

        [Header("Buttons")]
        [SerializeField] private UIButtonWidget watchAdButton;
        [SerializeField] private UIButtonWidget playAgainButton;
        [SerializeField] private UIButtonWidget menuButton;
        [SerializeField] private UIToast resultsToast;

        private readonly Dictionary<string, int> killsByPlayer = new Dictionary<string, int>();
        private readonly Dictionary<string, Team> teamByPlayer = new Dictionary<string, Team>();
        private NetworkMatchManager boundMatch;
        private Coroutine popTween;

        private void OnEnable()
        {
            if (theme == null) theme = UITheme.LoadFallback();
            HudEvents.OnPlayerKilled += HandlePlayerKilled;

            if (watchAdButton != null) watchAdButton.BindClick(HandleWatchAdClicked);
            if (playAgainButton != null) playAgainButton.BindClick(HandlePlayAgainClicked);
            if (menuButton != null) menuButton.BindClick(HandleMenuClicked);

            if (overlayRoot != null) overlayRoot.SetActive(false);
        }

        private void OnDisable()
        {
            HudEvents.OnPlayerKilled -= HandlePlayerKilled;
            UnbindMatch();
        }

        private void Update()
        {
            var current = NetworkMatchManager.Instance;
            if (current != boundMatch)
            {
                UnbindMatch();
                if (current != null && current.Object != null && current.Object.IsValid)
                {
                    boundMatch = current;
                    boundMatch.OnMatchEnded += HandleMatchEnded;
                    boundMatch.OnMatchRestarted += HandleMatchRestarted;
                    if (boundMatch.State == MatchState.Ended)
                    {
                        HandleMatchEnded(boundMatch.WinningTeam);
                    }
                }
            }
        }

        private void UnbindMatch()
        {
            if (boundMatch == null) return;
            boundMatch.OnMatchEnded -= HandleMatchEnded;
            boundMatch.OnMatchRestarted -= HandleMatchRestarted;
            boundMatch = null;
        }

        private void HandlePlayerKilled(KillEventInfo info)
        {
            if (string.IsNullOrEmpty(info.KillerName) || info.KillerTeam == Team.None) return;
            if (!killsByPlayer.ContainsKey(info.KillerName))
            {
                killsByPlayer[info.KillerName] = 0;
            }
            killsByPlayer[info.KillerName]++;
            teamByPlayer[info.KillerName] = info.KillerTeam;
        }

        private void HandleMatchEnded(Team winningTeam)
        {
            if (overlayRoot == null) return;
            if (theme == null) theme = UITheme.LoadFallback();

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            NetworkPlayer local = NetworkPlayer.LocalHumanPlayer;
            Team myTeam = local != null ? local.PlayerTeam : Team.TeamA;

            string title;
            Color color;
            int coins;
            if (winningTeam == Team.None)
            {
                title = strings != null ? strings.drawTitle : "DRAW";
                color = theme != null ? theme.panelLight : Color.gray;
                coins = 35;
            }
            else if (myTeam == winningTeam)
            {
                title = strings != null ? strings.victoryTitle : "VICTORY";
                color = theme != null ? theme.success : Color.green;
                coins = 50;
            }
            else
            {
                title = strings != null ? strings.defeatTitle : "DEFEAT";
                color = theme != null ? theme.danger : Color.red;
                coins = 25;
            }

            if (outcomeTitleText != null) outcomeTitleText.text = title;
            if (headerBanner != null) headerBanner.color = color;

            int scoreA = boundMatch != null ? boundMatch.TeamAScore : 0;
            int scoreB = boundMatch != null ? boundMatch.TeamBScore : 0;
            if (blueFinalScoreText != null) blueFinalScoreText.text = scoreA.ToString();
            if (orangeFinalScoreText != null) orangeFinalScoreText.text = scoreB.ToString();

            if (coinsEarnedText != null) coinsEarnedText.text = $"+{coins} Coins";

            PopulateMvp(local, winningTeam);

            overlayRoot.SetActive(true);
            if (cardPanel != null && theme != null)
            {
                UITween.ScaleTo(this, ref popTween, cardPanel,
                    Vector3.one * theme.panelPopStartScale, Vector3.one, theme.panelPopDuration, overshoot: true);
            }
        }

        private void PopulateMvp(NetworkPlayer local, Team winningTeam)
        {
            string mvpName = local != null ? local.DisplayName : "Bandit";
            Team mvpTeam = local != null ? local.PlayerTeam : (winningTeam != Team.None ? winningTeam : Team.TeamA);
            int topKills = -1;

            foreach (var kvp in killsByPlayer)
            {
                if (kvp.Value > topKills)
                {
                    topKills = kvp.Value;
                    mvpName = kvp.Key;
                    if (teamByPlayer.TryGetValue(kvp.Key, out var t)) mvpTeam = t;
                }
            }

            if (mvpPlayerCard != null)
            {
                mvpPlayerCard.SetData(mvpName, mvpTeam, isHost: true, isReady: true, isBot: false, isEmpty: false, strings: strings);
            }

            if (mvpStatsText != null)
            {
                string mvpLbl = strings != null ? strings.mvpLabel : "MVP";
                int displayKills = Mathf.Max(0, topKills);
                mvpStatsText.text = $"{mvpLbl}  •  {displayKills} KO";
            }
        }

        private void HandleMatchRestarted(int round)
        {
            killsByPlayer.Clear();
            teamByPlayer.Clear();
            if (overlayRoot != null) overlayRoot.SetActive(false);
        }

        private void HandleWatchAdClicked()
        {
            if (resultsToast != null)
            {
                resultsToast.Show(strings != null ? strings.comingSoon : "Coming soon");
            }
            else
            {
                HudEvents.ShowToast(strings != null ? strings.comingSoon : "Coming soon");
            }
        }

        private void HandlePlayAgainClicked()
        {
            MenuController.AutoStartQuickPlayOnLoad = true;
            if (RoomManager.Instance != null)
            {
                RoomManager.Instance.LeaveRoom(returnToLobbyScene: true);
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("Lobby");
            }
        }

        private void HandleMenuClicked()
        {
            MenuController.AutoStartQuickPlayOnLoad = false;
            if (RoomManager.Instance != null)
            {
                RoomManager.Instance.LeaveRoom(returnToLobbyScene: true);
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("Lobby");
            }
        }
    }
}
