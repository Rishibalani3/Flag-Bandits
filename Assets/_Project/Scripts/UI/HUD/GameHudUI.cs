using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Economy;
using FlagBandits.Gameplay;
using FlagBandits.Network;
using FlagBandits.Player;

namespace FlagBandits.UI
{
    /// <summary>
    /// Top-level In-Game HUD controller (Phase 8b Step 2) built from Prefabs/UI/.
    /// Drives top scoreboard, countdown timer, flag status icons, off-screen flag arrows,
    /// banners + confetti, contextual action prompts, and child health/killfeed/feedback views.
    /// </summary>
    public class GameHudUI : MonoBehaviour
    {
        [Header("Theme & Strings")]
        [SerializeField] private UITheme theme;
        [SerializeField] private UIStrings strings;

        [Header("Top Scoreboard & Flags")]
        [SerializeField] private TMP_Text blueScoreText;
        [SerializeField] private TMP_Text orangeScoreText;
        [SerializeField] private TMP_Text matchTimerText;
        [SerializeField] private TMP_Text scoreTargetText;
        [SerializeField] private UIFlagStatusIcon blueFlagStatus;
        [SerializeField] private UIFlagStatusIcon orangeFlagStatus;
        [SerializeField] private UIButtonWidget pauseButton;

        [Header("World & Edge Indicators")]
        [SerializeField] private RectTransform safeAreaRect;
        [SerializeField] private UIOffscreenArrow blueOffscreenArrow;
        [SerializeField] private UIOffscreenArrow orangeOffscreenArrow;

        [Header("Announcements & Prompts")]
        [SerializeField] private UIBanner eventBanner;
        [SerializeField] private UIConfettiBurst captureConfetti;
        [SerializeField] private UIToast hudToast;
        [SerializeField] private GameObject contextPromptRoot;
        [SerializeField] private TMP_Text contextPromptText;

        [Header("Child Controllers")]
        [SerializeField] private HudHealthWeaponBar healthWeaponBar;
        [SerializeField] private HudFeedbackOverlay feedbackOverlay;
        [SerializeField] private UIPopup pausePopup;
        [SerializeField] private UIPopup confirmLeavePopup;
        [SerializeField] private ScoreboardOverlayUI scoreboardOverlay;
        [SerializeField] private SettingsPanelUI settingsPanel;

        private NetworkMatchManager boundMatch;
        // Display sides: "blue" is the viewer's own team and "orange" is the enemy (see TeamView).
        private NetworkFlag boundBlueFlag;
        private NetworkFlag boundOrangeFlag;
        private int lastTeamAScore;
        private int lastTeamBScore;
        private int lastShownSeconds = -1;
        private int lastScoreToWin = -1;
        private Coroutine bluePopTween;
        private Coroutine orangePopTween;
        private float nextHeartbeatTime;
        private float nextFootstepTime;
        private GameObject editControlsPauseButton;
        private bool wasEditingLayout;

        // Reference px: clear of the default touch buttons (UI_DESIGN.md 7.2) and one arrow apart.
        private const float TouchControlsTop = 500f;
        private const float ArrowStackSpacing = 125f;
        private const float PauseCardExtraHeight = 150f;
        private const float ScrimOverscan = 400f;
        private bool pauseLaidOut;
        private CaptureEffectPlayer captureEffects;

        private void OnEnable()
        {
            EnsureEventSystem();
            if (theme == null) theme = UITheme.LoadFallback();
            HudEvents.SetGameHudActive(true);
            HudEvents.OnToastRequested += HandleToastRequested;
            TeamView.OnChanged += HandleTeamViewChanged;
            if (pauseButton != null) pauseButton.BindClick(HandlePauseClicked);

            if (GetComponent<DamageNumberOverlay>() == null) gameObject.AddComponent<DamageNumberOverlay>();
            if (GetComponent<KillStreakTracker>() == null) gameObject.AddComponent<KillStreakTracker>();
            if (GetComponent<BuggyHealthBars>() == null) gameObject.AddComponent<BuggyHealthBars>();
            if (GetComponent<TeamMaterialSwapper>() == null) gameObject.AddComponent<TeamMaterialSwapper>();
            if (captureEffects == null) captureEffects = gameObject.AddComponent<CaptureEffectPlayer>();
            EnsurePingIndicator();
        }

        private void OnDisable()
        {
            HudEvents.SetGameHudActive(false);
            HudEvents.OnToastRequested -= HandleToastRequested;
            TeamView.OnChanged -= HandleTeamViewChanged;
            UnbindMatch();
            UnbindFlags();
        }

        private void EnsurePingIndicator()
        {
            var ping = GetComponent<HudPingIndicator>();
            if (ping == null) ping = gameObject.AddComponent<HudPingIndicator>();
            ping.Build(safeAreaRect, pauseButton != null ? pauseButton.transform as RectTransform : null, theme);
        }

        private void HandleTeamViewChanged()
        {
            UnbindFlags();
            BindFlagsIfNeeded();
            if (boundMatch != null && boundMatch.Object != null && boundMatch.Object.IsValid)
            {
                RefreshScoreTexts(boundMatch.TeamAScore, boundMatch.TeamBScore);
            }
        }

        private void Update()
        {
            BindMatchIfNeeded();
            BindFlagsIfNeeded();

            NetworkPlayer localPlayer = NetworkPlayer.LocalHumanPlayer;
            UpdateScoreAndTimer();
            UpdateFlagStatuses();
            UpdateOffscreenArrows(localPlayer);
            UpdateContextPrompt();

            if (healthWeaponBar != null) healthWeaponBar.Refresh(localPlayer);
            if (feedbackOverlay != null) feedbackOverlay.Refresh(localPlayer, boundBlueFlag, boundOrangeFlag);

            UpdateCombatJuiceAudio(localPlayer);
            HandleBackPressed();
        }

        // Android back arrives as the Escape key. It closes the top-most window first, then opens pause.
        private void HandleBackPressed()
        {
            // The editor may already have closed itself on this same key press.
            bool editorHadFocus = wasEditingLayout || MobileInputState.IsEditingLayout;
            wasEditingLayout = MobileInputState.IsEditingLayout;
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if (AppDialogs.TryDismissPopup()) return;
            if (editorHadFocus) return;

            if (confirmLeavePopup != null && confirmLeavePopup.gameObject.activeSelf)
            {
                confirmLeavePopup.Hide();
                ResumeFromPause();
                return;
            }
            if (pausePopup != null && pausePopup.gameObject.activeSelf)
            {
                pausePopup.Hide();
                ResumeFromPause();
                return;
            }

            NetworkPlayer local = NetworkPlayer.LocalHumanPlayer;
            var movement = local != null ? local.GetComponent<PlayerMovement>() : null;
            bool operatingMortar = movement != null && movement.IsOperatingMortar;
            bool matchEnded = boundMatch != null && boundMatch.State == MatchState.Ended;
            if (!operatingMortar && !matchEnded) HandlePauseClicked();
        }

        private void ResumeFromPause()
        {
            CrosshairUI.SetVisible(true);
            if (!MobileInputState.ShouldShowTouchControls)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void UpdateCombatJuiceAudio(NetworkPlayer localPlayer)
        {
            if (localPlayer == null || localPlayer.IsDead) return;

            var nh = localPlayer.GetComponent<NetworkHealth>();
            if (nh != null && nh.MaxHealth > 0f && nh.CurrentHealth / nh.MaxHealth < 0.30f)
            {
                if (Time.unscaledTime >= nextHeartbeatTime)
                {
                    nextHeartbeatTime = Time.unscaledTime + 0.95f;
                    UISoundEffects.PlayHeartbeat();
                }
            }

            var pm = localPlayer.GetComponent<PlayerMovement>();
            if (pm != null && pm.enabled && pm.IsGrounded && pm.IsMoving && !pm.IsClimbingLadder)
            {
                if (Time.unscaledTime >= nextFootstepTime)
                {
                    bool sprinting = pm.Velocity.magnitude > 7.2f;
                    nextFootstepTime = Time.unscaledTime + (sprinting ? 0.27f : 0.38f);
                    UISoundEffects.PlayFootstep();
                }
            }
        }

        private void BindMatchIfNeeded()
        {
            var current = NetworkMatchManager.Instance;
            if (current == boundMatch) return;

            UnbindMatch();
            if (current != null && current.Object != null && current.Object.IsValid)
            {
                boundMatch = current;
                lastTeamAScore = current.TeamAScore;
                lastTeamBScore = current.TeamBScore;
                boundMatch.OnScoreChanged += HandleScoreChanged;
                boundMatch.OnMatchEnded += HandleMatchEnded;
                boundMatch.OnMatchRestarted += HandleMatchRestarted;
                RefreshScoreTexts(lastTeamAScore, lastTeamBScore);
            }
        }

        private void UnbindMatch()
        {
            if (boundMatch == null) return;
            boundMatch.OnScoreChanged -= HandleScoreChanged;
            boundMatch.OnMatchEnded -= HandleMatchEnded;
            boundMatch.OnMatchRestarted -= HandleMatchRestarted;
            boundMatch = null;
        }

        private void BindFlagsIfNeeded()
        {
            if (boundBlueFlag == null || boundBlueFlag.Object == null || !boundBlueFlag.Object.IsValid)
            {
                var found = NetworkFlag.FindFlag(TeamView.ToDisplay(Team.TeamA));
                if (found != boundBlueFlag)
                {
                    if (boundBlueFlag != null) boundBlueFlag.OnFlagStateChanged -= HandleFlagStateChanged;
                    boundBlueFlag = found;
                    if (boundBlueFlag != null) boundBlueFlag.OnFlagStateChanged += HandleFlagStateChanged;
                }
            }

            if (boundOrangeFlag == null || boundOrangeFlag.Object == null || !boundOrangeFlag.Object.IsValid)
            {
                var found = NetworkFlag.FindFlag(TeamView.ToDisplay(Team.TeamB));
                if (found != boundOrangeFlag)
                {
                    if (boundOrangeFlag != null) boundOrangeFlag.OnFlagStateChanged -= HandleFlagStateChanged;
                    boundOrangeFlag = found;
                    if (boundOrangeFlag != null) boundOrangeFlag.OnFlagStateChanged += HandleFlagStateChanged;
                }
            }
        }

        private void UnbindFlags()
        {
            if (boundBlueFlag != null) boundBlueFlag.OnFlagStateChanged -= HandleFlagStateChanged;
            if (boundOrangeFlag != null) boundOrangeFlag.OnFlagStateChanged -= HandleFlagStateChanged;
            boundBlueFlag = null;
            boundOrangeFlag = null;
        }

        private void UpdateScoreAndTimer()
        {
            if (boundMatch == null || boundMatch.Object == null || !boundMatch.Object.IsValid) return;

            if (matchTimerText != null)
            {
                if (boundMatch.State == MatchState.Playing)
                {
                    int secs = Mathf.Max(0, Mathf.CeilToInt(boundMatch.GetRemainingMatchTime()));
                    if (secs != lastShownSeconds)
                    {
                        lastShownSeconds = secs;
                        matchTimerText.text = $"{secs / 60:0}:{secs % 60:00}";
                    }
                }
                else if (lastShownSeconds != -2)
                {
                    lastShownSeconds = -2;
                    matchTimerText.text = "0:00";
                }
            }

            if (scoreTargetText != null && boundMatch.ScoreToWin != lastScoreToWin)
            {
                lastScoreToWin = boundMatch.ScoreToWin;
                scoreTargetText.text = $"First to {lastScoreToWin}";
            }
        }

        private void UpdateFlagStatuses()
        {
            UpdateSingleFlagStatus(blueFlagStatus, TeamView.ToDisplay(Team.TeamA), boundBlueFlag);
            UpdateSingleFlagStatus(orangeFlagStatus, TeamView.ToDisplay(Team.TeamB), boundOrangeFlag);
        }

        private void UpdateSingleFlagStatus(UIFlagStatusIcon widget, Team team, NetworkFlag flag)
        {
            if (widget == null) return;
            if (flag == null || flag.Object == null || !flag.Object.IsValid)
            {
                widget.SetStatus(team, FlagState.AtBase, string.Empty, 0f, strings);
                return;
            }

            string carrierName = string.Empty;
            if (flag.State == FlagState.Carried && NetworkPlayer.TryGetPlayer(flag.CarrierId, out var carrier))
            {
                carrierName = carrier.DisplayName;
            }

            float dropDelay = flag.Settings != null && flag.Settings.flagDroppedReturnDelay > 0f
                ? flag.Settings.flagDroppedReturnDelay
                : 10f;
            float progress = flag.State == FlagState.Dropped
                ? Mathf.Clamp01(flag.GetRemainingReturnTime() / dropDelay)
                : 0f;

            widget.SetStatus(team, flag.State, carrierName, progress, strings);
        }

        private void UpdateOffscreenArrows(NetworkPlayer localPlayer)
        {
            Camera cam = Camera.main;
            bool hideAll = localPlayer == null || localPlayer.IsDead || cam == null;
            if (boundMatch != null && boundMatch.State == MatchState.Ended) hideAll = true;

            if (blueOffscreenArrow != null)
            {
                if (hideAll || boundBlueFlag == null) blueOffscreenArrow.gameObject.SetActive(false);
                else blueOffscreenArrow.UpdateIndicator(boundBlueFlag.transform.position + Vector3.up * 1.2f, cam, safeAreaRect, TeamView.ToDisplay(Team.TeamA));
            }

            if (orangeOffscreenArrow != null)
            {
                if (hideAll || boundOrangeFlag == null) orangeOffscreenArrow.gameObject.SetActive(false);
                else orangeOffscreenArrow.UpdateIndicator(boundOrangeFlag.transform.position + Vector3.up * 1.2f, cam, safeAreaRect, TeamView.ToDisplay(Team.TeamB));
            }

            SeparateOverlappingArrows();
            if (MobileInputState.ShouldShowTouchControls)
            {
                KeepArrowAboveControls(blueOffscreenArrow, 0f);
                KeepArrowAboveControls(orangeOffscreenArrow, ArrowStackSpacing);
            }
        }

        // The thumbs and buttons fill both lower corners on touch, so side arrows stay above them.
        private void KeepArrowAboveControls(UIOffscreenArrow arrow, float stackOffset)
        {
            if (arrow == null || !arrow.gameObject.activeSelf || safeAreaRect == null) return;
            var rt = arrow.transform as RectTransform;
            Vector2 pos = rt.anchoredPosition;
            if (Mathf.Abs(pos.x) < safeAreaRect.rect.width * 0.25f) return;

            float lowest = -safeAreaRect.rect.height * 0.5f + TouchControlsTop;
            bool bothOnThisSide = blueOffscreenArrow != null && orangeOffscreenArrow != null
                && blueOffscreenArrow.gameObject.activeSelf && orangeOffscreenArrow.gameObject.activeSelf
                && Mathf.Sign(((RectTransform)blueOffscreenArrow.transform).anchoredPosition.x)
                    == Mathf.Sign(((RectTransform)orangeOffscreenArrow.transform).anchoredPosition.x);
            float minY = lowest + (bothOnThisSide ? stackOffset : 0f);
            if (pos.y < minY) rt.anchoredPosition = new Vector2(pos.x, minY);
        }

        private void SeparateOverlappingArrows()
        {
            if (blueOffscreenArrow == null || orangeOffscreenArrow == null) return;
            if (!blueOffscreenArrow.gameObject.activeSelf || !orangeOffscreenArrow.gameObject.activeSelf) return;

            var blueRt = blueOffscreenArrow.transform as RectTransform;
            var orangeRt = orangeOffscreenArrow.transform as RectTransform;
            if (blueRt == null || orangeRt == null) return;

            Vector2 delta = orangeRt.anchoredPosition - blueRt.anchoredPosition;
            const float minSpacing = 112f;
            if (delta.sqrMagnitude >= minSpacing * minSpacing) return;

            Vector2 mid = (blueRt.anchoredPosition + orangeRt.anchoredPosition) * 0.5f;
            float halfW = safeAreaRect != null ? Mathf.Max(120f, safeAreaRect.rect.width * 0.5f - 88f) : 800f;
            float halfH = safeAreaRect != null ? Mathf.Max(120f, safeAreaRect.rect.height * 0.5f - 88f) : 400f;

            // Spread vertically when near left/right edges, horizontally when near top/bottom edges.
            bool nearVerticalEdge = Mathf.Abs(mid.x) > halfW * 0.8f;
            if (nearVerticalEdge)
            {
                float sign = delta.y >= 0f ? 1f : -1f;
                blueRt.anchoredPosition = new Vector2(mid.x, Mathf.Clamp(mid.y - sign * minSpacing * 0.5f, -halfH, halfH));
                orangeRt.anchoredPosition = new Vector2(mid.x, Mathf.Clamp(mid.y + sign * minSpacing * 0.5f, -halfH, halfH));
            }
            else
            {
                float sign = delta.x >= 0f ? 1f : -1f;
                blueRt.anchoredPosition = new Vector2(Mathf.Clamp(mid.x - sign * minSpacing * 0.5f, -halfW, halfW), mid.y);
                orangeRt.anchoredPosition = new Vector2(Mathf.Clamp(mid.x + sign * minSpacing * 0.5f, -halfW, halfW), mid.y);
            }
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var existing = FindAnyObjectByType<EventSystem>();
            if (existing != null) return;

            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var module = esGo.GetComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
            Debug.Log("[GameHudUI] Spawned fallback EventSystem with InputSystemUIInputModule.");
        }

        private void UpdateContextPrompt()
        {
            if (contextPromptRoot == null) return;
            if (MobileInputState.ShouldShowTouchControls)
            {
                if (contextPromptRoot.activeSelf) contextPromptRoot.SetActive(false);
                return;
            }
            string prompt = HudEvents.GetTopPrompt();
            bool visible = !string.IsNullOrEmpty(prompt);
            if (contextPromptRoot.activeSelf != visible) contextPromptRoot.SetActive(visible);
            if (visible && contextPromptText != null && contextPromptText.text != prompt)
            {
                contextPromptText.text = prompt;
            }
        }

        private void HandleScoreChanged(int teamAScore, int teamBScore)
        {
            RefreshScoreTexts(teamAScore, teamBScore);

            Team? scorerTeam = null;
            if (teamAScore > lastTeamAScore) scorerTeam = Team.TeamA;
            else if (teamBScore > lastTeamBScore) scorerTeam = Team.TeamB;

            lastTeamAScore = teamAScore;
            lastTeamBScore = teamBScore;

            if (scorerTeam.HasValue)
            {
                Team team = scorerTeam.Value;
                Team shownTeam = TeamView.ToDisplay(team);
                if (shownTeam == Team.TeamA && blueScoreText != null)
                    UITween.ScaleTo(this, ref bluePopTween, blueScoreText.rectTransform, Vector3.one * 1.45f, Vector3.one, 0.35f, overshoot: true);
                else if (shownTeam == Team.TeamB && orangeScoreText != null)
                    UITween.ScaleTo(this, ref orangePopTween, orangeScoreText.rectTransform, Vector3.one * 1.45f, Vector3.one, 0.35f, overshoot: true);

                Color col = theme != null ? theme.GetTeamColor(team) : Color.white;
                Sprite shape = theme != null ? theme.GetTeamShapeSprite(team) : null;
                string teamName = strings != null ? strings.GetTeamName(team) : team.ToString();
                string msg = strings != null ? string.Format(strings.teamCapturedFormat, teamName) : $"{teamName} CAPTURED!";

                if (eventBanner != null) eventBanner.Show(msg, col, shape);
                int effect = boundMatch != null ? boundMatch.LastCaptureEffect : 0;
                if (!captureEffects.TryPlay(effect, team) && captureConfetti != null) captureConfetti.Play(col);
                UISoundEffects.PlayCapture();
            }
        }

        private void HandleFlagStateChanged(NetworkFlag flag, FlagState prev, FlagState next)
        {
            if (flag == null || theme == null || boundMatch != null && boundMatch.State == MatchState.Ended) return;

            if (next == FlagState.Carried && prev != FlagState.Carried)
            {
                Team stealingTeam = flag.Team == Team.TeamA ? Team.TeamB : Team.TeamA;
                string stealingName = strings != null ? strings.GetTeamName(stealingTeam) : stealingTeam.ToString();
                string msg = strings != null ? string.Format(strings.teamTookFlagFormat, stealingName) : $"{stealingName} TOOK THE FLAG!";
                if (eventBanner != null) eventBanner.Show(msg, theme.GetTeamColor(stealingTeam), theme.GetTeamShapeSprite(stealingTeam));
                UISoundEffects.PlayFlagAlert();
            }
            else if (prev == FlagState.Carried && next == FlagState.Dropped)
            {
                string msg = strings != null ? strings.flagDroppedBanner : "FLAG DROPPED!";
                if (eventBanner != null) eventBanner.Show(msg, theme.GetTeamColor(flag.Team), theme.GetTeamShapeSprite(flag.Team));
                UISoundEffects.PlayFlagAlert();
            }
            else if (prev == FlagState.Dropped && next == FlagState.AtBase)
            {
                string msg = strings != null ? strings.flagReturnedBanner : "FLAG RETURNED!";
                if (eventBanner != null) eventBanner.Show(msg, theme.GetTeamColor(flag.Team), theme.GetTeamShapeSprite(flag.Team));
                UISoundEffects.PlayFlagAlert();
            }
        }

        private void HandleMatchEnded(Team winningTeam)
        {
            if (eventBanner == null || theme == null) return;

            NetworkPlayer local = NetworkPlayer.LocalHumanPlayer;
            Team myTeam = local != null ? local.PlayerTeam : Team.None;

            string title;
            Color bg;
            if (winningTeam == Team.None)
            {
                title = strings != null ? strings.drawTitle : "DRAW";
                bg = theme.panelLight;
            }
            else if (myTeam == winningTeam)
            {
                title = strings != null ? strings.victoryTitle : "VICTORY";
                bg = theme.success;
            }
            else
            {
                title = strings != null ? strings.defeatTitle : "DEFEAT";
                bg = theme.danger;
            }

            eventBanner.Show(title, bg, winningTeam != Team.None ? theme.GetTeamShapeSprite(winningTeam) : null);
        }

        private void HandleMatchRestarted(int round)
        {
            lastTeamAScore = 0;
            lastTeamBScore = 0;
            RefreshScoreTexts(0, 0);
        }

        private void RefreshScoreTexts(int teamA, int teamB)
        {
            if (blueScoreText != null) blueScoreText.text = (TeamView.IsSwapped ? teamB : teamA).ToString();
            if (orangeScoreText != null) orangeScoreText.text = (TeamView.IsSwapped ? teamA : teamB).ToString();
        }

        private void HandleToastRequested(string message)
        {
            if (hudToast != null) hudToast.Show(message);
        }

        private void HandlePauseClicked()
        {
            if (pausePopup != null)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                CrosshairUI.SetVisible(false);
                // A held finger must not keep the jetpack burning behind the menu.
                if (PlayerJetpack.Local != null && MobileControlsUI.Instance != null) MobileControlsUI.Instance.ReleaseAllTouches();
                EnsureEditControlsButtonInPause();
                if (editControlsPauseButton != null)
                {
                    editControlsPauseButton.SetActive(MobileInputState.ShouldShowTouchControls);
                }
                pausePopup.Show(
                    "PAUSED",
                    "Match continues in multiplayer.",
                    "RESUME",
                    ResumeFromPause,
                    "LEAVE MATCH",
                    () =>
                    {
                        ShowConfirmLeavePopup();
                    });
                return;
            }

            var cam = FindAnyObjectByType<ThirdPersonCamera>();
            if (cam != null)
            {
                Cursor.lockState = Cursor.lockState == CursorLockMode.Locked ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = Cursor.lockState != CursorLockMode.Locked;
            }
        }

        private void EnsureEditControlsButtonInPause()
        {
            if (editControlsPauseButton != null || pausePopup == null) return;
            var parentRt = pausePopup.transform.Find("Card") as RectTransform;
            if (parentRt == null) return;
            LayOutPauseCard(parentRt);

            var go = new GameObject("EditControlsButton", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parentRt, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 190f);
            rt.sizeDelta = new Vector2(780f, 120f);

            var img = go.GetComponent<Image>();
            img.sprite = theme != null ? theme.roundedPanelSprite : null;
            img.type = img.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = theme != null ? theme.panelLight : new Color(0.24f, 0.26f, 0.46f, 1f);

            var btn = go.GetComponent<Button>();
            btn.onClick.AddListener(() =>
            {
                pausePopup.Hide();
                ResumeFromPause();
                if (MobileControlsUI.Instance != null)
                {
                    MobileControlsUI.Instance.OpenLayoutEditor();
                }
            });

            var txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(rt, false);
            var txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(12f, 6f);
            txtRt.offsetMax = new Vector2(-12f, -6f);
            var tmp = txtGo.GetComponent<TextMeshProUGUI>();
            tmp.font = theme != null && theme.bodyExtraBoldFont != null ? theme.bodyExtraBoldFont : TMP_Settings.defaultFontAsset;
            tmp.fontSize = 34f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = theme != null ? theme.text : Color.white;
            tmp.text = "EDIT CONTROLS";

            editControlsPauseButton = go;
        }

        // Makes room for EDIT CONTROLS inside the card and stretches the dimmer past the safe area.
        private void LayOutPauseCard(RectTransform card)
        {
            if (pauseLaidOut) return;
            pauseLaidOut = true;
            if (MobileInputState.ShouldShowTouchControls) card.sizeDelta += new Vector2(0f, PauseCardExtraHeight);
            StretchScrim(pausePopup);
            StretchScrim(confirmLeavePopup);
        }

        private static void StretchScrim(UIPopup popup)
        {
            var scrim = popup != null ? popup.transform.Find("Scrim") as RectTransform : null;
            if (scrim == null) return;
            scrim.offsetMin = -Vector2.one * ScrimOverscan;
            scrim.offsetMax = Vector2.one * ScrimOverscan;
        }

        private void ShowConfirmLeavePopup()
        {
            if (confirmLeavePopup != null)
            {
                confirmLeavePopup.Show(
                    "LEAVE MATCH?",
                    "Return to the Main Menu?",
                    "LEAVE",
                    LeaveMatch,
                    "CANCEL",
                    ResumeFromPause);
            }
            else
            {
                LeaveMatch();
            }
        }

        // Must always get the player out, also when the room manager is missing.
        private static void LeaveMatch()
        {
            if (RoomManager.Instance != null) RoomManager.Instance.LeaveRoom(true);
            else UnityEngine.SceneManagement.SceneManager.LoadScene("Lobby");
        }

        public void OpenSettingsFromHud()
        {
            if (settingsPanel != null)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                settingsPanel.Open(0);
            }
        }

        public void ToggleScoreboard()
        {
            if (scoreboardOverlay != null) scoreboardOverlay.ToggleFromTap();
        }
    }
}
