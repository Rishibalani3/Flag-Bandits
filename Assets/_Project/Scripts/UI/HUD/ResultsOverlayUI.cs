using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Economy;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.UI
{
    /// <summary>
    /// End-of-match Results overlay (Phase 8b Step 4, UI_DESIGN.md section 13).
    /// Displays VICTORY / DEFEAT / DRAW, final scores, MVP card, [PLAY AGAIN], and [MENU].
    /// Coins and the [2x COINS] stub stay hidden until EconomySettings turns them on.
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

        private const float CardHeight = 680f;
        private const float CardHeightWithAd = 850f; // makes room for a full-size ad button
        private const float StatsRefreshInterval = 0.5f;
        private float nextStatsRefreshTime;
        private NetworkMatchManager boundMatch;
        private Coroutine popTween;
        private bool rematchChosen;
        private int lastRematchSeconds = -1;
        private MatchCoinsPill coinsPill;
        private MatchReward lastReward;

        private void OnEnable()
        {
            if (theme == null) theme = UITheme.LoadFallback();
            FitCard();
            TeamView.OnChanged += HandleTeamViewChanged;
            EconomyService.OnMatchPaid += HandleMatchPaid;

            if (watchAdButton != null) watchAdButton.BindClick(HandleWatchAdClicked);
            if (playAgainButton != null) playAgainButton.BindClick(HandlePlayAgainClicked);
            if (menuButton != null) menuButton.BindClick(HandleMenuClicked);

            if (overlayRoot != null) overlayRoot.SetActive(false);
        }

        // Hides the ad while it is switched off and makes room for two stat lines (MVP and you).
        private void FitCard()
        {
            bool showAd = EconomyLocator.Settings != null && EconomyLocator.Settings.ShowAds;
            if (cardPanel != null) cardPanel.sizeDelta = new Vector2(cardPanel.sizeDelta.x, showAd ? CardHeightWithAd : CardHeight);
            if (watchAdButton != null)
            {
                watchAdButton.gameObject.SetActive(showAd);
                if (strings != null) watchAdButton.SetText(strings.doubleCoinsAd);
                var adRect = (RectTransform)watchAdButton.transform;
                adRect.anchoredPosition = new Vector2(0f, 216f);
                adRect.sizeDelta = new Vector2(560f, 120f);
            }
            SetUpCoinsPill();
            if (mvpStatsText == null) return;
            mvpStatsText.rectTransform.sizeDelta = new Vector2(880f, 68f);
            mvpStatsText.rectTransform.anchoredPosition = new Vector2(0f, -44f);
            mvpStatsText.enableAutoSizing = true;
            mvpStatsText.fontSizeMin = 20f;
            mvpStatsText.fontSizeMax = 30f;
        }

        // Stays hidden until the match has been paid, a moment after it ends.
        private void SetUpCoinsPill()
        {
            if (coinsEarnedText == null || strings == null) return;
            var pillRect = (RectTransform)coinsEarnedText.transform.parent;
            pillRect.anchoredPosition = new Vector2(0f, -113f);
            pillRect.sizeDelta = new Vector2(800f, 58f);
            if (coinsPill == null) coinsPill = pillRect.gameObject.AddComponent<MatchCoinsPill>();
            coinsPill.Bind(coinsEarnedText, theme, strings);
            coinsPill.Hide();
        }

        private void HandleMatchPaid(MatchReward reward)
        {
            lastReward = reward;
            if (overlayRoot != null && overlayRoot.activeSelf && coinsPill != null) coinsPill.Show(reward);
        }

        private void OnDisable()
        {
            TeamView.OnChanged -= HandleTeamViewChanged;
            EconomyService.OnMatchPaid -= HandleMatchPaid;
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

            UpdateRematchButton();

            // The winning capture can reach us just after the match ends, so keep the numbers fresh.
            if (overlayRoot != null && overlayRoot.activeSelf && Time.unscaledTime >= nextStatsRefreshTime)
            {
                nextStatsRefreshTime = Time.unscaledTime + StatsRefreshInterval;
                PopulateStats();
            }
        }

        // The match restarts by itself with everyone still in the room, so staying is the rematch.
        private bool CanRematch()
        {
            return boundMatch != null && boundMatch.Object != null && boundMatch.Object.IsValid
                && boundMatch.State == MatchState.Ended;
        }

        private void UpdateRematchButton()
        {
            if (playAgainButton == null || overlayRoot == null || !overlayRoot.activeSelf || !CanRematch()) return;

            int seconds = Mathf.CeilToInt(boundMatch.GetRemainingRestartTime());
            if (seconds == lastRematchSeconds) return;
            lastRematchSeconds = seconds;
            playAgainButton.SetText(rematchChosen ? $"STARTING {seconds}" : $"REMATCH {seconds}");
        }

        private void HandleTeamViewChanged()
        {
            // Joining an already ended match can show results before the local team is known.
            if (TeamView.LocalTeam == Team.None || overlayRoot == null || !overlayRoot.activeSelf) return;
            if (boundMatch == null || boundMatch.Object == null || !boundMatch.Object.IsValid) return;
            HandleMatchEnded(boundMatch.WinningTeam);
        }

        private void UnbindMatch()
        {
            if (boundMatch == null) return;
            boundMatch.OnMatchEnded -= HandleMatchEnded;
            boundMatch.OnMatchRestarted -= HandleMatchRestarted;
            boundMatch = null;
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
            if (boundMatch != null && (local == null || !local.TryGetComponent(out PlayerStats own) || !own.WasInRound(boundMatch)))
            {
                // Joined on this screen: somebody else's result is not theirs. They only wait for the next match.
                title = strings != null ? strings.nextMatchTitle : "NEXT MATCH";
                color = theme != null ? theme.panelLight : Color.gray;
                rematchChosen = true;
                lastRematchSeconds = -1;
                if (playAgainButton != null) playAgainButton.SetInteractable(false);
            }
            else if (winningTeam == Team.None)
            {
                title = strings != null ? strings.drawTitle : "DRAW";
                color = theme != null ? theme.panelLight : Color.gray;
            }
            else if (myTeam == winningTeam)
            {
                title = strings != null ? strings.victoryTitle : "VICTORY";
                color = theme != null ? theme.success : Color.green;
            }
            else
            {
                title = strings != null ? strings.defeatTitle : "DEFEAT";
                color = theme != null ? theme.danger : Color.red;
            }

            if (outcomeTitleText != null) outcomeTitleText.text = title;
            if (headerBanner != null) headerBanner.color = color;

            int scoreA = boundMatch != null ? boundMatch.TeamAScore : 0;
            int scoreB = boundMatch != null ? boundMatch.TeamBScore : 0;
            if (blueFinalScoreText != null) blueFinalScoreText.text = (TeamView.IsSwapped ? scoreB : scoreA).ToString();
            if (orangeFinalScoreText != null) orangeFinalScoreText.text = (TeamView.IsSwapped ? scoreA : scoreB).ToString();

            PopulateStats();

            overlayRoot.SetActive(true);
            if (lastReward != null && coinsPill != null) coinsPill.Show(lastReward);
            CrosshairUI.SetVisible(false);
            if (cardPanel != null && theme != null)
            {
                UITween.ScaleTo(this, ref popTween, cardPanel,
                    Vector3.one * theme.panelPopStartScale, Vector3.one, theme.panelPopDuration, overshoot: true);
            }
        }

        // Shows the top scorer of the match and, below, your own numbers.
        private void PopulateStats()
        {
            NetworkPlayer local = NetworkPlayer.LocalHumanPlayer;
            NetworkPlayer mvp = null;
            PlayerStats mvpStats = null;
            foreach (var p in NetworkPlayer.ActivePlayers)
            {
                if (p == null || p.Object == null || !p.Object.IsValid || !p.TryGetComponent(out PlayerStats stats)) continue;
                if (mvpStats != null && stats.Score <= mvpStats.Score) continue;
                mvp = p;
                mvpStats = stats;
            }

            if (mvpPlayerCard != null && mvp != null)
            {
                mvpPlayerCard.SetData(mvp.DisplayName, mvp.PlayerTeam, isHost: true, isReady: true, isBot: mvp.IsBot, isEmpty: false, strings: strings, badge: mvp.Cosmetics.Badge);
            }

            if (mvpStatsText == null) return;
            string mvpLabel = strings != null ? strings.mvpLabel : "MVP";
            string text = mvpStats != null ? Describe(mvpLabel, mvpStats) : string.Empty;
            if (local != null && local != mvp && local.TryGetComponent(out PlayerStats own)) text += "\n" + Describe("YOU", own);
            mvpStatsText.text = text;
        }

        private static string Describe(string label, PlayerStats stats)
        {
            return $"{label}: {stats.Score} pts  •  {Count(stats.Kills, "kill")}  •  {Count(stats.Deaths, "death")}  •  {Count(stats.Captures, "capture")}";
        }

        private static string Count(int amount, string noun)
        {
            return amount == 1 ? $"1 {noun}" : $"{amount} {noun}s";
        }

        private void HandleMatchRestarted(int round)
        {
            CrosshairUI.SetVisible(true);
            rematchChosen = false;
            lastRematchSeconds = -1;
            lastReward = null;
            if (coinsPill != null) coinsPill.Hide();
            if (playAgainButton != null) playAgainButton.SetInteractable(true);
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
            if (CanRematch())
            {
                rematchChosen = true;
                lastRematchSeconds = -1;
                playAgainButton.SetInteractable(false);
                return;
            }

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
