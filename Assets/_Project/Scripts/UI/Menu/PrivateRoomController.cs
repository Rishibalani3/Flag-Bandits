using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.UI
{
    /// <summary>
    /// Phase 8b Step 5: Controls the themed Private Room screens per docs/design/UI_DESIGN.md section 4:
    /// Choice (Create / Join), Join Code (5-letter auto-uppercase input), and Lobby (teams, host settings, ready/start).
    /// </summary>
    public class PrivateRoomController : MonoBehaviour
    {
        private enum SubScreen
        {
            Hidden = 0,
            Choice = 1,
            JoinCode = 2,
            Lobby = 3
        }

        [Header("Theme & Strings")]
        [SerializeField] private UITheme theme;
        [SerializeField] private UIStrings strings;

        [Header("Sub-Panels")]
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private GameObject choicePanel;
        [SerializeField] private GameObject joinCodePanel;
        [SerializeField] private GameObject lobbyPanel;

        [Header("Choice Controls")]
        [SerializeField] private UIButtonWidget createRoomButton;
        [SerializeField] private UIButtonWidget joinRoomCardButton;
        [SerializeField] private UIButtonWidget choiceBackButton;
        [SerializeField] private TMP_Text choiceStatusText;

        [Header("Join Code Controls")]
        [SerializeField] private UICodeInput codeInput;
        [SerializeField] private UIButtonWidget joinConfirmButton;
        [SerializeField] private UIButtonWidget joinBackButton;
        [SerializeField] private TMP_Text joinErrorText;

        [Header("Lobby Header")]
        [SerializeField] private TMP_Text roomCodeText;
        [SerializeField] private UIButtonWidget copyCodeButton;
        [SerializeField] private UIButtonWidget shareCodeButton;
        [SerializeField] private UIButtonWidget leaveLobbyButton;

        [Header("Lobby Teams")]
        [SerializeField] private UIPlayerCard[] blueSlotCards;
        [SerializeField] private UIPlayerCard[] orangeSlotCards;
        [SerializeField] private UIButtonWidget swapTeamButton;

        [Header("Host Settings")]
        [SerializeField] private TMP_Text hostSettingsTitleText;
        [SerializeField] private TMP_Dropdown mapDropdown;
        [SerializeField] private UIStepper timeStepper;
        [SerializeField] private UIStepper capturesStepper;
        [SerializeField] private UIStepper teamSizeStepper;
        [SerializeField] private UIToggle botsToggle;
        [SerializeField] private GameObject botCountsRow;
        [SerializeField] private TMP_Text totalBotsText;
        [SerializeField] private UIStepper blueBotsStepper;
        [SerializeField] private UIStepper orangeBotsStepper;

        [Header("Lobby Actions")]
        [SerializeField] private UIButtonWidget readyButton;
        [SerializeField] private UIButtonWidget startButton;
        [SerializeField] private TMP_Text lobbyStatusText;

        [Header("Feedback")]
        [SerializeField] private UIToast toast;

        public event Action OnClosed;

        private SubScreen currentScreen = SubScreen.Hidden;
        private bool suppressSettingCallbacks;
        private bool dropdownOptionsInitialized;
        private float nextRefreshTime;
        private bool wasConnecting;

        private void Awake()
        {
            if (theme == null) theme = UITheme.LoadFallback();
        }

        private void OnEnable()
        {
            if (createRoomButton != null) createRoomButton.BindClick(HandleCreateClicked);
            if (joinRoomCardButton != null) joinRoomCardButton.BindClick(HandleOpenJoinScreen);
            if (choiceBackButton != null) choiceBackButton.BindClick(Close);

            if (joinConfirmButton != null) joinConfirmButton.BindClick(HandleJoinConfirmClicked);
            if (joinBackButton != null) joinBackButton.BindClick(ShowChoiceScreen);

            if (codeInput != null)
            {
                codeInput.OnCodeChanged -= HandleCodeChanged;
                codeInput.OnCodeChanged += HandleCodeChanged;
                codeInput.OnCodeComplete -= HandleCodeComplete;
                codeInput.OnCodeComplete += HandleCodeComplete;
            }

            if (copyCodeButton != null) copyCodeButton.BindClick(HandleCopyClicked);
            if (shareCodeButton != null) shareCodeButton.BindClick(HandleShareClicked);
            if (leaveLobbyButton != null) leaveLobbyButton.BindClick(HandleLeaveClicked);
            if (swapTeamButton != null) swapTeamButton.BindClick(HandleSwapTeamClicked);
            if (readyButton != null) readyButton.BindClick(HandleReadyClicked);
            if (startButton != null) startButton.BindClick(HandleStartClicked);

            if (mapDropdown != null)
            {
                mapDropdown.onValueChanged.RemoveAllListeners();
                mapDropdown.onValueChanged.AddListener(HandleMapChanged);
            }
            if (timeStepper != null)
            {
                timeStepper.OnValueChanged -= HandleTimeChanged;
                timeStepper.OnValueChanged += HandleTimeChanged;
            }
            if (capturesStepper != null)
            {
                capturesStepper.OnValueChanged -= HandleCapturesChanged;
                capturesStepper.OnValueChanged += HandleCapturesChanged;
            }
            if (teamSizeStepper != null)
            {
                teamSizeStepper.OnValueChanged -= HandleTeamSizeChanged;
                teamSizeStepper.OnValueChanged += HandleTeamSizeChanged;
            }
            if (botsToggle != null)
            {
                botsToggle.OnValueChanged -= HandleBotsToggled;
                botsToggle.OnValueChanged += HandleBotsToggled;
            }
            if (blueBotsStepper != null)
            {
                blueBotsStepper.OnValueChanged -= HandleBlueBotsChanged;
                blueBotsStepper.OnValueChanged += HandleBlueBotsChanged;
            }
            if (orangeBotsStepper != null)
            {
                orangeBotsStepper.OnValueChanged -= HandleOrangeBotsChanged;
                orangeBotsStepper.OnValueChanged += HandleOrangeBotsChanged;
            }
        }

        public void Open()
        {
            if (rootPanel != null) rootPanel.SetActive(true);

            var mgr = RoomManager.Instance;
            if (mgr != null && mgr.State == RoomConnectionState.InLobby && mgr.ActiveMode == RoomMode.PrivateRoom)
            {
                ShowLobbyScreen();
            }
            else
            {
                ShowChoiceScreen();
            }
        }

        public void Close()
        {
            currentScreen = SubScreen.Hidden;
            if (rootPanel != null) rootPanel.SetActive(false);
            if (choicePanel != null) choicePanel.SetActive(false);
            if (joinCodePanel != null) joinCodePanel.SetActive(false);
            if (lobbyPanel != null) lobbyPanel.SetActive(false);
            OnClosed?.Invoke();
        }

        private void Update()
        {
            if (currentScreen == SubScreen.Hidden) return;

            var mgr = RoomManager.Instance;
            if (mgr == null) return;

            bool isConnecting = mgr.State == RoomConnectionState.Connecting && mgr.ActiveMode == RoomMode.PrivateRoom;
            if (isConnecting != wasConnecting)
            {
                wasConnecting = isConnecting;
                RefreshConnectionInteractivity(mgr, isConnecting);
            }

            if (isConnecting)
            {
                string status = string.IsNullOrEmpty(mgr.StatusMessage) ? "Connecting..." : mgr.StatusMessage;
                if (currentScreen == SubScreen.Choice && choiceStatusText != null) choiceStatusText.text = status;
                if (currentScreen == SubScreen.JoinCode && joinErrorText != null)
                {
                    joinErrorText.color = theme != null ? theme.accent : Color.yellow;
                    joinErrorText.text = status;
                }
                return;
            }

            if (mgr.State == RoomConnectionState.Error && mgr.ActiveMode == RoomMode.PrivateRoom)
            {
                string err = string.IsNullOrEmpty(mgr.LastError) ? "Could not connect to room." : mgr.LastError;
                if (currentScreen == SubScreen.JoinCode && joinErrorText != null)
                {
                    joinErrorText.color = theme != null ? theme.danger : Color.red;
                    joinErrorText.text = err;
                }
                else if (currentScreen == SubScreen.Choice && choiceStatusText != null)
                {
                    choiceStatusText.color = theme != null ? theme.danger : Color.red;
                    choiceStatusText.text = err;
                }
                ShowToast(err);
                mgr.ClearError();
                RefreshConnectionInteractivity(mgr, false);
                return;
            }

            if (mgr.State == RoomConnectionState.InLobby && mgr.ActiveMode == RoomMode.PrivateRoom)
            {
                if (currentScreen != SubScreen.Lobby)
                {
                    ShowLobbyScreen();
                }

                if (Time.unscaledTime >= nextRefreshTime)
                {
                    nextRefreshTime = Time.unscaledTime + 0.15f;
                    RefreshLobbyUI();
                }
            }
            else if (currentScreen == SubScreen.Lobby && mgr.State == RoomConnectionState.Idle)
            {
                ShowChoiceScreen();
            }
        }

        private void ShowChoiceScreen()
        {
            currentScreen = SubScreen.Choice;
            SetPanels(choice: true, join: false, lobby: false);
            if (choiceStatusText != null) choiceStatusText.text = string.Empty;
            RefreshConnectionInteractivity(RoomManager.Instance, false);
        }

        private void HandleOpenJoinScreen()
        {
            currentScreen = SubScreen.JoinCode;
            SetPanels(choice: false, join: true, lobby: false);
            if (joinErrorText != null)
            {
                joinErrorText.color = theme != null ? theme.textDim : Color.gray;
                joinErrorText.text = strings != null ? strings.enterCodePrompt : "Enter 5-letter room code";
            }
            if (codeInput != null)
            {
                codeInput.Clear();
            }
            UpdateJoinButtonState();
        }

        private void ShowLobbyScreen()
        {
            currentScreen = SubScreen.Lobby;
            SetPanels(choice: false, join: false, lobby: true);
            dropdownOptionsInitialized = false;
            nextRefreshTime = 0f;
            RefreshLobbyUI();
        }

        private void SetPanels(bool choice, bool join, bool lobby)
        {
            if (choicePanel != null) choicePanel.SetActive(choice);
            if (joinCodePanel != null) joinCodePanel.SetActive(join);
            if (lobbyPanel != null) lobbyPanel.SetActive(lobby);
        }

        private void RefreshConnectionInteractivity(RoomManager mgr, bool isConnecting)
        {
            if (createRoomButton != null) createRoomButton.SetInteractable(!isConnecting);
            if (joinRoomCardButton != null) joinRoomCardButton.SetInteractable(!isConnecting);
            if (joinBackButton != null) joinBackButton.SetInteractable(!isConnecting);
            if (joinConfirmButton != null)
            {
                int expected = mgr != null && mgr.Settings != null ? mgr.Settings.roomCodeLength : 5;
                int len = codeInput != null ? codeInput.Code.Length : 0;
                joinConfirmButton.SetInteractable(!isConnecting && len == expected);
            }
        }

        private void HandleCreateClicked()
        {
            var mgr = RoomManager.Instance;
            if (mgr == null) return;
            if (choiceStatusText != null)
            {
                choiceStatusText.color = theme != null ? theme.accent : Color.yellow;
                choiceStatusText.text = "Creating room...";
            }
            mgr.CreatePrivateRoom();
        }

        private void HandleCodeChanged(string code)
        {
            UpdateJoinButtonState();
            if (joinErrorText != null && theme != null && joinErrorText.color == theme.danger)
            {
                joinErrorText.color = theme.textDim;
                joinErrorText.text = strings != null ? strings.enterCodePrompt : "Enter 5-letter room code";
            }
        }

        private void HandleCodeComplete(string code)
        {
            UpdateJoinButtonState();
        }

        private void UpdateJoinButtonState()
        {
            if (joinConfirmButton == null) return;
            int expected = RoomManager.Instance != null && RoomManager.Instance.Settings != null
                ? RoomManager.Instance.Settings.roomCodeLength
                : 5;
            int len = codeInput != null ? codeInput.Code.Length : 0;
            joinConfirmButton.SetInteractable(len == expected);
        }

        private void HandleJoinConfirmClicked()
        {
            var mgr = RoomManager.Instance;
            if (mgr == null || codeInput == null) return;
            mgr.JoinPrivateRoom(codeInput.Code);
        }

        private void HandleCopyClicked()
        {
            var mgr = RoomManager.Instance;
            if (mgr == null) return;
            mgr.CopyRoomCodeToClipboard();
            ShowToast(strings != null ? strings.codeCopiedToast : "Code copied");
        }

        private void HandleShareClicked()
        {
            var mgr = RoomManager.Instance;
            if (mgr == null || string.IsNullOrEmpty(mgr.ActiveRoomCode)) return;
            string shareMsg = $"Join my Flag Bandits room! Code: {mgr.ActiveRoomCode}";
            GUIUtility.systemCopyBuffer = shareMsg;
            ShowToast("Share message copied");
        }

        private void HandleLeaveClicked()
        {
            RoomManager.Instance?.LeaveRoom(false);
            Close();
        }

        private void HandleSwapTeamClicked()
        {
            NetworkRoomState.Instance?.RequestSwapTeam();
        }

        private void HandleReadyClicked()
        {
            var room = NetworkRoomState.Instance;
            var runner = RoomManager.ActiveRunner;
            if (room == null || room.Object == null || !room.Object.IsValid || runner == null) return;

            bool isReady = false;
            if (room.Players.TryGet(runner.LocalPlayer, out var info))
            {
                isReady = info.IsReady;
            }
            room.RequestSetReady(!isReady);
        }

        private void HandleStartClicked()
        {
            NetworkRoomState.Instance?.RequestStartMatch();
        }

        private void RefreshLobbyUI()
        {
            var room = NetworkRoomState.Instance;
            var runner = RoomManager.ActiveRunner;
            if (room == null || room.Object == null || !room.Object.IsValid)
            {
                if (roomCodeText != null) roomCodeText.text = "Syncing...";
                if (lobbyStatusText != null) lobbyStatusText.text = "Syncing room state...";
                if (startButton != null) startButton.gameObject.SetActive(false);
                return;
            }

            bool isHost = runner != null && runner.IsSharedModeMasterClient;
            string codePrefix = strings != null ? strings.roomCodePrefix : "Room code:";
            if (roomCodeText != null) roomCodeText.text = $"{codePrefix} {room.RoomCode}";

            // Populate teams
            var bluePlayers = new List<LobbyPlayerInfo>();
            var orangePlayers = new List<LobbyPlayerInfo>();
            foreach (var kvp in room.Players)
            {
                if (kvp.Value.AssignedTeam == Team.TeamA) bluePlayers.Add(kvp.Value);
                else if (kvp.Value.AssignedTeam == Team.TeamB) orangePlayers.Add(kvp.Value);
            }

            int blueBots = room.BotsEnabled ? Mathf.Max(0, room.BotsTeamA) : 0;
            int orangeBots = room.BotsEnabled ? Mathf.Max(0, room.BotsTeamB) : 0;
            FillLobbyTeamSlots(blueSlotCards, bluePlayers, blueBots, room.TeamSize, Team.TeamA);
            FillLobbyTeamSlots(orangeSlotCards, orangePlayers, orangeBots, room.TeamSize, Team.TeamB);

            // Host settings
            if (hostSettingsTitleText != null)
            {
                hostSettingsTitleText.text = isHost ? "Host settings" : "Host settings (read-only)";
            }

            EnsureMapDropdownOptions(room.Settings);

            suppressSettingCallbacks = true;
            if (mapDropdown != null)
            {
                mapDropdown.SetValueWithoutNotify(Mathf.Clamp(room.MapIndex, 0, Mathf.Max(0, mapDropdown.options.Count - 1)));
                mapDropdown.interactable = isHost;
            }

            var rs = room.Settings;
            if (timeStepper != null)
            {
                int minT = rs != null ? rs.minMatchTimeMinutes : 2;
                int maxT = rs != null ? rs.maxMatchTimeMinutes : 15;
                string suf = strings != null ? strings.minutesSuffix : " min";
                timeStepper.Configure(strings != null ? strings.timeLabel : "Time", minT, maxT, 1, room.MatchTimeMinutes, suf);
                timeStepper.SetInteractable(isHost);
            }
            if (capturesStepper != null)
            {
                int minC = rs != null ? rs.minCapturesToWin : 1;
                int maxC = rs != null ? rs.maxCapturesToWin : 10;
                capturesStepper.Configure(strings != null ? strings.capturesLabel : "Captures", minC, maxC, 1, room.CapturesToWin);
                capturesStepper.SetInteractable(isHost);
            }
            if (teamSizeStepper != null)
            {
                int minS = rs != null ? rs.minTeamSize : 2;
                int maxS = rs != null ? rs.maxTeamSize : 5;
                teamSizeStepper.Configure(strings != null ? strings.teamSizeLabel : "Team size", minS, maxS, 1, room.TeamSize);
                teamSizeStepper.SetInteractable(isHost);
            }
            if (botsToggle != null)
            {
                botsToggle.Configure(strings != null ? strings.botsLabel : "Bots", room.BotsEnabled);
                botsToggle.SetInteractable(isHost);
            }

            if (botCountsRow != null) botCountsRow.SetActive(room.BotsEnabled);
            if (room.BotsEnabled)
            {
                int maxA = room.GetMaxBotsForTeam(Team.TeamA);
                int maxB = room.GetMaxBotsForTeam(Team.TeamB);
                if (totalBotsText != null)
                {
                    string lbl = strings != null ? strings.totalBotsLabel : "Total bots";
                    totalBotsText.text = $"{lbl}: {room.BotsTeamA + room.BotsTeamB}/{maxA + maxB}";
                }
                if (blueBotsStepper != null)
                {
                    blueBotsStepper.Configure(strings != null ? strings.blueBotsLabel : "Blue bots", 0, maxA, 1, room.BotsTeamA);
                    blueBotsStepper.SetInteractable(isHost);
                }
                if (orangeBotsStepper != null)
                {
                    orangeBotsStepper.Configure(strings != null ? strings.orangeBotsLabel : "Orange bots", 0, maxB, 1, room.BotsTeamB);
                    orangeBotsStepper.SetInteractable(isHost);
                }
            }
            suppressSettingCallbacks = false;

            // Ready / Start buttons
            bool localReady = false;
            if (runner != null && room.Players.TryGet(runner.LocalPlayer, out var myInfo))
            {
                localReady = myInfo.IsReady;
            }

            if (readyButton != null)
            {
                string readyLabel = localReady
                    ? (strings != null ? strings.unreadyButton : "UNREADY")
                    : (strings != null ? strings.readyButton : "READY");
                readyButton.SetText(readyLabel);
                if (theme != null)
                {
                    readyButton.SetColors(
                        localReady ? theme.panelLight : theme.success,
                        localReady ? theme.text : theme.darkTextOnAccent);
                }
            }

            if (startButton != null)
            {
                startButton.gameObject.SetActive(isHost);
                bool canStart = room.CanStartMatch(out string reason);
                startButton.SetInteractable(canStart);
                if (lobbyStatusText != null)
                {
                    if (isHost)
                    {
                        lobbyStatusText.text = canStart ? "All players ready!" : reason;
                        if (theme != null) lobbyStatusText.color = canStart ? theme.success : theme.accent;
                    }
                    else
                    {
                        lobbyStatusText.text = "Waiting for host to start...";
                        if (theme != null) lobbyStatusText.color = theme.textDim;
                    }
                }
            }
        }

        private void FillLobbyTeamSlots(UIPlayerCard[] cards, List<LobbyPlayerInfo> humans, int botCount, int teamSize, Team team)
        {
            if (cards == null) return;
            int shownCount = Mathf.Clamp(teamSize, 2, cards.Length);

            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i] == null) continue;
                bool activeSlot = i < shownCount || i < humans.Count + botCount;
                cards[i].gameObject.SetActive(activeSlot);
                if (!activeSlot) continue;

                if (i < humans.Count)
                {
                    var p = humans[i];
                    cards[i].SetData(p.PlayerName.ToString(), team, p.IsHost, p.IsReady, isBot: false, isEmpty: false, strings: strings);
                }
                else if (i < humans.Count + botCount)
                {
                    int botNum = i - humans.Count + 1;
                    cards[i].SetData($"Bot {botNum}", team, isHost: false, isReady: true, isBot: true, isEmpty: false, strings: strings);
                }
                else
                {
                    cards[i].SetData(string.Empty, team, isHost: false, isReady: false, isBot: false, isEmpty: true, strings: strings);
                }
            }
        }

        private void EnsureMapDropdownOptions(RoomSettings rs)
        {
            if (mapDropdown == null || dropdownOptionsInitialized) return;
            dropdownOptionsInitialized = true;

            var options = new List<TMP_Dropdown.OptionData>();
            if (rs != null && rs.availableMapLabels != null && rs.availableMapLabels.Length > 0)
            {
                foreach (string lbl in rs.availableMapLabels)
                {
                    options.Add(new TMP_Dropdown.OptionData(lbl));
                }
            }
            else
            {
                options.Add(new TMP_Dropdown.OptionData(strings != null ? strings.mapRuinedTown : "Ruined Town"));
            }

            mapDropdown.ClearOptions();
            mapDropdown.AddOptions(options);
        }

        private void HandleMapChanged(int idx) => PushHostSettings(mapIdx: idx);
        private void HandleTimeChanged(int val) => PushHostSettings(timeMinutes: val);
        private void HandleCapturesChanged(int val) => PushHostSettings(captures: val);
        private void HandleTeamSizeChanged(int val) => PushHostSettings(teamSize: val);
        private void HandleBlueBotsChanged(int val) => PushHostSettings(botsA: val);
        private void HandleOrangeBotsChanged(int val) => PushHostSettings(botsB: val);

        private void HandleBotsToggled(bool enabled)
        {
            var room = NetworkRoomState.Instance;
            if (suppressSettingCallbacks || room == null || room.Object == null || !room.Object.IsValid) return;

            int botsA = room.BotsTeamA;
            int botsB = room.BotsTeamB;
            if (enabled && botsA == 0 && botsB == 0)
            {
                int perTeam = room.Settings != null ? Mathf.Max(0, room.Settings.defaultPrivateBotsPerTeam) : 1;
                botsA = Mathf.Min(perTeam, room.GetMaxBotsForTeam(Team.TeamA));
                botsB = Mathf.Min(perTeam, room.GetMaxBotsForTeam(Team.TeamB));
            }
            PushHostSettings(botsEnabled: enabled, botsA: botsA, botsB: botsB);
        }

        private void PushHostSettings(
            int? timeMinutes = null,
            int? captures = null,
            int? teamSize = null,
            bool? botsEnabled = null,
            int? botsA = null,
            int? botsB = null,
            int? mapIdx = null)
        {
            if (suppressSettingCallbacks) return;
            var room = NetworkRoomState.Instance;
            var runner = RoomManager.ActiveRunner;
            if (room == null || room.Object == null || !room.Object.IsValid) return;
            if (runner == null || !runner.IsSharedModeMasterClient) return;

            room.RequestUpdateSettings(
                timeMinutes ?? room.MatchTimeMinutes,
                captures ?? room.CapturesToWin,
                teamSize ?? room.TeamSize,
                botsEnabled ?? (bool)room.BotsEnabled,
                botsA ?? room.BotsTeamA,
                botsB ?? room.BotsTeamB,
                mapIdx ?? room.MapIndex);
        }

        private void ShowToast(string message)
        {
            if (toast != null && !string.IsNullOrEmpty(message))
            {
                toast.Show(message);
            }
        }
    }
}
