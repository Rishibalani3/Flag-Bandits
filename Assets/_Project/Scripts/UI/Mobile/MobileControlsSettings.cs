using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace FlagBandits.UI
{
    public enum ControlSide
    {
        Left = 0,
        Right = 1
    }

    [Serializable]
    public struct AimAssistTierSettings
    {
        [Tooltip("Half-width radius (m) at target for friction slowdown cone")]
        public float frictionConeRadius;
        [Range(0.1f, 1f)]
        [Tooltip("Sensitivity multiplier while crosshair is inside the friction cone")]
        public float frictionMult;
        [Range(0f, 1f)]
        [Tooltip("Fraction of target angular velocity added for tracking")]
        public float trackingShare;
        [Tooltip("Max gentle pull toward target in deg/sec while firing")]
        public float pullMaxDegPerSec;
    }

    [Serializable]
    public struct MobileControlPresetEntry
    {
        public string id;
        public ControlSide side;
        public float x;
        public float y;
        public float scale;

        public MobileControlPresetEntry(string id, ControlSide side, float x, float y, float scale = 1f)
        {
            this.id = id;
            this.side = side;
            this.x = x;
            this.y = y;
            this.scale = scale;
        }
    }

    [Serializable]
    public struct MobileControlPreset
    {
        public string presetId;
        public string displayName;
        public MobileControlPresetEntry[] entries;
    }

    /// <summary>
    /// Tuning values and default presets for Mobile Controls spec v2 (UI_DESIGN.md section 7.13).
    /// Master asset lives at Assets/_Project/Settings/MobileControlsSettings.asset.
    /// Colors and fonts still come from UITheme.asset.
    /// </summary>
    [CreateAssetMenu(fileName = "MobileControlsSettings", menuName = "Flag Bandits/Mobile Controls Settings")]
    public class MobileControlsSettings : ScriptableObject
    {
        private static MobileControlsSettings cachedFallback;

        [Header("Move Stick (7.3)")]
        public float moveMaxTravel = 100f;
        [Range(0f, 0.5f)] public float moveDeadZone = 0.12f;
        [Range(0.3f, 1f)] public float sprintStartThreshold = 0.80f;
        [Range(0.2f, 1f)] public float sprintStopThreshold = 0.70f;
        [Range(0f, 20f)] public float axisSnapDegrees = 8f;
        public float moveHomeFadeSeconds = 0.12f;
        public float moveBaseSize = 240f;
        public float moveKnobSize = 100f;
        public Vector2 moveZoneAnchorMin = new Vector2(0f, 0f);
        public Vector2 moveZoneAnchorMax = new Vector2(0.36f, 0.72f);

        [Header("Fire & Grenade Aim Stick (7.4)")]
        [Tooltip("Degrees of camera turn per reference pixel dragged")]
        public float lookDegPerPx = 0.20f;
        [Tooltip("Vertical look gain relative to horizontal")]
        public float pitchRatio = 0.75f;
        [Tooltip("Drag sensitivity multiplier while holding Fire stick")]
        public float fireDragMul = 0.85f;
        [Tooltip("Drag distance (ref px) where edge-turn spin begins")]
        public float edgeStart = 90f;
        [Tooltip("Drag distance (ref px) for full edge-turn spin (origin follows past this)")]
        public float edgeFull = 170f;
        [Tooltip("Maximum horizontal edge-turn speed (deg/s)")]
        public float edgeYawMax = 180f;
        [Tooltip("Maximum vertical edge-turn speed (deg/s)")]
        public float edgePitchMax = 60f;
        [Range(0f, 0.9f)]
        [Tooltip("Sin(30 deg) = 0.5: vertical edge turn only engages steeper than 30 deg")]
        public float edgePitchVerticalThreshold = 0.5f;

        [Header("Look Zone Acceleration (7.5)")]
        public Vector2 lookZoneAnchorMin = new Vector2(0.36f, 0f);
        public Vector2 lookZoneAnchorMax = new Vector2(1f, 0.85f);
        public float lookAccelMinSpeed = 800f;
        public float lookAccelMaxSpeed = 2400f;
        public float lookAccelMaxGain = 1.35f;

        [Header("Touch Aim Assist (7.6)")]
        public float assistConeWorldRadius = 1.0f;
        public float assistConeMinDeg = 2f;
        public float assistConeMaxDeg = 8f;
        public float assistAimHeightOffset = 0.2f;
        public float meleeAssistRange = 4f;
        public float trackingMaxDegPerSec = 90f;
        public float flickSuppressDegPerSec = 150f;
        public float flickSuppressSeconds = 0.25f;
        public AimAssistTierSettings aimAssistLight = new AimAssistTierSettings
        {
            frictionConeRadius = 0.6f,
            frictionMult = 0.60f,
            trackingShare = 0.35f,
            pullMaxDegPerSec = 10f
        };
        public AimAssistTierSettings aimAssistStrong = new AimAssistTierSettings
        {
            frictionConeRadius = 0.6f,
            frictionMult = 0.45f,
            trackingShare = 0.55f,
            pullMaxDegPerSec = 18f
        };

        [Header("Grenade Stick (7.7)")]
        public float grenadeQuickTapSeconds = 0.18f;
        public float grenadeQuickTapMaxPx = 20f;
        public float grenadeCancelOffsetY = 170f;
        public float grenadeCancelChipSize = 120f;

        [Header("Visual Sizes & Hit Radii (7.2, 7.9)")]
        public float fireVisualSize = 200f;
        public float jumpVisualSize = 140f;
        public float grenadeVisualSize = 130f;
        public float swapVisualSize = 120f;
        public Vector2 contextVisualSize = new Vector2(240f, 110f);
        public float fireKnobSize = 72f;
        public float standardHitPadding = 20f;
        public float fireHitPadding = 40f;
        public float minHitRadius = 60f;
        public float shotPulseScale = 1.06f;
        public float shotPulseSeconds = 0.08f;

        [Header("Opacity (7.9)")]
        [Range(0.2f, 1f)] public float defaultOpacity = 0.60f;
        [Range(0.2f, 1f)] public float minOpacity = 0.20f;
        [Range(0.2f, 1f)] public float maxOpacity = 1.00f;
        [Range(0f, 1f)] public float disabledAlphaRatio = 0.25f;
        [Range(0f, 1f)] public float moveGhostAlphaRatio = 0.50f;
        [Range(0f, 1f)] public float edgeInnerRingAlpha = 0.35f;
        [Range(0f, 1f)] public float edgeOuterRingRestAlpha = 0.40f;
        [Range(0f, 1f)] public float edgeOuterRingFullAlpha = 1.00f;

        [Header("Settings Ranges (7.12)")]
        public float lookSensMin = 0.3f;
        public float lookSensMax = 2.0f;
        public float lookSensDefault = 1.0f;
        public float turnSpeedMin = 0.5f;
        public float turnSpeedMax = 1.5f;
        public float turnSpeedDefault = 1.0f;

        [Header("Presets (7.11)")]
        public MobileControlPreset[] presets = CreateDefaultPresets();

        public static MobileControlsSettings LoadFallback()
        {
            if (cachedFallback != null) return cachedFallback;

            cachedFallback = Resources.Load<MobileControlsSettings>("MobileControlsSettings");
#if UNITY_EDITOR
            if (cachedFallback == null)
            {
                cachedFallback = UnityEditor.AssetDatabase.LoadAssetAtPath<MobileControlsSettings>(
                    "Assets/_Project/Settings/MobileControlsSettings.asset");
            }
#endif
            if (cachedFallback == null)
            {
                cachedFallback = CreateInstance<MobileControlsSettings>();
                cachedFallback.hideFlags = HideFlags.HideAndDontSave;
                cachedFallback.presets = CreateDefaultPresets();
            }
            return cachedFallback;
        }

        public static void SetCachedInstance(MobileControlsSettings instance)
        {
            if (instance != null) cachedFallback = instance;
        }

        public float ComputeHitRadius(string id, float scale)
        {
            float visualDiameter;
            float pad = standardHitPadding;
            switch (id)
            {
                case "fire":
                    visualDiameter = fireVisualSize;
                    pad = fireHitPadding;
                    break;
                case "jump":
                    visualDiameter = jumpVisualSize;
                    break;
                case "grenade":
                    visualDiameter = grenadeVisualSize;
                    break;
                case "swap":
                    visualDiameter = swapVisualSize;
                    break;
                case "move":
                    visualDiameter = moveBaseSize;
                    break;
                default:
                    visualDiameter = 120f;
                    break;
            }
            return Mathf.Max((visualDiameter * 0.5f) * scale + pad, minHitRadius);
        }

        public MobileControlPreset GetPreset(string presetId)
        {
            if (presets != null)
            {
                for (int i = 0; i < presets.Length; i++)
                {
                    if (string.Equals(presets[i].presetId, presetId, StringComparison.OrdinalIgnoreCase))
                    {
                        return presets[i];
                    }
                }
                if (presets.Length > 0) return presets[0];
            }
            var fallback = CreateDefaultPresets();
            return fallback[0];
        }

        public static MobileControlPreset[] CreateDefaultPresets()
        {
            return new[]
            {
                new MobileControlPreset
                {
                    presetId = "thumbs",
                    displayName = "Thumbs",
                    entries = new[]
                    {
                        new MobileControlPresetEntry("move", ControlSide.Left, 260f, 230f, 1f),
                        new MobileControlPresetEntry("fire", ControlSide.Right, 190f, 190f, 1f),
                        new MobileControlPresetEntry("jump", ControlSide.Right, 420f, 110f, 1f),
                        new MobileControlPresetEntry("grenade", ControlSide.Right, 380f, 340f, 1f),
                        new MobileControlPresetEntry("swap", ControlSide.Right, 200f, 420f, 1f),
                        new MobileControlPresetEntry("context", ControlSide.Right, 620f, 330f, 1f),
                    }
                },
                new MobileControlPreset
                {
                    presetId = "claw",
                    displayName = "Claw",
                    entries = new[]
                    {
                        new MobileControlPresetEntry("move", ControlSide.Left, 260f, 230f, 1f),
                        new MobileControlPresetEntry("fire", ControlSide.Right, 220f, 220f, 1f),
                        new MobileControlPresetEntry("jump", ControlSide.Right, 190f, 640f, 1f),
                        new MobileControlPresetEntry("grenade", ControlSide.Left, 230f, 620f, 1f),
                        new MobileControlPresetEntry("swap", ControlSide.Right, 420f, 640f, 1f),
                        new MobileControlPresetEntry("context", ControlSide.Left, 470f, 620f, 1f),
                    }
                },
                new MobileControlPreset
                {
                    presetId = "lefty",
                    displayName = "Lefty",
                    entries = new[]
                    {
                        new MobileControlPresetEntry("move", ControlSide.Right, 260f, 230f, 1f),
                        new MobileControlPresetEntry("fire", ControlSide.Left, 190f, 190f, 1f),
                        new MobileControlPresetEntry("jump", ControlSide.Left, 420f, 110f, 1f),
                        new MobileControlPresetEntry("grenade", ControlSide.Left, 380f, 340f, 1f),
                        new MobileControlPresetEntry("swap", ControlSide.Left, 200f, 420f, 1f),
                        new MobileControlPresetEntry("context", ControlSide.Left, 620f, 330f, 1f),
                    }
                }
            };
        }
    }
}
