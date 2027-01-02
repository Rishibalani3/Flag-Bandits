using System.Collections.Generic;
using UnityEngine;
using FlagBandits.UI;

namespace FlagBandits.Player
{
    /// <summary>
    /// Feel values for touch controls: move stick sprint, fire and grenade drag, hints and aim assist.
    /// Referenced from PlayerSettings.mobileControls; code defaults apply when no asset is assigned.
    /// </summary>
    [CreateAssetMenu(fileName = "MobileControlsSettings", menuName = "Flag Bandits/Mobile Controls Settings")]
    public class MobileControlsSettings : ScriptableObject
    {
        [Header("Move Stick")]
        [Tooltip("Pushing the stick at least this far starts a sprint (1 = the rim)")]
        [Range(0f, 1f)] public float sprintStartDeflection = 0.8f;

        [Tooltip("The sprint ends when the stick comes back below this. Keep it under the start value")]
        [Range(0f, 1f)] public float sprintStopDeflection = 0.7f;

        [Tooltip("Opacity of the resting stick compared to the other controls")]
        [Range(0f, 1f)] public float moveStickRestShare = 0.4f;

        [Header("Sprint Button (Settings > Controls > Sprint)")]
        [Tooltip("Size (reference px) of the button above the stick")]
        [Min(60f)] public float sprintButtonSize = 120f;

        [Tooltip("Distance (reference px) from the middle of the stick to the middle of the button")]
        [Min(0f)] public float sprintButtonOffset = 200f;

        [Tooltip("The sprint starts when the thumb is at least this far (reference px) from the middle of the stick")]
        [Min(0f)] public float sprintButtonStartDistance = 140f;

        [Tooltip("And at most this many degrees away from straight up")]
        [Range(0f, 90f)] public float sprintButtonMaxAngle = 35f;

        [Header("Grenade Button")]
        [Tooltip("Letting go sooner than this (seconds) is a quick throw. Holding longer shows the arc")]
        [Min(0f)] public float grenadeTapTime = 0.18f;

        [Tooltip("Dragging farther than this (reference px) also shows the arc")]
        [Min(0f)] public float grenadeTapDistance = 20f;

        [Tooltip("Distance (reference px) from the grenade button to its cancel button")]
        [Min(0f)] public float grenadeCancelOffset = 170f;

        [Tooltip("Size (reference px) of the cancel button")]
        [Min(120f)] public float grenadeCancelSize = 120f;

        [Header("First Match Hints")]
        [Tooltip("The hints can appear until this many matches are completed")]
        [Min(0)] public int hintMatches = 2;

        [Header("Fire Button Drag")]
        [Tooltip("Camera movement of a fire button drag compared to a normal look swipe. 1 = identical")]
        [Min(0f)] public float fireDragMultiplier = 1f;

        [Header("Aim Assist (touch only)")]
        [Tooltip("Turn the gentle pull toward enemies on or off")]
        public bool aimAssistEnabled = true;

        [Tooltip("Maximum pull speed toward the target (deg/s)")]
        [Min(0f)] public float aimAssistPullSpeed = 6f;

        [Tooltip("Maximum distance (m) from the camera to an assisted target, for every weapon")]
        [Min(0f)] public float aimAssistMaxRange = 35f;

        [Tooltip("Radius (m) around the target used to size the assist cone: atan(radius / distance)")]
        [Min(0f)] public float aimAssistTargetRadius = 0.8f;

        [Tooltip("Smallest cone half angle (deg), used for far targets")]
        [Range(0f, 15f)] public float aimAssistMinConeAngle = 1.5f;

        [Tooltip("Largest cone half angle (deg), used for near targets")]
        [Range(0f, 15f)] public float aimAssistMaxConeAngle = 5f;

        [Tooltip("Height (m) of the aim point above the target's center")]
        public float aimAssistAimHeight = 0.2f;

        [Tooltip("The pull stops while the player's own aim turns faster than this (deg/s)")]
        [Min(0f)] public float aimAssistSuppressSpeed = 45f;

        [Tooltip("Seconds the pull stays off after the player's own aim was fast")]
        [Min(0f)] public float aimAssistSuppressTime = 0.25f;

        [Tooltip("Layers that block line of sight to a target")]
        public LayerMask aimAssistSightLayers = ~0;

        [Header("Jetpack")]
        [Tooltip("Size (reference px) of the fuel ring around the Jump button")]
        [Min(0f)] public float jumpFuelRingSize = 164f;

        [Header("Layout Presets (reference px from the side and bottom edges)")]
        [Tooltip("Four-finger layout: jump and swap under the right index finger, grenade under the left")]
        public List<MobileControlPlacement> clawPreset = new List<MobileControlPlacement>
        {
            new MobileControlPlacement(MobileControlCatalog.Joystick, MobileControlPlacement.Left, 260f, 250f),
            new MobileControlPlacement(MobileControlCatalog.Fire, MobileControlPlacement.Right, 220f, 220f),
            new MobileControlPlacement(MobileControlCatalog.Jump, MobileControlPlacement.Right, 190f, 620f),
            new MobileControlPlacement(MobileControlCatalog.Reload, MobileControlPlacement.Right, 420f, 620f),
            new MobileControlPlacement(MobileControlCatalog.Grenade, MobileControlPlacement.Left, 230f, 620f),
            new MobileControlPlacement(MobileControlCatalog.Context, MobileControlPlacement.Left, 450f, 620f)
        };

        private static MobileControlsSettings active;
        private static MobileControlsSettings defaults;

        /// <summary>The asset in use, or an instance with the code defaults. Never null.</summary>
        public static MobileControlsSettings Active
        {
            get
            {
                if (active != null) return active;
                if (defaults == null)
                {
                    defaults = CreateInstance<MobileControlsSettings>();
                    defaults.hideFlags = HideFlags.HideAndDontSave;
                }
                return defaults;
            }
        }

        /// <summary>Set by ThirdPersonCamera from PlayerSettings. Null selects the code defaults.</summary>
        public static void SetActive(MobileControlsSettings value)
        {
            active = value;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            active = null;
        }
    }
}
