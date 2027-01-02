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

        public event Action OnClosed;

        private SubScreen currentScreen = SubScreen.Hidden;
        private bool suppressSettingCallbacks;
        private bool dropdownOptionsInitialized;
        private float nextRefreshTime;
        private bool wasConnecting;

        // Match the LobbyPanel team columns in MainMenuCanvas.prefab.
        private const int PrefabCardsPerTeam = 5;
        private const float LobbyCardTop = -88f;
        private const float LobbyCardPitch = 68f;
        private string lastCode = string.Empty;
        private bool showingJoinProblem;

        private void Awake()
        {
            if (theme == null) theme = UITheme.LoadFallback();
        }

        private void OnEnable()
        {
            if (createRoomButton != null) createRoomButton.BindClick(HandleCreateClicked);
            if (joinRoomCardButton != null) joinRoomCardButton.BindClick(HandleOpenJoinScreen);
            if (choiceBackButton != null) choiceBackButton.BindClick(HandleBack);

            if (joinConfirmButton != null) joinConfirmButton.BindClick(HandleJoinConfirmClicked);
            if (joinBackButton != null) joinBackButton.BindClick(HandleBack);

            if (codeInput != null)
            {
                codeInput.OnCodeChanged -= HandleCodeChanged;
                codeInput.OnCodeChanged += HandleCodeChanged;
                codeInput.OnCodeComplete -= HandleCodeComplete;
                codeInput.OnCodeComplete += HandleCodeComplete;
                codeInput.OnInvalidCharacter -= HandleInvalidCharacter;
                codeInput.OnInvalidCharacter += HandleInvalidCharacter;
            }

            if (copyCodeButton != null) copyCodeButton.BindClick(HandleCopyClicked);
            if (shareCodeButton != null) shareCodeButton.BindClick(HandleShareClicked);
            if (leaveLobbyButton != null) leaveLobbyButton.BindClick(AskLeaveRoom);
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
            wasConnecting = false;
            if (rootPanel != null) rootPanel.SetActive(false);
            if (choicePanel != null) choicePanel.SetActive(false);
            if (joinCodePanel != null) joinCodePanel.SetActive(false);
            if (lobbyPanel != null) lobbyPanel.SetActive(false);
            OnClosed?.Invoke();
        }

        /// <summary>
        /// On-screen BACK, Android back and Escape: cancels a connection attempt first, then goes one screen back.
        /// </summary>
        public void HandleBack()
        {
            var mgr = RoomManager.Instance;
            if (mgr != null && mgr.State == RoomConnectionState.Connecting)
            {
                mgr.LeaveRoom(false);
                if (currentScreen == SubScreen.JoinCode) ShowJoinPrompt();
                else ShowChoiceScreen();
                return;
            }

            switch (currentScreen)
            {
                case SubScreen.JoinCode:
                    ShowChoiceScreen();
                    break;
                case SubScreen.Lobby:
                    if (mapDropdown != null && mapDropdown.IsExpanded) mapDropdown.Hide();
                    else AskLeaveRoom();
                    break;
                default:
                    Close();
                    break;
            }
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
                RefreshConnectionInteractivity(isConnecting);
            }

            if (isConnecting)
            {
                string status = string.IsNullOrEmpty(mgr.StatusMessage) ? "Connecting..." : mgr.StatusMessage;
                if (currentScreen == SubScreen.Choice && choiceStatusText != null)
                {
                    choiceStatusText.color = theme != null ? theme.accent : Color.yellow;
                    choiceStatusText.text = status;
                }
                if (currentScreen == SubScreen.JoinCode && joinErrorText != null)
                {
                    joinErrorText.color = theme != null ? theme.accent : Color.yellow;
                    joinErrorText.text = status;
                }
                return;
            }

            if (mgr.State == RoomConnectionState.Error && MenuController.TryTakeFailure(mgr, out RoomFailure failure))
            {
                string shortText = ConnectionMessages.GetTitle(failure);
                if (currentScreen == SubScreen.JoinCode)
                {
                    ShowJoinProblem(shortText);
                }
                else if (currentScreen == SubScreen.Choice && choiceStatusText != null)
                {
                    choiceStatusText.color = theme != null ? theme.danger : Color.red;
                    choiceStatusText.text = shortText;
                }
                RefreshConnectionInteractivity(false);
                ConnectionMessages.Show(failure, MenuController.RetryConnection, null);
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
            RefreshConnectionInteractivity(false);
        }

        private void HandleOpenJoinScreen()
        {
            currentScreen = SubScreen.JoinCode;
            SetPanels(choice: false, join: true, lobby: false);
            ShowJoinPrompt();
            if (codeInput != null)
            {
                codeInput.Clear();
            }
            UpdateJoinButtonState();
        }

        private void ShowJoinPrompt()
        {
            showingJoinProblem = false;
            if (joinErrorText == null) return;
            joinErrorText.color = theme != null ? theme.textDim : Color.gray;
            joinErrorText.text = strings != null ? strings.enterCodePrompt : "Enter 5-letter room code";
        }

        private void ShowJoinProblem(string problem)
        {
            showingJoinProblem = true;
            if (joinErrorText == null) return;
            joinErrorText.color = theme != null ? theme.danger : Color.red;
            joinErrorText.text = problem;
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

        private void RefreshConnectionInteractivity(bool isConnecting)
        {
            if (createRoomButton != null) createRoomButton.SetInteractable(!isConnecting);
            if (joinRoomCardButton != null) joinRoomCardButton.SetInteractable(!isConnecting);
            if (joinConfirmButton != null) joinConfirmButton.SetInteractable(!isConnecting);
            UpdateJoinButtonState();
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
            // Phone keyboards also report a change after a rejected character. Keep the explanation then.
            if (code == lastCode) return;
            lastCode = code;
            if (showingJoinProblem) ShowJoinPrompt();
        }

        private void HandleInvalidCharacter()
        {
            ShowJoinProblem("Room codes use letters only");
        }

        private void HandleCodeComplete(string code)
        {
            UpdateJoinButtonState();
        }

        private void UpdateJoinButtonState()
        {
            // Stays tappable when the code is incomplete, so a tap can explain what is missing.
            SetLooksReady(joinConfirmButton, codeInput != null && codeInput.Code.Length == RoomCodeLength);
        }

        private void SetLooksReady(UIButtonWidget button, bool ready)
        {
            if (button == null || theme == null) return;
            button.SetColors(ready ? theme.accent : theme.panelLight, ready ? theme.darkTextOnAccent : theme.textDim);
        }

        private static int RoomCodeLength
        {
            get
            {
                var mgr = RoomManager.Instance;
                return mgr != null && mgr.Settings != null ? mgr.Settings.roomCodeLength : 5;
            }
        }

        // Null when the code can be sent.
        private static string GetCodeProblem(string code, RoomSettings settings)
        {
            if (code.Length < RoomCodeLength) return $"Enter all {RoomCodeLength} letters ({code.Length}/{RoomCodeLength})";
            if (settings == null || string.IsNullOrEmpty(settings.roomCodeAlphabet)) return null;
            foreach (char c in code)
            {
                if (settings.roomCodeAlphabet.IndexOf(c) < 0) return $"Codes never use the letter {c}. Check it again.";
            }
            return null;
        }

        private void HandleJoinConfirmClicked()
        {
            var mgr = RoomManager.Instance;
            if (mgr == null || codeInput == null) return;

            string problem = GetCodeProblem(codeInput.Code, mgr.Settings);
            if (problem != null)
            {
                ShowJoinProblem(problem);
                return;
            }
            mgr.JoinPrivateRoom(codeInput.Code);
        }

        private void HandleCopyClicked()
        {
            var mgr = RoomManager.Instance;
            if (mgr == null) return;
            mgr.CopyRoomCodeToClipboard();
            AppDialogs.ShowToast(strings != null ? strings.codeCopiedToast : "Code copied");
        }

        private void HandleShareClicked()
        {
            var mgr = RoomManager.Instance;
            if (mgr == null || string.IsNullOrEmpty(mgr.ActiveRoomCode)) return;
            string shareMsg = $"Join my Flag Bandits room! Code: {mgr.ActiveRoomCode}";
            GUIUtility.systemCopyBuffer = shareMsg;
            AppDialogs.ShowToast("Share message copied");
        }

        private void AskLeaveRoom()
        {
            AppDialogs.ShowPopup("Leave room?", "You will leave this room and go back to the menu.", "LEAVE", LeaveRoom, "STAY");
        }

        private void LeaveRoom()
        {
            RoomManager.Instance?.LeaveRoom(false);
            Close();
        }

        private void HandleSwapTeamClicked()
        {
            var room = NetworkRoomState.Instance;
            var runner = RoomManager.ActiveRunner;
            if (room == null || room.Object == null || !room.Object.IsValid || runner == null) return;

            if (room.Players.TryGet(runner.LocalPlayer, out var me))
            {
                Team target = me.AssignedTeam == Team.TeamA ? Team.TeamB : Team.TeamA;
                room.GetTeamCounts(out int teamA, out int teamB);
                if ((target == Team.TeamA ? teamA : teamB) >= room.TeamSize)
                {
                    AppDialogs.ShowToast("The other team is full");
                    return;
                }
            }
            room.RequestSwapTeam();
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
            var room = NetworkRoomState.Instance;
            if (room == null || room.Object == null || !room.Object.IsValid) return;

            if (!room.CanStartMatch(out string reason))
            {
                AppDialogs.ShowToast(string.IsNullOrEmpty(reason) ? "The match cannot start yet" : reason);
                return;
            }
            room.RequestStartMatch();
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

            // Real teams behind the two columns: the viewer's own team is always the blue one.
            MenuController.SyncTeamView(room);
            Team blueSide = TeamView.ToDisplay(Team.TeamA);
            Team orangeSide = TeamView.ToDisplay(Team.TeamB);
            var bluePlayers = new List<LobbyPlayerInfo>();
            var orangePlayers = new List<LobbyPlayerInfo>();
            foreach (var kvp in room.Players)
            {
                if (kvp.Value.AssignedTeam == blueSide) bluePlayers.Add(kvp.Value);
                else if (kvp.Value.AssignedTeam == orangeSide) orangePlayers.Add(kvp.Value);
            }

            int blueBots = room.BotsEnabled ? Mathf.Max(0, GetBots(room, blueSide)) : 0;
            int orangeBots = room.BotsEnabled ? Mathf.Max(0, GetBots(room, orangeSide)) : 0;
            FillLobbyTeamSlots(ref blueSlotCards, bluePlayers, blueBots, room.TeamSize, blueSide);
            FillLobbyTeamSlots(ref orangeSlotCards, orangePlayers, orangeBots, room.TeamSize, orangeSide);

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
                int maxS = rs != null ? rs.GetMaxTeamSize(room.MapIndex) : 5;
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
                int maxBlue = room.GetMaxBotsForTeam(blueSide);
                int maxOrange = room.GetMaxBotsForTeam(orangeSide);
                if (totalBotsText != null)
                {
                    string lbl = strings != null ? strings.totalBotsLabel : "Total bots";
                    totalBotsText.text = $"{lbl}: {room.BotsTeamA + room.BotsTeamB}/{maxBlue + maxOrange}";
                }
                if (blueBotsStepper != null)
                {
                    blueBotsStepper.Configure(strings != null ? strings.blueBotsLabel : "Blue bots", 0, maxBlue, 1, GetBots(room, blueSide));
                    blueBotsStepper.SetInteractable(isHost);
                }
                if (orangeBotsStepper != null)
                {
                    orangeBotsStepper.Configure(strings != null ? strings.orangeBotsLabel : "Red bots", 0, maxOrange, 1, GetBots(room, orangeSide));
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
                SetLooksReady(startButton, canStart); // still tappable: a tap explains why it cannot start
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

        private static int GetBots(NetworkRoomState room, Team team)
        {
            return team == Team.TeamA ? room.BotsTeamA : room.BotsTeamB;
        }

        private void FillLobbyTeamSlots(ref UIPlayerCard[] cards, List<LobbyPlayerInfo> humans, int botCount, int teamSize, Team team)
        {
            if (cards == null) return;
            FitCards(ref cards, teamSize);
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
                    cards[i].SetData(p.PlayerName.ToString(), team, p.IsHost, p.IsReady, isBot: false, isEmpty: false, strings: strings, badge: p.Badge);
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

        // The prefab has five cards per team. Bigger teams get copies, and all cards shrink to fit the column.
        private static void FitCards(ref UIPlayerCard[] cards, int teamSize)
        {
            if (cards.Length < 2 || cards[0] == null || cards[1] == null) return;

            var first = (RectTransform)cards[0].transform;
            if (cards.Length < teamSize)
            {
                int existing = cards.Length;
                Array.Resize(ref cards, teamSize);
                for (int i = existing; i < teamSize; i++)
                {
                    cards[i] = Instantiate(cards[0], first.parent);
                    cards[i].name = $"Slot_{i + 1}";
                }
            }

            float scale = Mathf.Min(1f, (float)PrefabCardsPerTeam / teamSize);
            float top = LobbyCardTop + first.sizeDelta.y * 0.5f;
            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i] == null) continue;
                var rt = (RectTransform)cards[i].transform;
                rt.localScale = Vector3.one * scale;
                rt.anchoredPosition = new Vector2(first.anchoredPosition.x, top - (first.sizeDelta.y * 0.5f + i * LobbyCardPitch) * scale);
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

        private void HandleMapChanged(int idx)
        {
            var room = NetworkRoomState.Instance;
            bool isRoomReady = room != null && room.Object != null && room.Object.IsValid;
            if (!suppressSettingCallbacks && isRoomReady && !room.FitsOnMap(idx))
            {
                // The next refresh puts the dropdown back.
                int max = room.Settings.GetMaxTeamSize(idx);
                AppDialogs.ShowToast($"{room.Settings.GetMapLabel(idx)} allows {max} per team. Someone has to switch or leave");
                return;
            }
            PushHostSettings(mapIdx: idx);
        }

        private void HandleTimeChanged(int val) => PushHostSettings(timeMinutes: val);
        private void HandleCapturesChanged(int val) => PushHostSettings(captures: val);
        private void HandleTeamSizeChanged(int val) => PushHostSettings(teamSize: val);
        private void HandleBlueBotsChanged(int val) => PushBots(TeamView.ToDisplay(Team.TeamA), val);
        private void HandleOrangeBotsChanged(int val) => PushBots(TeamView.ToDisplay(Team.TeamB), val);

        private void PushBots(Team realTeam, int count)
        {
            if (realTeam == Team.TeamA) PushHostSettings(botsA: count);
            else PushHostSettings(botsB: count);
        }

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
    }
}
