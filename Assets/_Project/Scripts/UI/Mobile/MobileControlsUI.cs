using UnityEngine;
using FlagBandits.Combat;
using FlagBandits.Gameplay;
using FlagBandits.Network;
using FlagBandits.Player;

namespace FlagBandits.UI
{
    /// <summary>
    /// Root controller for Phase 8b Step 3 Mobile Touch Controls:
    /// floating left-half joystick, right-half look drag, Fire (hold), Jump, Reload,
    /// Grenade (tap = throw, hold = show arc), and contextual action button.
    /// Hidden automatically on non-touch desktop unless forceShowInEditor is enabled.
    /// </summary>
    public class MobileControlsUI : MonoBehaviour
    {
        [Header("Visibility")]
        [SerializeField] private bool forceShowInEditor = false;
        [SerializeField] private GameObject controlsRoot;

        [Header("Touch Zones")]
        [SerializeField] private FloatingJoystickUI moveJoystick;
        [SerializeField] private TouchLookAreaUI lookArea;

        [Header("Action Buttons")]
        [SerializeField] private MobileActionButton fireButton;
        [SerializeField] private MobileActionButton jumpButton;
        [SerializeField] private MobileActionButton reloadButton;
        [SerializeField] private MobileActionButton grenadeButton;
        [SerializeField] private MobileActionButton contextButton;

        [Header("Grenade Hold Tuning")]
        [SerializeField] private float grenadeHoldArcDelay = 0.16f;

        public static MobileControlsUI Instance { get; private set; }

        private bool grenadeButtonDown;
        private float grenadeHoldElapsed;
        private bool wasControlsVisible;
        private bool layoutEditPreview;
        private bool defaultsCaptured;

        private Vector2 defFirePos, defJumpPos, defReloadPos, defGrenadePos, defContextPos, defJoyPos;
        private MobileLayoutEditorUI layoutEditor;

        private void Awake()
        {
            Instance = this;
            CaptureDefaultPositions();
            EnsureAimFireJoystick();
            EnsureLayoutEditor();
            ApplySavedLayout();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void CaptureDefaultPositions()
        {
            if (defaultsCaptured) return;
            defaultsCaptured = true;
            if (fireButton != null) defFirePos = (fireButton.transform as RectTransform).anchoredPosition;
            if (jumpButton != null) defJumpPos = (jumpButton.transform as RectTransform).anchoredPosition;
            if (reloadButton != null) defReloadPos = (reloadButton.transform as RectTransform).anchoredPosition;
            if (grenadeButton != null) defGrenadePos = (grenadeButton.transform as RectTransform).anchoredPosition;
            if (contextButton != null) defContextPos = (contextButton.transform as RectTransform).anchoredPosition;
            if (moveJoystick != null && moveJoystick.JoystickBase != null)
            {
                defJoyPos = moveJoystick.JoystickBase.anchoredPosition;
            }
        }

        private void EnsureAimFireJoystick()
        {
            if (fireButton == null) return;
            if (fireButton.GetComponent<FireAimJoystickUI>() == null)
            {
                fireButton.gameObject.AddComponent<FireAimJoystickUI>();
            }
        }

        private void EnsureLayoutEditor()
        {
            if (layoutEditor != null) return;
            layoutEditor = GetComponent<MobileLayoutEditorUI>();
            if (layoutEditor == null) layoutEditor = gameObject.AddComponent<MobileLayoutEditorUI>();

            var items = new System.Collections.Generic.List<(string, string, RectTransform, Vector2)>();
            if (fireButton != null) items.Add(("fire", "FIRE / AIM", fireButton.transform as RectTransform, defFirePos));
            if (jumpButton != null) items.Add(("jump", "JUMP", jumpButton.transform as RectTransform, defJumpPos));
            if (reloadButton != null) items.Add(("reload", "RELOAD", reloadButton.transform as RectTransform, defReloadPos));
            if (grenadeButton != null) items.Add(("grenade", "GRENADE", grenadeButton.transform as RectTransform, defGrenadePos));
            if (contextButton != null) items.Add(("context", "ACTION", contextButton.transform as RectTransform, defContextPos));
            if (moveJoystick != null && moveJoystick.JoystickBase != null)
            {
                items.Add(("joystick", "MOVE STICK", moveJoystick.JoystickBase, defJoyPos));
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
                if (jumpButton != null) jumpButton.gameObject.SetActive(true);
                if (reloadButton != null) reloadButton.gameObject.SetActive(true);
                if (grenadeButton != null) grenadeButton.gameObject.SetActive(true);
                if (contextButton != null)
                {
                    contextButton.gameObject.SetActive(true);
                    contextButton.SetLabel("ACTION");
                }
                if (moveJoystick != null && moveJoystick.JoystickBase != null)
                {
                    var cg = moveJoystick.JoystickBase.GetComponent<CanvasGroup>();
                    if (cg != null) cg.alpha = 0.72f;
                }
            }
            else if (!active && moveJoystick != null && moveJoystick.JoystickBase != null)
            {
                moveJoystick.RefreshHomeVisual();
                var cg = moveJoystick.JoystickBase.GetComponent<CanvasGroup>();
                if (cg != null) cg.alpha = 0.24f;
            }
        }

        public void ApplySavedLayout()
        {
            CaptureDefaultPositions();
            ApplyControl("fire", fireButton != null ? fireButton.transform as RectTransform : null, defFirePos);
            ApplyControl("jump", jumpButton != null ? jumpButton.transform as RectTransform : null, defJumpPos);
            ApplyControl("reload", reloadButton != null ? reloadButton.transform as RectTransform : null, defReloadPos);
            ApplyControl("grenade", grenadeButton != null ? grenadeButton.transform as RectTransform : null, defGrenadePos);
            ApplyControl("context", contextButton != null ? contextButton.transform as RectTransform : null, defContextPos);

            if (moveJoystick != null && moveJoystick.JoystickBase != null)
            {
                ApplyControl("joystick", moveJoystick.JoystickBase, defJoyPos);
                moveJoystick.SetHomePosition(moveJoystick.JoystickBase.anchoredPosition);
            }
        }

        private static void ApplyControl(string id, RectTransform rt, Vector2 defaultPos)
        {
            if (rt == null) return;
            if (MobileControlLayoutStore.TryGet(id, out Vector2 savedPos, out float scale))
            {
                rt.anchoredPosition = savedPos;
                rt.localScale = Vector3.one * scale;
            }
            else
            {
                rt.anchoredPosition = defaultPos;
                rt.localScale = Vector3.one;
            }
        }

        private void OnEnable()
        {
#if UNITY_EDITOR
            MobileInputState.ForceShowForTesting = forceShowInEditor;
#endif
            MobileControlLayoutStore.OnLayoutChanged += ApplySavedLayout;
            ApplySavedLayout();

            bool fireOwnedByAimStick = fireButton != null && fireButton.GetComponent<FireAimJoystickUI>() != null;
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
                reloadButton.OnPressedDown += HandleReloadDown;
            }
            if (grenadeButton != null)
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
                reloadButton.OnPressedDown -= HandleReloadDown;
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

            grenadeButtonDown = false;
            grenadeHoldElapsed = 0f;
            MobileInputState.ResetAll();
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
                    grenadeButtonDown = false;
                    grenadeHoldElapsed = 0f;
                    MobileInputState.ResetAll();
                }
                return;
            }
            wasControlsVisible = true;

            var movement = localPlayer.GetComponent<PlayerMovement>();
            bool operatingMortar = movement != null && movement.IsOperatingMortar;
            bool climbingLadder = movement != null && movement.IsClimbingLadder;
            var loadout = localPlayer.GetComponent<WeaponLoadout>();

            if (jumpButton != null)
            {
                jumpButton.gameObject.SetActive(!operatingMortar);
                jumpButton.SetInteractable(!operatingMortar);
            }

            if (reloadButton != null)
            {
                reloadButton.gameObject.SetActive(!operatingMortar);
                reloadButton.SetInteractable(!operatingMortar && !climbingLadder);
            }

            if (grenadeButton != null)
            {
                grenadeButton.gameObject.SetActive(!operatingMortar);
                bool canThrow = loadout != null
                    && loadout.GrenadeCount > 0
                    && !loadout.IsCarryingFlag
                    && !climbingLadder;
                grenadeButton.SetInteractable(canThrow);
                if (loadout != null)
                {
                    grenadeButton.SetLabel(loadout.GrenadeCount > 0 ? $"{loadout.GrenadeCount}" : "0");
                }
            }

            if (grenadeButtonDown)
            {
                grenadeHoldElapsed += Time.unscaledDeltaTime;
                MobileInputState.SetGrenadeState(true, grenadeHoldElapsed >= grenadeHoldArcDelay);
            }

            UpdateContextButton(operatingMortar);
        }

        private void UpdateContextButton(bool operatingMortar)
        {
            if (contextButton == null) return;

            string rawPrompt = HudEvents.GetTopPrompt();
            bool hasAction = operatingMortar || (!string.IsNullOrEmpty(rawPrompt) && IsActionablePrompt(rawPrompt));

            if (contextButton.gameObject.activeSelf != hasAction)
            {
                contextButton.gameObject.SetActive(hasAction);
            }

            if (hasAction)
            {
                contextButton.SetLabel(ShortenContextLabel(rawPrompt, operatingMortar));
            }
        }

        private static bool IsActionablePrompt(string prompt)
        {
            string upper = prompt.ToUpperInvariant();
            if (upper.Contains("[E]")) return true;
            if (upper.Contains("EXIT")) return true;
            if (upper.Contains("LOCK DOOR")) return true;
            if (upper.Contains("MORTAR") && !upper.Contains("IN USE") && !upper.Contains("DROP FLAG")) return true;
            return false;
        }

        private static string ShortenContextLabel(string prompt, bool operatingMortar)
        {
            if (operatingMortar) return "EXIT";
            if (string.IsNullOrEmpty(prompt)) return "USE";

            string upper = prompt.ToUpperInvariant();
            if (upper.Contains("LOCK DOOR")) return "LOCK DOOR";
            if (upper.Contains("MAN MORTAR")) return "USE MORTAR";
            if (upper.Contains("PICK UP")) return "PICK UP";
            if (upper.Contains("CLIMB")) return "CLIMB";
            return prompt.Replace("[E]", string.Empty).Trim();
        }

        private static void HandleFireDown() => MobileInputState.SetFirePressed(true);
        private static void HandleFireUp() => MobileInputState.SetFirePressed(false);
        private static void HandleJumpDown() => MobileInputState.TriggerJumpPressed();
        private static void HandleReloadDown() => MobileInputState.TriggerReloadPressed();
        private static void HandleContextDown() => MobileInputState.TriggerContextPressed();

        private void HandleGrenadeDown()
        {
            grenadeButtonDown = true;
            grenadeHoldElapsed = 0f;
            MobileInputState.SetGrenadeState(true, false);
        }

        private void HandleGrenadeUp()
        {
            grenadeButtonDown = false;
            grenadeHoldElapsed = 0f;
            MobileInputState.SetGrenadeState(false, false);
        }
    }
}
