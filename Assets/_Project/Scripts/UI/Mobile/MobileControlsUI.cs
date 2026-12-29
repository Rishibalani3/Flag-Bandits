using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Combat;
using FlagBandits.Gameplay;
using FlagBandits.Network;
using FlagBandits.Player;

namespace FlagBandits.UI
{
    /// <summary>
    /// Root controller for Mobile Controls spec v2 (UI_DESIGN.md section 7):
    /// - Side-relative layout v2 + Thumbs / Claw / Lefty / Custom presets
    /// - Floating/Fixed move stick with auto-sprint
    /// - Hybrid drag-aim + edge-turn Fire stick
    /// - Grenade aim stick with cancel chip
    /// - Swap button (replaces Reload) showing the next weapon silhouette
    /// - Context pill driven by HudEvents mobileLabel (no string parsing)
    /// - Stuck-input guards on app pause / focus loss
    /// - First-match coach bubbles for first 2 matches
    /// </summary>
    public class MobileControlsUI : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private MobileControlsSettings mobileSettings;

        [Header("Visibility")]
        [SerializeField] private bool forceShowInEditor = false;
        [SerializeField] private GameObject controlsRoot;

        [Header("Touch Zones")]
        [SerializeField] private FloatingJoystickUI moveJoystick;
        [SerializeField] private TouchLookAreaUI lookArea;

        [Header("Action Buttons")]
        [SerializeField] private MobileActionButton fireButton;
        [SerializeField] private MobileActionButton jumpButton;
        [SerializeField] private MobileActionButton reloadButton; // Repurposed as Swap button (7.2)
        [SerializeField] private MobileActionButton grenadeButton;
        [SerializeField] private MobileActionButton contextButton;

        public static MobileControlsUI Instance { get; private set; }

        private AimStickUI fireAimStick;
        private AimStickUI grenadeAimStick;
        private MobileLayoutEditorUI layoutEditor;
        private UITheme theme;

        private bool wasControlsVisible;
        private bool layoutEditPreview;
        private bool wasContextVisible;
        private Coroutine contextPopTween;
        private WeaponType lastSwapIconType = (WeaponType)(-1);
        private bool lastSwapLocked;

        // First-match hints (7.12)
        private GameObject fireHintBubble;
        private GameObject moveHintBubble;
        private bool fireHintDismissed;
        private bool moveHintDismissed;
        private bool hintsInitialized;
        private int matchHintIndex;

        public MobileControlsSettings Settings => mobileSettings != null ? mobileSettings : MobileControlsSettings.LoadFallback();
        public RectTransform SafeAreaRect => transform as RectTransform;
        public FloatingJoystickUI MoveJoystick => moveJoystick;
        public TouchLookAreaUI LookArea => lookArea;

        private void Awake()
        {
            Instance = this;
            theme = UITheme.LoadFallback();
            if (mobileSettings == null) mobileSettings = MobileControlsSettings.LoadFallback();
            else MobileControlsSettings.SetCachedInstance(mobileSettings);

            EnsureNestedCanvas();
            EnsureAimSticks();
            ConfigureHitFilters();
            EnsureLayoutEditor();
            ApplySavedLayout();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void EnsureNestedCanvas()
        {
            if (controlsRoot == null) return;
            if (controlsRoot.GetComponent<Canvas>() == null)
            {
                var subCanvas = controlsRoot.AddComponent<Canvas>();
                subCanvas.overrideSorting = false;
                controlsRoot.AddComponent<GraphicRaycaster>();
            }
        }

        private void EnsureAimSticks()
        {
            if (fireButton != null)
            {
                fireAimStick = fireButton.GetComponent<AimStickUI>();
                if (fireAimStick == null) fireAimStick = fireButton.gameObject.AddComponent<AimStickUI>();
                fireAimStick.Kind = AimStickKind.Fire;
            }

            if (grenadeButton != null)
            {
                grenadeAimStick = grenadeButton.GetComponent<AimStickUI>();
                if (grenadeAimStick == null) grenadeAimStick = grenadeButton.gameObject.AddComponent<AimStickUI>();
                grenadeAimStick.Kind = AimStickKind.Grenade;
            }
        }

        private void ConfigureHitFilters()
        {
            var s = Settings;
            if (fireButton != null) fireButton.ConfigureHitFilter(true, s.fireHitPadding, s.minHitRadius);
            if (jumpButton != null) jumpButton.ConfigureHitFilter(true, s.standardHitPadding, s.minHitRadius);
            if (grenadeButton != null) grenadeButton.ConfigureHitFilter(true, s.standardHitPadding, s.minHitRadius);
            if (reloadButton != null)
            {
                reloadButton.ConfigureHitFilter(true, s.standardHitPadding, s.minHitRadius);
                reloadButton.SetLabel(string.Empty);
            }
            if (contextButton != null) contextButton.ConfigureHitFilter(false, s.standardHitPadding, s.minHitRadius);
        }

        private void EnsureLayoutEditor()
        {
            if (layoutEditor != null) return;
            layoutEditor = GetComponent<MobileLayoutEditorUI>();
            if (layoutEditor == null) layoutEditor = gameObject.AddComponent<MobileLayoutEditorUI>();

            var items = new List<(string, string, RectTransform, bool)>();
            if (fireButton != null) items.Add(("fire", "FIRE / AIM", fireButton.transform as RectTransform, true));
            if (jumpButton != null) items.Add(("jump", "JUMP", jumpButton.transform as RectTransform, true));
            if (reloadButton != null) items.Add(("swap", "SWAP", reloadButton.transform as RectTransform, true));
            if (grenadeButton != null) items.Add(("grenade", "GRENADE", grenadeButton.transform as RectTransform, true));
            if (contextButton != null) items.Add(("context", "ACTION", contextButton.transform as RectTransform, false));
            if (moveJoystick != null && moveJoystick.JoystickBase != null)
            {
                items.Add(("move", "MOVE STICK", moveJoystick.JoystickBase, true));
            }

            layoutEditor.Initialize(this, transform as RectTransform, items);
        }

        public void OpenLayoutEditor()
        {
            EnsureLayoutEditor();
            layoutEditor?.Open();
        }

        public void SetLayoutEditPreview(bool active)
        {
            layoutEditPreview = active;
            if (active && controlsRoot != null)
            {
                controlsRoot.SetActive(true);
                if (fireButton != null) fireButton.gameObject.SetActive(true);
                if (jumpButton != null) jumpButton.gameObject.SetActive(true);
                if (reloadButton != null) reloadButton.gameObject.SetActive(true);
                if (grenadeButton != null) grenadeButton.gameObject.SetActive(true);
                if (contextButton != null)
                {
                    contextButton.gameObject.SetActive(true);
                    contextButton.SetLabel("ACTION");
                    if (theme != null) contextButton.SetBackgroundColor(theme.accent);
                }
                SetAllButtonGroupAlpha(1f);
            }
            else if (!active)
            {
                ApplySavedLayout();
                if (moveJoystick != null) moveJoystick.RefreshHomeVisual();
                SetAllButtonGroupAlpha(SettingsStore.ControlsOpacity);
            }
        }

        private void SetAllButtonGroupAlpha(float alpha)
        {
            void SetCg(Component c, float a)
            {
                if (c == null) return;
                var cg = c.GetComponent<CanvasGroup>();
                if (cg != null) cg.alpha = a;
            }
            SetCg(fireButton, alpha);
            SetCg(jumpButton, alpha);
            SetCg(reloadButton, alpha);
            SetCg(grenadeButton, alpha);
            SetCg(contextButton, alpha);
            if (moveJoystick != null && moveJoystick.JoystickBase != null)
            {
                SetCg(moveJoystick.JoystickBase, alpha);
            }
        }

        public void ApplySavedLayout()
        {
            MobileControlLayoutStore.EnsureLoaded();
            ApplyZoneAnchors();

            ApplyControl("fire", fireButton != null ? fireButton.transform as RectTransform : null);
            ApplyControl("jump", jumpButton != null ? jumpButton.transform as RectTransform : null);
            ApplyControl("swap", reloadButton != null ? reloadButton.transform as RectTransform : null);
            ApplyControl("grenade", grenadeButton != null ? grenadeButton.transform as RectTransform : null);
            ApplyControl("context", contextButton != null ? contextButton.transform as RectTransform : null);

            if (moveJoystick != null && moveJoystick.JoystickBase != null)
            {
                ApplyControl("move", moveJoystick.JoystickBase);
                moveJoystick.SetHomePosition(moveJoystick.JoystickBase.anchoredPosition);
            }

            if (fireAimStick != null && fireButton != null)
            {
                fireAimStick.SetBaseScale(fireButton.transform.localScale);
            }
            if (grenadeAimStick != null && grenadeButton != null)
            {
                grenadeAimStick.SetBaseScale(grenadeButton.transform.localScale);
            }
        }

        private void ApplyZoneAnchors()
        {
            var s = Settings;
            bool lefty = MobileControlLayoutStore.GetMoveSide() == ControlSide.Right;

            if (moveJoystick != null)
            {
                var rt = moveJoystick.transform as RectTransform;
                if (rt != null)
                {
                    if (lefty)
                    {
                        rt.anchorMin = new Vector2(1f - s.moveZoneAnchorMax.x, s.moveZoneAnchorMin.y);
                        rt.anchorMax = new Vector2(1f - s.moveZoneAnchorMin.x, s.moveZoneAnchorMax.y);
                    }
                    else
                    {
                        rt.anchorMin = s.moveZoneAnchorMin;
                        rt.anchorMax = s.moveZoneAnchorMax;
                    }
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                }
            }

            if (lookArea != null)
            {
                var rt = lookArea.transform as RectTransform;
                if (rt != null)
                {
                    if (lefty)
                    {
                        rt.anchorMin = new Vector2(1f - s.lookZoneAnchorMax.x, s.lookZoneAnchorMin.y);
                        rt.anchorMax = new Vector2(1f - s.lookZoneAnchorMin.x, s.lookZoneAnchorMax.y);
                    }
                    else
                    {
                        rt.anchorMin = s.lookZoneAnchorMin;
                        rt.anchorMax = s.lookZoneAnchorMax;
                    }
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                }
            }
        }

        private void ApplyControl(string id, RectTransform rt)
        {
            if (rt == null) return;
            var parentRt = rt.parent as RectTransform;
            var safeRt = transform as RectTransform;
            if (parentRt == null || safeRt == null) return;

            if (!MobileControlLayoutStore.TryGet(id, out MobileControlLayoutStore.ControlEntry entry))
            {
                return;
            }

            rt.localScale = Vector3.one * entry.scale;
            ApplySideRelativePosition(rt, safeRt, entry.SideEnum, entry.x, entry.y);
        }

        public static void ApplySideRelativePosition(RectTransform rt, RectTransform safeRt, ControlSide side, float distFromSide, float distFromBottom)
        {
            if (rt == null || safeRt == null) return;
            var parentRt = rt.parent as RectTransform;
            if (parentRt == null) return;

            Rect safeRect = safeRt.rect;
            float targetSafeX = side == ControlSide.Left
                ? safeRect.xMin + distFromSide
                : safeRect.xMax - distFromSide;
            float targetSafeY = safeRect.yMin + distFromBottom;

            // Clamp inside SafeArea keeping full visual rect on-screen (7.10)
            float halfW = rt.rect.width * rt.localScale.x * 0.5f;
            float halfH = rt.rect.height * rt.localScale.y * 0.5f;
            if (safeRect.width > halfW * 2f)
            {
                targetSafeX = Mathf.Clamp(targetSafeX, safeRect.xMin + halfW, safeRect.xMax - halfW);
            }
            if (safeRect.height > halfH * 2f)
            {
                targetSafeY = Mathf.Clamp(targetSafeY, safeRect.yMin + halfH, safeRect.yMax - halfH);
            }

            Vector3 worldPos = safeRt.TransformPoint(new Vector3(targetSafeX, targetSafeY, 0f));
            rt.position = worldPos;
        }

        public static void ComputeSideRelativePosition(RectTransform rt, RectTransform safeRt, out ControlSide side, out float distFromSide, out float distFromBottom)
        {
            side = ControlSide.Right;
            distFromSide = 0f;
            distFromBottom = 0f;
            if (rt == null || safeRt == null) return;

            Rect safeRect = safeRt.rect;
            Vector3 safeLocal = safeRt.InverseTransformPoint(rt.position);
            side = safeLocal.x < safeRect.center.x ? ControlSide.Left : ControlSide.Right;
            distFromSide = side == ControlSide.Left
                ? Mathf.Max(0f, safeLocal.x - safeRect.xMin)
                : Mathf.Max(0f, safeRect.xMax - safeLocal.x);
            distFromBottom = Mathf.Max(0f, safeLocal.y - safeRect.yMin);
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) MobileInputState.ReleaseAll();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) MobileInputState.ReleaseAll();
        }

        private void OnEnable()
        {
#if UNITY_EDITOR
            MobileInputState.ForceShowForTesting = forceShowInEditor;
#endif
            MobileControlLayoutStore.OnLayoutChanged += ApplySavedLayout;
            MobileInputState.OnLocalWeaponFired += HandleFirstShotHint;
            ApplySavedLayout();

            bool fireOwnedByAimStick = fireButton != null && fireButton.GetComponent<AimStickUI>() != null;
            if (fireButton != null && !fireOwnedByAimStick)
            {
                fireButton.OnPressedDown += HandleFireDown;
                fireButton.OnReleased += HandleFireUp;
            }
            if (jumpButton != null)
            {
                jumpButton.OnPressedDown += HandleJumpDown;
            }
            if (reloadButton != null)
            {
                reloadButton.OnPressedDown += HandleSwapDown;
            }
            bool grenadeOwnedByAimStick = grenadeButton != null && grenadeButton.GetComponent<AimStickUI>() != null;
            if (grenadeButton != null && !grenadeOwnedByAimStick)
            {
                grenadeButton.OnPressedDown += HandleGrenadeDown;
                grenadeButton.OnReleased += HandleGrenadeUp;
            }
            if (contextButton != null)
            {
                contextButton.OnPressedDown += HandleContextDown;
            }
        }

        private void OnDisable()
        {
            MobileControlLayoutStore.OnLayoutChanged -= ApplySavedLayout;
            MobileInputState.OnLocalWeaponFired -= HandleFirstShotHint;

            if (fireButton != null)
            {
                fireButton.OnPressedDown -= HandleFireDown;
                fireButton.OnReleased -= HandleFireUp;
            }
            if (jumpButton != null)
            {
                jumpButton.OnPressedDown -= HandleJumpDown;
            }
            if (reloadButton != null)
            {
                reloadButton.OnPressedDown -= HandleSwapDown;
            }
            if (grenadeButton != null)
            {
                grenadeButton.OnPressedDown -= HandleGrenadeDown;
                grenadeButton.OnReleased -= HandleGrenadeUp;
            }
            if (contextButton != null)
            {
                contextButton.OnPressedDown -= HandleContextDown;
            }

            MobileInputState.ReleaseAll();
        }

        private void Update()
        {
#if UNITY_EDITOR
            if (MobileInputState.ForceShowForTesting != forceShowInEditor)
            {
                MobileInputState.ForceShowForTesting = forceShowInEditor;
            }
#endif
            if (!MobileInputState.TouchInputDetected && MobileInputState.HasActiveTouchDevice())
            {
                MobileInputState.MarkTouchDetected();
            }

            if (layoutEditPreview)
            {
                if (controlsRoot != null && !controlsRoot.activeSelf) controlsRoot.SetActive(true);
                HideHintBubbles();
                return;
            }

            NetworkPlayer localPlayer = NetworkPlayer.LocalHumanPlayer;
            var match = NetworkMatchManager.Instance;
            bool matchEnded = match != null && match.State == MatchState.Ended;
            bool shouldShow = MobileInputState.ShouldShowTouchControls
                && localPlayer != null
                && !localPlayer.IsDead
                && !matchEnded;

            if (controlsRoot != null && controlsRoot.activeSelf != shouldShow)
            {
                controlsRoot.SetActive(shouldShow);
            }

            if (!shouldShow)
            {
                if (wasControlsVisible)
                {
                    wasControlsVisible = false;
                    MobileInputState.ReleaseAll();
                    HideHintBubbles();
                }
                return;
            }

            if (!wasControlsVisible)
            {
                wasControlsVisible = true;
                MaybeInitFirstMatchHints();
            }

            var movement = localPlayer.GetComponent<PlayerMovement>();
            bool operatingMortar = movement != null && movement.IsOperatingMortar;
            bool climbingLadder = movement != null && movement.IsClimbingLadder;
            var loadout = localPlayer.GetComponent<WeaponLoadout>();
            bool carryingFlag = loadout != null && loadout.IsCarryingFlag;

            if (fireAimStick != null)
            {
                bool fireBlocked = climbingLadder && !operatingMortar;
                fireAimStick.SetState(fireBlocked, operatingMortar, loadout);
            }

            if (jumpButton != null)
            {
                jumpButton.gameObject.SetActive(!operatingMortar);
                jumpButton.SetInteractable(!operatingMortar);
            }

            // Swap button (replaces Reload per 7.2 / 7.7)
            if (reloadButton != null)
            {
                reloadButton.gameObject.SetActive(!operatingMortar);
                bool canSwap = !operatingMortar && !carryingFlag;
                reloadButton.SetInteractable(canSwap);
                reloadButton.SetLocked(carryingFlag);
                if (loadout != null && theme != null)
                {
                    WeaponType nextType = loadout.GetNextSwapWeaponType();
                    if (nextType != lastSwapIconType || carryingFlag != lastSwapLocked)
                    {
                        lastSwapIconType = nextType;
                        lastSwapLocked = carryingFlag;
                        reloadButton.SetIcon(theme.GetWeaponSprite(nextType));
                    }
                }
            }

            // Grenade stick (7.7 / 7.8)
            if (grenadeButton != null)
            {
                grenadeButton.gameObject.SetActive(!operatingMortar);
                bool canThrow = loadout != null
                    && loadout.GrenadeCount > 0
                    && !carryingFlag
                    && !climbingLadder;
                int count = loadout != null ? loadout.GrenadeCount : 0;
                if (grenadeAimStick != null)
                {
                    grenadeAimStick.SetGrenadeState(canThrow, count);
                }
                else
                {
                    grenadeButton.SetInteractable(canThrow);
                    grenadeButton.SetLocked(!canThrow);
                    grenadeButton.SetLabel(count > 0 ? $"{count}" : "0");
                }
            }

            // First-match sprint hint dismissal
            if (!moveHintDismissed && moveHintBubble != null && MobileInputState.SprintHeld)
            {
                moveHintDismissed = true;
                moveHintBubble.SetActive(false);
            }

            UpdateContextButton(operatingMortar);
        }

        private void UpdateContextButton(bool operatingMortar)
        {
            if (contextButton == null) return;

            HudEvents.GetTopPrompt(out string mobileLabel);
            string label = operatingMortar ? "EXIT" : mobileLabel;
            bool hasAction = !string.IsNullOrEmpty(label);

            if (contextButton.gameObject.activeSelf != hasAction)
            {
                contextButton.gameObject.SetActive(hasAction);
                if (hasAction && !wasContextVisible)
                {
                    UITween.PlayPanelPopIn(this, ref contextPopTween, contextButton.transform as RectTransform, theme);
                }
            }
            wasContextVisible = hasAction;

            if (hasAction)
            {
                contextButton.SetLabel(label);
                if (theme != null)
                {
                    contextButton.SetBackgroundColor(label == "EXIT" ? theme.danger : theme.accent);
                }
            }
        }

        private void MaybeInitFirstMatchHints()
        {
            if (hintsInitialized) return;
            hintsInitialized = true;
            SettingsStore.EnsureLoaded();
            matchHintIndex = SettingsStore.TouchHintsShown;
            if (matchHintIndex >= 2) return;

            SettingsStore.SetTouchHintsShown(matchHintIndex + 1);
            if (fireButton != null)
            {
                fireHintBubble = BuildCoachBubble(fireButton.transform as RectTransform, "FireHint", "Hold & drag to aim + shoot", new Vector2(-40f, 155f));
            }
            if (moveJoystick != null && moveJoystick.JoystickBase != null)
            {
                moveHintBubble = BuildCoachBubble(moveJoystick.JoystickBase, "MoveHint", "Push to the edge to sprint", new Vector2(40f, 165f));
            }
        }

        private void HandleFirstShotHint()
        {
            if (!fireHintDismissed && fireHintBubble != null)
            {
                fireHintDismissed = true;
                fireHintBubble.SetActive(false);
            }
        }

        private void HideHintBubbles()
        {
            if (fireHintBubble != null) fireHintBubble.SetActive(false);
            if (moveHintBubble != null) moveHintBubble.SetActive(false);
        }

        private GameObject BuildCoachBubble(RectTransform anchor, string name, string text, Vector2 offset)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(anchor, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = offset;
            rt.sizeDelta = new Vector2(360f, 68f);

            var img = go.GetComponent<Image>();
            img.sprite = theme != null ? theme.pillSprite : null;
            img.type = img.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = theme != null ? new Color(theme.bg.r, theme.bg.g, theme.bg.b, 0.92f) : new Color(0.11f, 0.12f, 0.23f, 0.92f);
            img.raycastTarget = false;

            var tGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            tGo.transform.SetParent(rt, false);
            var tRt = tGo.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(14f, 6f);
            tRt.offsetMax = new Vector2(-14f, -6f);

            var tmp = tGo.GetComponent<TextMeshProUGUI>();
            if (theme != null && theme.bodyFont != null) tmp.font = theme.bodyFont;
            tmp.fontSize = 24f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = theme != null ? theme.accent : new Color(1f, 0.79f, 0.24f, 1f);
            tmp.text = text;
            tmp.raycastTarget = false;
            return go;
        }

        private static void HandleFireDown() => MobileInputState.SetFirePressed(true);
        private static void HandleFireUp() => MobileInputState.SetFirePressed(false);
        private static void HandleJumpDown() => MobileInputState.TriggerJumpPressed();
        private static void HandleSwapDown() => MobileInputState.TriggerSwapPressed();
        private static void HandleContextDown() => MobileInputState.TriggerContextPressed();

        private static void HandleGrenadeDown() => MobileInputState.SetGrenadeState(true, false);
        private static void HandleGrenadeUp() => MobileInputState.SetGrenadeState(false, false);
    }
}
