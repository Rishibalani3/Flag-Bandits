using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Economy;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.UI
{
    /// <summary>
    /// Controls Splash/Loading, Main Menu, Matchmaking, and Private Room screens in Lobby.unity (Phase 8b Steps 4 & 5).
    /// </summary>
    public class MenuController : MonoBehaviour
    {
        public static bool AutoStartQuickPlayOnLoad { get; set; }
        private static bool hasShownSplashThisSession;
        private static bool hasCheckedInternetThisSession;

        [Header("Theme & Strings")]
        [SerializeField] private UITheme theme;
        [SerializeField] private UIStrings strings;

        [Header("Panels")]
        [SerializeField] private GameObject splashPanel;
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject matchmakingPanel;
        [SerializeField] private PrivateRoomController privateRoomController;
        [SerializeField] private CanvasGroup menuCanvasGroup;

        [Header("Splash Controls")]
        [SerializeField] private Image splashProgressFill;
        [SerializeField] private TMP_Text splashTipText;
        [SerializeField] private float splashDurationSeconds = 1.0f;

        [Header("Main Menu Controls")]
        [SerializeField] private TMP_InputField playerNameInput;
        [SerializeField] private UIButtonWidget settingsButton;
        [SerializeField] private UIButtonWidget playButton;
        [SerializeField] private UIButtonWidget privateRoomButton;
        [SerializeField] private UIButtonWidget shopButton;
        [SerializeField] private UIButtonWidget passButton;
        [SerializeField] private UIButtonWidget profileButton;
        [SerializeField] private TMP_Text versionText;

        [Header("Matchmaking Controls")]
        [SerializeField] private RectTransform spinnerFlagIcon;
        [SerializeField] private TMP_Text matchmakingStatusText;
        [SerializeField] private TMP_Text matchmakingCountdownText;
        [SerializeField] private UIPlayerCard[] blueSlotCards;
        [SerializeField] private UIPlayerCard[] orangeSlotCards;
        [SerializeField] private UIButtonWidget cancelMatchmakingButton;

        [Header("Overlays")]
        [SerializeField] private SettingsPanelUI settingsPanel;
        [SerializeField] private AgeGateUI ageGate;
        [SerializeField] private ShopFlow shopFlow;

        private float splashElapsed;
        private float matchmakingElapsed;
        private bool inSplash;
        private bool askingAge;
        private bool showingPrivateBridge;
        private string shownPlayerName;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            AutoStartQuickPlayOnLoad = false;
            hasShownSplashThisSession = false;
            hasCheckedInternetThisSession = false;
        }

        private void Awake()
        {
            if (theme == null) theme = UITheme.LoadFallback();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            LobbyDebugUI.SuppressDefaultUI = true;
            AppDialogs.UseTheme(theme);
            if (GetComponent<BackNavigation>() == null) gameObject.AddComponent<BackNavigation>();
        }

        private void OnEnable()
        {
            if (playButton != null) playButton.BindClick(HandlePlayClicked);
            if (privateRoomButton != null) privateRoomButton.BindClick(HandlePrivateRoomClicked);
            if (privateRoomController != null)
            {
                privateRoomController.OnClosed -= ReturnFromPrivateRoom;
                privateRoomController.OnClosed += ReturnFromPrivateRoom;
            }
            if (settingsButton != null) settingsButton.BindClick(HandleSettingsClicked);
            if (shopButton != null) shopButton.BindClick(HandleShopClicked);
            if (passButton != null) passButton.BindClick(HandleComingSoonClicked);
            if (profileButton != null)
            {
                profileButton.BindClick(HandleProfileClicked);
                Transform lockIcon = profileButton.transform.Find("LockIcon");
                if (lockIcon != null) lockIcon.gameObject.SetActive(false);
            }
            if (cancelMatchmakingButton != null) cancelMatchmakingButton.BindClick(HandleCancelMatchmaking);

            if (playerNameInput != null)
            {
                playerNameInput.onEndEdit.RemoveAllListeners();
                playerNameInput.onEndEdit.AddListener(HandleNameEdited);
                playerNameInput.onValueChanged.RemoveAllListeners();
                playerNameInput.onValueChanged.AddListener(HandleNameChanging);
            }

            if (versionText != null && strings != null)
            {
                versionText.text = strings.versionLabel;
            }
        }

        private void Start()
        {
            var mgr = RoomManager.Instance;
            if (mgr != null) SyncNameField(mgr);

            if (AutoStartQuickPlayOnLoad)
            {
                AutoStartQuickPlayOnLoad = false;
                hasShownSplashThisSession = true;
                inSplash = false;
                ShowMatchmakingPanel();
                if (mgr != null) mgr.StartQuickPlay();
                return;
            }

            if (!hasShownSplashThisSession && splashPanel != null)
            {
                hasShownSplashThisSession = true;
                inSplash = true;
                splashElapsed = 0f;
                if (splashTipText != null && strings != null)
                {
                    splashTipText.text = strings.GetRandomTip();
                }
                SetActivePanel(splash: true, menu: false, matchmaking: false);
            }
            else
            {
                LeaveSplash();
            }
        }

        // The age question comes before the menu and before anything goes online.
        private void LeaveSplash()
        {
            if (AgeGate.IsAllowed)
            {
                ShowMenuAfterSplash();
                return;
            }

            askingAge = true;
            if (ageGate == null)
            {
                Debug.LogError("[MenuController] The age question is missing. Run Flag Bandits > Setup Age Question.");
                return;
            }
            SetActivePanel(splash: false, menu: false, matchmaking: false);
            ageGate.Open(ShowMenuAfterSplash, QuitGame);
        }

        private void ShowMenuAfterSplash()
        {
            askingAge = false;
            SetActivePanel(splash: false, menu: true, matchmaking: false);
            CheckInternetOnLaunch();
        }

        private void OnDestroy()
        {
            LobbyDebugUI.SuppressDefaultUI = false;
        }

        private void Update()
        {
            if (inSplash)
            {
                splashElapsed += Time.unscaledDeltaTime;
                float pct = Mathf.Clamp01(splashElapsed / Mathf.Max(0.2f, splashDurationSeconds));
                if (splashProgressFill != null) splashProgressFill.fillAmount = pct;

                if (splashElapsed >= splashDurationSeconds)
                {
                    inSplash = false;
                    LeaveSplash();
                }
                return;
            }
            if (askingAge) return;

            var mgr = RoomManager.Instance;
            if (mgr == null) return;

            SyncNameField(mgr);

            // If user is inside the themed Private Room flow
            if (showingPrivateBridge)
            {
                return;
            }

            // The shop's screens replace the menu until the player leaves them or a room starts.
            if (shopFlow != null && shopFlow.IsScreenOpen)
            {
                if (mgr.State == RoomConnectionState.Idle) return;
                shopFlow.CloseScreens();
            }

            // A retry from a popup can start a private room while the main menu is showing.
            bool privateRoomActive = mgr.ActiveMode == RoomMode.PrivateRoom &&
                (mgr.State == RoomConnectionState.Connecting || mgr.State == RoomConnectionState.InLobby);
            if (privateRoomActive && privateRoomController != null)
            {
                OpenPrivateRoom();
                return;
            }

            if (mgr.State == RoomConnectionState.Connecting ||
                (mgr.State == RoomConnectionState.InLobby && mgr.ActiveMode == RoomMode.QuickPlay))
            {
                if (matchmakingPanel != null && !matchmakingPanel.activeSelf)
                {
                    ShowMatchmakingPanel();
                }
                UpdateMatchmakingUI(mgr);
            }
            else if (mgr.State == RoomConnectionState.Error)
            {
                if (mainMenuPanel != null && !mainMenuPanel.activeSelf)
                {
                    SetActivePanel(splash: false, menu: true, matchmaking: false);
                }
                if (TryTakeFailure(mgr, out RoomFailure failure))
                {
                    ConnectionMessages.Show(failure, RetryConnection, null);
                }
            }
            else if (mgr.State == RoomConnectionState.Idle)
            {
                TeamView.SetLocalTeam(Team.None);
                if (mainMenuPanel != null && !mainMenuPanel.activeSelf)
                {
                    SetActivePanel(splash: false, menu: true, matchmaking: false);
                }
            }
        }

        /// <summary>
        /// Reads and clears the manager's failure, so each one is shown exactly once by whichever screen is open.
        /// </summary>
        internal static bool TryTakeFailure(RoomManager mgr, out RoomFailure failure)
        {
            failure = mgr.LastFailure;
            if (failure == RoomFailure.None && string.IsNullOrEmpty(mgr.LastError)) return false;
            mgr.ClearError(); // also resets LastFailure
            return true;
        }

        /// <summary>Tells TeamView which side the local player is on, so their team is shown in blue.</summary>
        internal static void SyncTeamView(NetworkRoomState room)
        {
            var runner = RoomManager.ActiveRunner;
            if (runner != null && room.Players.TryGet(runner.LocalPlayer, out var me) && me.AssignedTeam != Team.None)
            {
                TeamView.SetLocalTeam(me.AssignedTeam);
            }
        }

        // Update() sees the new connection attempt and opens the matching screen.
        internal static void RetryConnection()
        {
            if (RoomManager.Instance != null) RoomManager.Instance.RetryLastAction();
        }

        private static void CheckInternetOnLaunch()
        {
            if (hasCheckedInternetThisSession) return;
            hasCheckedInternetThisSession = true;
            if (Application.internetReachability == NetworkReachability.NotReachable) ShowOfflinePopup();
        }

        private static void ShowOfflinePopup()
        {
            ConnectionMessages.Show(RoomFailure.NoInternet, RecheckInternet, null);
        }

        private static void RecheckInternet()
        {
            if (Application.internetReachability != NetworkReachability.NotReachable)
            {
                AppDialogs.ShowToast("Back online");
                return;
            }
            AppDialogs.ShowToast("Still no internet");
            ShowOfflinePopup();
        }

        private void ShowMatchmakingPanel()
        {
            matchmakingElapsed = 0f;
            SetActivePanel(splash: false, menu: false, matchmaking: true);
        }

        private void UpdateMatchmakingUI(RoomManager mgr)
        {
            matchmakingElapsed += Time.unscaledDeltaTime;

            if (spinnerFlagIcon != null)
            {
                spinnerFlagIcon.Rotate(0f, 0f, -240f * Time.unscaledDeltaTime);
            }

            if (matchmakingStatusText != null)
            {
                int secs = Mathf.FloorToInt(matchmakingElapsed);
                string elapsedStr = $"{secs / 60:0}:{secs % 60:00}";
                string fmt = strings != null ? strings.findingPlayersFormat : "Finding players... {0}";
                matchmakingStatusText.text = string.Format(fmt, elapsedStr);
            }

            var room = NetworkRoomState.Instance;
            if (matchmakingCountdownText != null)
            {
                if (mgr.JoinedRunningMatch) matchmakingCountdownText.text = strings != null ? strings.joiningMatch : "Joining a running match...";
                else if (room != null && room.Object != null && room.Object.IsValid && room.Mode == RoomMode.QuickPlay)
                {
                    float rem = room.GetQuickPlayRemainingSeconds();
                    matchmakingCountdownText.text = $"Starting in {rem:0.0}s...";
                }
                else
                {
                    matchmakingCountdownText.text = string.IsNullOrEmpty(mgr.StatusMessage) ? "Connecting..." : mgr.StatusMessage;
                }
            }

            PopulateSlotCards(room);
        }

        private void PopulateSlotCards(NetworkRoomState room)
        {
            var bluePlayers = new List<LobbyPlayerInfo>();
            var orangePlayers = new List<LobbyPlayerInfo>();
            bool hasRoom = room != null && room.Object != null && room.Object.IsValid;

            if (hasRoom) SyncTeamView(room);
            else TeamView.SetLocalTeam(Team.None);

            // Real teams behind the two columns: the viewer's own team is always the blue one.
            Team blueSide = TeamView.ToDisplay(Team.TeamA);
            Team orangeSide = TeamView.ToDisplay(Team.TeamB);

            if (hasRoom)
            {
                foreach (var kvp in room.Players)
                {
                    if (kvp.Value.AssignedTeam == blueSide) bluePlayers.Add(kvp.Value);
                    else if (kvp.Value.AssignedTeam == orangeSide) orangePlayers.Add(kvp.Value);
                }
            }
            else if (RoomManager.Instance != null)
            {
                bluePlayers.Add(new LobbyPlayerInfo
                {
                    PlayerName = RoomManager.Instance.PlayerName,
                    AssignedTeam = Team.TeamA,
                    IsReady = true,
                    Badge = EconomyService.MyLoadout.Badge
                });
            }

            FillTeamSlots(blueSlotCards, bluePlayers, blueSide);
            FillTeamSlots(orangeSlotCards, orangePlayers, orangeSide);
        }

        private void FillTeamSlots(UIPlayerCard[] cards, List<LobbyPlayerInfo> players, Team team)
        {
            if (cards == null) return;
            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i] == null) continue;
                if (i < players.Count)
                {
                    var p = players[i];
                    cards[i].SetData(p.PlayerName.ToString(), team, p.IsHost, true, isBot: false, isEmpty: false, strings: strings, badge: p.Badge);
                }
                else
                {
                    // Bots only even out the teams, so an open slot is not a promised bot.
                    cards[i].SetData(string.Empty, team, isHost: false, isReady: false, isBot: false, isEmpty: true, strings: strings);
                }
            }
        }

        private void HandlePlayClicked()
        {
            if (!RequireValidName()) return;
            ShowMatchmakingPanel();
            RoomManager.Instance?.StartQuickPlay();
        }

        private void HandlePrivateRoomClicked()
        {
            if (!RequireValidName()) return;
            if (privateRoomController != null)
            {
                OpenPrivateRoom();
            }
            else
            {
                showingPrivateBridge = true;
                LobbyDebugUI.SuppressDefaultUI = false;
                SetMenuVisible(false);
            }
        }

        private void OpenPrivateRoom()
        {
            showingPrivateBridge = true;
            SetActivePanel(splash: false, menu: false, matchmaking: false);
            privateRoomController.Open();
        }

        public void ReturnFromPrivateRoom()
        {
            showingPrivateBridge = false;
            LobbyDebugUI.SuppressDefaultUI = true;
            SetActivePanel(splash: false, menu: true, matchmaking: false);
        }

        public void ReturnFromPrivateRoomBridge()
        {
            ReturnFromPrivateRoom();
        }

        private void HandleCancelMatchmaking()
        {
            RoomManager.Instance?.LeaveRoom(false);
            SetActivePanel(splash: false, menu: true, matchmaking: false);
        }

        /// <summary>Android back or Escape: closes the top-most thing, one step at a time.</summary>
        public void HandleBack(bool wasTyping)
        {
            if (AppDialogs.TryDismissPopup()) return;
            if (inSplash) return;
            if (askingAge)
            {
                if (ageGate == null || !ageGate.TryCloseList()) AskQuit();
                return;
            }

            if (shopFlow != null && shopFlow.HandleBack()) return;

            if (settingsPanel != null && settingsPanel.gameObject.activeInHierarchy)
            {
                if (!wasTyping) settingsPanel.Close();
            }
            else if (showingPrivateBridge)
            {
                if (privateRoomController != null) privateRoomController.HandleBack();
                else ReturnFromPrivateRoom();
            }
            else if (matchmakingPanel != null && matchmakingPanel.activeSelf)
            {
                HandleCancelMatchmaking();
            }
            else if (!wasTyping) // otherwise this press only leaves the name field
            {
                AskQuit();
            }
        }

        private static void AskQuit()
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer) return; // a web page cannot close itself
            AppDialogs.ShowPopup("Quit game?", "Do you want to close Flag Bandits?", "QUIT", QuitGame, "STAY");
        }

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // Follows name changes made elsewhere, such as in Settings, without touching what is being typed.
        private void SyncNameField(RoomManager mgr)
        {
            if (playerNameInput == null || playerNameInput.isFocused || shownPlayerName == mgr.PlayerName) return;
            shownPlayerName = mgr.PlayerName;
            playerNameInput.characterLimit = MaxNameLength * 2; // room to type too much, so we can explain the limit
            playerNameInput.text = shownPlayerName;
        }

        private static int MaxNameLength
        {
            get
            {
                var mgr = RoomManager.Instance;
                return mgr != null && mgr.Settings != null ? mgr.Settings.maxPlayerNameLength : 14;
            }
        }

        // Null when the name is fine.
        public static string GetNameProblem(string value)
        {
            string trimmed = value != null ? value.Trim() : string.Empty;
            if (trimmed.Length == 0) return "Enter a player name first";
            if (trimmed.Length > MaxNameLength) return $"Name is too long ({trimmed.Length}/{MaxNameLength} characters)";
            return null;
        }

        private void HandleNameChanging(string value)
        {
            if (theme == null || playerNameInput.textComponent == null) return;
            playerNameInput.textComponent.color = GetNameProblem(value) == null ? theme.text : theme.danger;
        }

        private void HandleNameEdited(string value)
        {
            TryCommitName();
        }

        // Saves a valid name. Otherwise explains the problem and leaves the text as typed.
        private bool TryCommitName()
        {
            if (playerNameInput == null) return true;

            string problem = GetNameProblem(playerNameInput.text);
            if (problem != null)
            {
                AppDialogs.ShowToast(problem);
                return false;
            }

            var mgr = RoomManager.Instance;
            if (mgr == null) return true;
            string typedName = playerNameInput.text.Trim();
            if (typedName != mgr.PlayerName) mgr.SetPlayerName(typedName);
            shownPlayerName = mgr.PlayerName;
            playerNameInput.SetTextWithoutNotify(shownPlayerName);
            return true;
        }

        private bool RequireValidName()
        {
            if (TryCommitName()) return true;
            playerNameInput.Select();
            playerNameInput.ActivateInputField();
            return false;
        }

        private void HandleSettingsClicked()
        {
            if (settingsPanel != null)
            {
                settingsPanel.Open(0);
            }
            else
            {
                HandleComingSoonClicked();
            }
        }

        private void HandleProfileClicked()
        {
            string playerName = RoomManager.Instance != null ? RoomManager.Instance.PlayerName : "Your stats";
            AppDialogs.ShowPopup(
                playerName,
                $"Matches: {MatchHistory.CompletedMatches}  •  Wins: {MatchHistory.Wins}\n"
                    + $"Kills: {MatchHistory.Kills}  •  Deaths: {MatchHistory.Deaths}\n"
                    + $"Captures: {MatchHistory.Captures}  •  Flags taken: {MatchHistory.FlagsTaken}\n"
                    + $"Best score: {MatchHistory.BestScore}",
                "CLOSE",
                null);
        }

        private void HandleShopClicked()
        {
            if (shopFlow == null || !shopFlow.TryOpenShop()) HandleComingSoonClicked();
        }

        private void HandleComingSoonClicked()
        {
            AppDialogs.ShowToast(strings != null ? strings.comingSoon : "Coming soon");
        }

        private void SetActivePanel(bool splash, bool menu, bool matchmaking)
        {
            if (splashPanel != null) splashPanel.SetActive(splash);
            if (mainMenuPanel != null) mainMenuPanel.SetActive(menu);
            if (matchmakingPanel != null) matchmakingPanel.SetActive(matchmaking);
            SetMenuVisible(true);
        }

        private void SetMenuVisible(bool visible)
        {
            if (menuCanvasGroup != null)
            {
                menuCanvasGroup.alpha = visible ? 1f : 0f;
                menuCanvasGroup.blocksRaycasts = visible;
                menuCanvasGroup.interactable = visible;
            }
        }
    }
}
