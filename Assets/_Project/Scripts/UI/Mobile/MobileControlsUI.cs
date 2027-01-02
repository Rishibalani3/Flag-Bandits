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
    /// floating left-half joystick, right-half look drag, Fire (hold), Jump, Swap,
    /// Grenade (see GrenadeAimStickUI), and contextual action button.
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

        public static MobileControlsUI Instance { get; private set; }

        private FireAimJoystickUI fireAim;
        private GrenadeAimStickUI grenadeAim;
        private DropFlagButtonUI dropFlag;
        private TouchHintsUI hints;
        private bool hintsCreated;
        private int shownGrenadeCount = -1;
        private bool wasControlsVisible;
        private bool layoutEditPreview;
        private bool layoutDirty;
        private bool zonesCaptured;
        private bool matchEndedAtEditStart;

        private MobileLayoutEditorUI layoutEditor;
        private Vector2 moveZoneMin, moveZoneMax, lookZoneMin, lookZoneMax;
        private readonly Dictionary<string, RectTransform> targets = new Dictionary<string, RectTransform>();
        private Canvas editLayer;

        public bool IsLiveMatch => true;

        private void Awake()
        {
            Instance = this;
            if (fireButton != null) fireButton.ShowIconOnly();
            if (jumpButton != null) jumpButton.ShowIconOnly();
            if (reloadButton != null) reloadButton.SetLabel("SWAP");
            AddDragAim<JumpDragUI>(jumpButton);
            fireAim = AddDragAim<FireAimJoystickUI>(fireButton);
            grenadeAim = AddDragAim<GrenadeAimStickUI>(grenadeButton);
            dropFlag = AddDragAim<DropFlagButtonUI>(grenadeButton);
            if (dropFlag != null) dropFlag.enabled = false;
            for (int i = 0; i < MobileControlCatalog.All.Count; i++)
            {
                string id = MobileControlCatalog.All[i].Id;
                RectTransform target = GetTarget(id);
                if (target != null) targets[id] = target;
            }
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

        // The phone was locked, a call came in or the notification shade was pulled: the finger's release never
        // arrives, so let go of everything. Update shows the controls again.
        private void OnApplicationPause(bool paused)
        {
            if (paused) ReleaseAllTouches();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) ReleaseAllTouches();
        }

        public void ReleaseAllTouches()
        {
            if (layoutEditPreview || controlsRoot == null || !controlsRoot.activeSelf) return;
            controlsRoot.SetActive(false);
            MobileInputState.ResetAll();
        }

        private static T AddDragAim<T>(MobileActionButton button) where T : Component
        {
            if (button == null) return null;
            return button.TryGetComponent(out T existing) ? existing : button.gameObject.AddComponent<T>();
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

            // Disabling these also drops a held trigger or grenade.
            if (fireAim != null) fireAim.enabled = !active;
            if (grenadeAim != null) grenadeAim.enabled = !active;
            if (dropFlag != null) dropFlag.enabled = false;
            shownGrenadeCount = -1;
            if (hints != null) hints.gameObject.SetActive(!active);

            if (active)
            {
                matchEndedAtEditStart = IsMatchEnded();
                controlsRoot.SetActive(true);
                if (moveJoystick != null) moveJoystick.CancelTouch();

                ShowForEditing(fireButton);
                ShowForEditing(jumpButton);
                ShowForEditing(reloadButton);
                ShowForEditing(grenadeButton);
                ShowForEditing(contextButton);
                if (contextButton != null) contextButton.SetLabel("ACTION");
                PreviewOpacity(MobileControlLayoutStore.Opacity);

                // Lift the real controls above the dimmed HUD. Without a raycaster they take no touches.
                editLayer = MobileUiFactory.AddLayer(controlsRoot, MobileLayoutEditorUI.ControlsOrder, receivesTouches: false);
            }
            else
            {
                if (editLayer != null) Destroy(editLayer);
                editLayer = null;
                ApplySavedOpacity();
            }
        }

        private void ShowForEditing(MobileActionButton button)
        {
            if (button == null) return;
            button.gameObject.SetActive(true);
            button.CancelPress();
        }

        /// <summary>Shows every control at one opacity while editing, even those that are locked right now.</summary>
        public void PreviewOpacity(float opacity)
        {
            foreach (RectTransform target in targets.Values)
            {
                if (target.TryGetComponent(out CanvasGroup group)) group.alpha = opacity;
            }
        }

        private void ApplySavedOpacity()
        {
            float opacity = MobileControlLayoutStore.Opacity;
            foreach (RectTransform target in targets.Values)
            {
                if (target.TryGetComponent(out MobileActionButton button)) button.SetOpacity(opacity);
            }
            if (fireAim != null) fireAim.RefreshOpacity(); // the fire button's look belongs to its drag script
            if (moveJoystick != null) moveJoystick.RefreshOpacity();
        }

        public void ApplySavedLayout()
        {
            for (int i = 0; i < MobileControlCatalog.All.Count; i++)
            {
                MobileControlSpec spec = MobileControlCatalog.All[i];
                PlaceControl(spec.Id, MobileControlLayoutStore.GetOrDefault(spec));
            }
            ApplySavedOpacity();
            if (hints != null) hints.Reposition(targets);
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

            if (jumpButton != null)
            {
                jumpButton.OnPressedDown += HandleJumpDown;
            }
            if (reloadButton != null)
            {
                reloadButton.OnPressedDown += HandleReloadDown;
            }
            if (contextButton != null)
            {
                contextButton.OnPressedDown += HandleContextDown;
            }
        }

        private void OnDisable()
        {
            MobileControlLayoutStore.OnLayoutChanged -= ApplySavedLayout;
            if (jumpButton != null)
            {
                jumpButton.OnPressedDown -= HandleJumpDown;
            }
            if (reloadButton != null)
            {
                reloadButton.OnPressedDown -= HandleReloadDown;
            }
            if (contextButton != null)
            {
                contextButton.OnPressedDown -= HandleContextDown;
            }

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
                    MobileInputState.ResetAll();
                }
                return;
            }
            wasControlsVisible = true;
            CreateHintsOnce();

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
                bool canDropFlag = loadout != null && loadout.IsCarryingFlag;
                UpdateDropFlagMode(canDropFlag, localPlayer);
                bool canThrow = loadout != null && loadout.GrenadeCount > 0 && !climbingLadder;
                canThrow |= FlagBandits.Vehicles.BuggyGadgets.TryGetUsable(localPlayer, out _);
                grenadeButton.SetInteractable(canDropFlag || canThrow);
                if (!canDropFlag && loadout != null && loadout.GrenadeCount != shownGrenadeCount)
                {
                    shownGrenadeCount = loadout.GrenadeCount;
                    grenadeButton.SetLabel(shownGrenadeCount.ToString());
                }
            }

            if (hints != null && hints.gameObject.activeSelf == operatingMortar) hints.gameObject.SetActive(!operatingMortar);

            UpdateContextButton(operatingMortar);
        }

        // Switching lets go of a held button, so a grenade throw never turns into a flag drop or the other way round.
        private void UpdateDropFlagMode(bool canDropFlag, NetworkPlayer localPlayer)
        {
            if (dropFlag.enabled != canDropFlag)
            {
                grenadeAim.enabled = !canDropFlag;
                dropFlag.enabled = canDropFlag;
                shownGrenadeCount = -1;
            }
            if (canDropFlag && localPlayer.TryGetComponent(out FlagDropInput drop)) dropFlag.SetProgress(drop.Progress);
        }

        private void UpdateContextButton(bool operatingMortar)
        {
            if (contextButton == null) return;

            // Prompts that are only information (door locked, mortar in use) have no label, so no button.
            HudEvents.GetTopPrompt(out string label);
            if (operatingMortar) label = "EXIT";
            bool hasAction = !string.IsNullOrEmpty(label);

            if (contextButton.gameObject.activeSelf != hasAction)
            {
                contextButton.gameObject.SetActive(hasAction);
            }
            if (hasAction) contextButton.SetLabel(label);
        }

        // Not in Awake: the tuning asset and the safe area are only ready once the player has spawned.
        private void CreateHintsOnce()
        {
            if (hintsCreated) return;
            hintsCreated = true;
            hints = TouchHintsUI.Create(controlsRoot.transform, transform as RectTransform);
            if (hints != null) hints.Reposition(targets);
        }

        private static void HandleJumpDown() => MobileInputState.TriggerJumpPressed();
        private static void HandleReloadDown() => MobileInputState.TriggerReloadPressed();
        private static void HandleContextDown() => MobileInputState.TriggerContextPressed();
    }
}
