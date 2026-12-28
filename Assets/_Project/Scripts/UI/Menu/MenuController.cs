using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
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

        [Header("Feedback")]
        [SerializeField] private UIToast menuToast;
        [SerializeField] private SettingsPanelUI settingsPanel;

        private float splashElapsed;
        private float matchmakingElapsed;
        private bool inSplash;
        private bool showingPrivateBridge;
        private bool initializedName;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            AutoStartQuickPlayOnLoad = false;
            hasShownSplashThisSession = false;
        }

        private void Awake()
        {
            if (theme == null) theme = UITheme.LoadFallback();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            LobbyDebugUI.SuppressDefaultUI = true;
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
            if (shopButton != null) shopButton.BindClick(HandleComingSoonClicked);
            if (passButton != null) passButton.BindClick(HandleComingSoonClicked);
            if (profileButton != null) profileButton.BindClick(HandleComingSoonClicked);
            if (cancelMatchmakingButton != null) cancelMatchmakingButton.BindClick(HandleCancelMatchmaking);

            if (playerNameInput != null)
            {
                playerNameInput.onEndEdit.RemoveAllListeners();
                playerNameInput.onEndEdit.AddListener(HandleNameEdited);
            }

            if (versionText != null && strings != null)
            {
                versionText.text = strings.versionLabel;
            }
        }

        private void Start()
        {
            var mgr = RoomManager.Instance;
            if (mgr != null && playerNameInput != null)
            {
                playerNameInput.text = mgr.PlayerName;
                initializedName = true;
            }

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
                SetActivePanel(splash: false, menu: true, matchmaking: false);
            }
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
                    SetActivePanel(splash: false, menu: true, matchmaking: false);
                }
                return;
            }

            var mgr = RoomManager.Instance;
            if (mgr == null) return;

            if (!initializedName && playerNameInput != null)
            {
                playerNameInput.text = mgr.PlayerName;
                initializedName = true;
            }

            // If user is inside the themed Private Room flow
            if (showingPrivateBridge)
            {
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
                if (!string.IsNullOrEmpty(mgr.LastError) && menuToast != null)
                {
                    menuToast.Show(mgr.LastError);
                    mgr.ClearError();
                }
            }
            else if (mgr.State == RoomConnectionState.Idle)
            {
                if (mainMenuPanel != null && !mainMenuPanel.activeSelf)
                {
                    SetActivePanel(splash: false, menu: true, matchmaking: false);
                }
            }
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
                if (room != null && room.Object != null && room.Object.IsValid && room.Mode == RoomMode.QuickPlay)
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

            if (room != null && room.Object != null && room.Object.IsValid)
            {
                foreach (var kvp in room.Players)
                {
                    if (kvp.Value.AssignedTeam == Team.TeamA) bluePlayers.Add(kvp.Value);
                    else if (kvp.Value.AssignedTeam == Team.TeamB) orangePlayers.Add(kvp.Value);
                }
            }
            else if (RoomManager.Instance != null)
            {
                bluePlayers.Add(new LobbyPlayerInfo { PlayerName = RoomManager.Instance.PlayerName, AssignedTeam = Team.TeamA, IsReady = true });
            }

            FillTeamSlots(blueSlotCards, bluePlayers, Team.TeamA);
            FillTeamSlots(orangeSlotCards, orangePlayers, Team.TeamB);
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
                    cards[i].SetData(p.PlayerName.ToString(), team, p.IsHost, true, isBot: false, isEmpty: false, strings: strings);
                }
                else
                {
                    string botLabel = strings != null ? strings.botBadge : "BOT";
                    cards[i].SetData(botLabel, team, isHost: false, isReady: false, isBot: true, isEmpty: false, strings: strings);
                }
            }
        }

        private void HandlePlayClicked()
        {
            CommitName();
            ShowMatchmakingPanel();
            RoomManager.Instance?.StartQuickPlay();
        }

        private void HandlePrivateRoomClicked()
        {
            CommitName();
            if (privateRoomController != null)
            {
                showingPrivateBridge = true;
                SetActivePanel(splash: false, menu: false, matchmaking: false);
                privateRoomController.Open();
            }
            else
            {
                showingPrivateBridge = true;
                LobbyDebugUI.SuppressDefaultUI = false;
                SetMenuVisible(false);
            }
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

        private void HandleNameEdited(string value)
        {
            RoomManager.Instance?.SetPlayerName(value);
        }

        private void CommitName()
        {
            if (playerNameInput != null)
            {
                RoomManager.Instance?.SetPlayerName(playerNameInput.text);
            }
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

        private void HandleComingSoonClicked()
        {
            if (menuToast != null)
            {
                string msg = strings != null ? strings.comingSoon : "Coming soon";
                menuToast.Show(msg);
            }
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
