using UnityEngine;

namespace FlagBandits.Player
{
    /// <summary>How touch players hold the jetpack on (docs/design/MAP_SKY_ISLANDS.md, section 17).</summary>
    public enum TouchFlyMode { Stick, HoldJump, Both }

    /// <summary>
    /// Jetpack numbers for Sky Islands. The island distances depend on them: after changing fuel, thrust, climb speed,
    /// flying speed or the carrier multiplier, recheck section 2.3 of docs/design/MAP_SKY_ISLANDS.md in the jetpack test scene.
    /// </summary>
    [CreateAssetMenu(fileName = "JetpackSettings", menuName = "Flag Bandits/Jetpack Settings")]
    public class JetpackSettings : ScriptableObject
    {
        [Header("Fuel")]
        [Tooltip("Seconds of thrust in a full tank")]
        [Min(0f)] public float fuelSeconds = 1.6f;

        [Tooltip("A flag carrier's tank compared to a normal one")]
        [Range(0f, 1f)] public float carrierFuelMultiplier = 0.5f;

        [Tooltip("Seconds on the ground before refuelling starts")]
        [Min(0f)] public float refuelDelay = 0.1f;

        [Tooltip("Seconds of thrust gained per second on the ground")]
        [Min(0f)] public float refuelPerSecond = 4f;

        [Tooltip("Below this share of the tank the fuel display warns. Used from build step 5")]
        [Range(0f, 1f)] public float lowFuelFraction = 0.25f;

        [Header("Flight")]
        [Tooltip("Upward acceleration in m/s². Gravity still pulls down at the same time")]
        [Min(0f)] public float thrust = 34f;

        [Tooltip("The jetpack never pushes faster upwards than this (m/s)")]
        [Min(0f)] public float maxRiseSpeed = 7.5f;

        [Tooltip("Top speed over ground (m/s) from the moment the jetpack burns until landing. A jump without it keeps the sprint speed")]
        [Min(0f)] public float maxFlySpeed = 6f;

        [Tooltip("Holding Jump from the ground burns nothing until the jump stops rising")]
        public bool waitForJumpTop = true;

        [Tooltip("Seconds without a jetpack after a respawn. Used from build step 5")]
        [Min(0f)] public float respawnLockSeconds = 0.5f;

        [Header("Touch")]
        [Tooltip("Stick: move stick at its edge in the air. HoldJump: hold the Jump button. Both: either one")]
        public TouchFlyMode touchFlyMode = TouchFlyMode.Both;
    }
}
