using System.Collections.Generic;
using UnityEngine;
using FlagBandits.UI;

namespace FlagBandits.Player
{
    /// <summary>
    /// Feel values for touch controls: fire button drag and aim assist.
    /// Referenced from PlayerSettings.mobileControls; code defaults apply when no asset is assigned.
    /// </summary>
    [CreateAssetMenu(fileName = "MobileControlsSettings", menuName = "Flag Bandits/Mobile Controls Settings")]
    public class MobileControlsSettings : ScriptableObject
    {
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
