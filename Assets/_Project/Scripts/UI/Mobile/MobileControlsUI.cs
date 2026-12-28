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

        private bool grenadeButtonDown;
        private float grenadeHoldElapsed;
        private bool wasControlsVisible;

        private void OnEnable()
        {
#if UNITY_EDITOR
            MobileInputState.ForceShowForTesting = forceShowInEditor;
#endif
            if (fireButton != null)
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
