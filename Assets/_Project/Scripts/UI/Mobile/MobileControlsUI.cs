using System.Collections.Generic;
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
    public class MobileControlsUI : MonoBehaviour, IMobileLayoutHost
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
        private bool layoutDirty;
        private bool zonesCaptured;
        private bool matchEndedAtEditStart;

        private MobileLayoutEditorUI layoutEditor;
        private Vector2 moveZoneMin, moveZoneMax, lookZoneMin, lookZoneMax;
        private readonly List<(CanvasGroup group, float alpha)> editedAlphas = new List<(CanvasGroup, float)>();
        private Canvas editLayer;

        public bool IsLiveMatch => true;

        private void Awake()
        {
            Instance = this;
            if (fireButton != null) fireButton.ShowIconOnly();
            if (jumpButton != null) jumpButton.ShowIconOnly();
            if (reloadButton != null) reloadButton.SetLabel("SWAP");
            EnsureAimFireJoystick();
            EnsureLayoutEditor();
            ApplySavedLayout();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnRectTransformDimensionsChange()
        {
            // The safe area is not final during Awake, and it changes when the phone is flipped.
            layoutDirty = true;
        }

        private void EnsureAimFireJoystick()
        {
            if (fireButton == null) return;
            if (fireButton.GetComponent<FireAimJoystickUI>() == null)
            {
                fireButton.gameObject.AddComponent<FireAimJoystickUI>();
            }
        }

        private RectTransform GetTarget(string id)
        {
            switch (id)
            {
                case MobileControlCatalog.Fire: return GetRect(fireButton);
                case MobileControlCatalog.Jump: return GetRect(jumpButton);
                case MobileControlCatalog.Reload: return GetRect(reloadButton);
                case MobileControlCatalog.Grenade: return GetRect(grenadeButton);
                case MobileControlCatalog.Context: return GetRect(contextButton);
                case MobileControlCatalog.Joystick: return moveJoystick != null ? moveJoystick.JoystickBase : null;
                default: return null;
            }
        }

        private static RectTransform GetRect(Component component)
        {
            return component != null ? component.transform as RectTransform : null;
        }

        private void EnsureLayoutEditor()
        {
            if (layoutEditor != null) return;
            layoutEditor = GetComponent<MobileLayoutEditorUI>();
            if (layoutEditor == null) layoutEditor = gameObject.AddComponent<MobileLayoutEditorUI>();

            var items = new List<(MobileControlSpec, RectTransform)>();
            for (int i = 0; i < MobileControlCatalog.All.Count; i++)
            {
                MobileControlSpec spec = MobileControlCatalog.All[i];
                items.Add((spec, GetTarget(spec.Id)));
            }
            layoutEditor.Initialize(this, transform as RectTransform, items);
        }

        public void OpenLayoutEditor()
        {
            TryOpenLayoutEditor();
        }

        /// <summary>Opens the editor on the live controls. Returns false if they cannot be shown.</summary>
        public bool TryOpenLayoutEditor()
        {
            if (!isActiveAndEnabled || controlsRoot == null) return false;
            EnsureLayoutEditor();
            return layoutEditor.Open();
        }

        public void SetLayoutEditPreview(bool active)
        {
            if (active == layoutEditPreview) return;
            layoutEditPreview = active;

            var aimStick = fireButton != null ? fireButton.GetComponent<FireAimJoystickUI>() : null;
            if (active)
            {
                matchEndedAtEditStart = IsMatchEnded();
                controlsRoot.SetActive(true);
                if (moveJoystick != null) moveJoystick.CancelTouch();
                if (aimStick != null) aimStick.enabled = false; // drops a held trigger

                ShowForEditing(fireButton);
                ShowForEditing(jumpButton);
                ShowForEditing(reloadButton);
                ShowForEditing(grenadeButton);
                ShowForEditing(contextButton);
                if (contextButton != null) contextButton.SetLabel("ACTION");
                if (moveJoystick != null) ShowAtFullAlpha(moveJoystick.JoystickBase);

                grenadeButtonDown = false;
                grenadeHoldElapsed = 0f;

                // Lift the real controls above the dimmed HUD. Without a raycaster they take no touches.
                editLayer = MobileUiFactory.AddLayer(controlsRoot, MobileLayoutEditorUI.ControlsOrder, receivesTouches: false);
            }
            else
            {
                if (editLayer != null) Destroy(editLayer);
                editLayer = null;

                for (int i = 0; i < editedAlphas.Count; i++)
                {
                    if (editedAlphas[i].group != null) editedAlphas[i].group.alpha = editedAlphas[i].alpha;
                }
                editedAlphas.Clear();
                if (aimStick != null) aimStick.enabled = true;
            }
        }

        private void ShowForEditing(MobileActionButton button)
        {
            if (button == null) return;
            button.gameObject.SetActive(true);
            button.CancelPress();
            ShowAtFullAlpha(button);
        }

        private void ShowAtFullAlpha(Component control)
        {
            if (control == null || !control.TryGetComponent(out CanvasGroup group)) return;
            editedAlphas.Add((group, group.alpha));
            group.alpha = 1f;
        }

        public void ApplySavedLayout()
        {
            for (int i = 0; i < MobileControlCatalog.All.Count; i++)
            {
                MobileControlSpec spec = MobileControlCatalog.All[i];
                PlaceControl(spec.Id, MobileControlLayoutStore.GetOrDefault(spec));
            }
        }

        public void PlaceControl(string id, MobileControlPlacement placement)
        {
            RectTransform target = GetTarget(id);
            if (target == null) return;

            bool isJoystick = id == MobileControlCatalog.Joystick;
            if (isJoystick) SetMoveZoneSide(placement.side);
            MobileLayoutMath.Place(target, transform as RectTransform, placement, MobileControlCatalog.Find(id));
            if (isJoystick) moveJoystick.SetHomePosition(target.anchoredPosition);
        }

        /// <summary>Swaps the move and look zones when the stick lives on the right, so it still gets touches there.</summary>
        private void SetMoveZoneSide(int side)
        {
            RectTransform moveZone = GetRect(moveJoystick);
            RectTransform lookZone = GetRect(lookArea);
            if (moveZone == null || lookZone == null) return;

            if (!zonesCaptured)
            {
                zonesCaptured = true;
                moveZoneMin = moveZone.anchorMin;
                moveZoneMax = moveZone.anchorMax;
                lookZoneMin = lookZone.anchorMin;
                lookZoneMax = lookZone.anchorMax;
            }

            bool mirrored = side == MobileControlPlacement.Right;
            SetZoneAnchors(moveZone, moveZoneMin, moveZoneMax, mirrored);
            SetZoneAnchors(lookZone, lookZoneMin, lookZoneMax, mirrored);
        }

        private static void SetZoneAnchors(RectTransform zone, Vector2 min, Vector2 max, bool mirrored)
        {
            zone.anchorMin = mirrored ? new Vector2(1f - max.x, min.y) : min;
            zone.anchorMax = mirrored ? new Vector2(1f - min.x, max.y) : max;
        }

        private static bool IsMatchEnded()
        {
            var match = NetworkMatchManager.Instance;
            return match != null && match.Object != null && match.Object.IsValid && match.State == MatchState.Ended;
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
                // Dying does not close the editor. The end of the match does, so the results can be seen.
                MobileUiFactory.EnsureLayer(editLayer, MobileLayoutEditorUI.ControlsOrder);
                if (!matchEndedAtEditStart && IsMatchEnded()) layoutEditor.CloseForInterruption();
                return;
            }

            if (layoutDirty)
            {
                layoutDirty = false;
                ApplySavedLayout();
            }

            NetworkPlayer localPlayer = NetworkPlayer.LocalHumanPlayer;
            bool shouldShow = MobileInputState.ShouldShowTouchControls
                && localPlayer != null
                && !localPlayer.IsDead
                && !IsMatchEnded();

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
