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

        [Tooltip("Below this share of the tank the fuel display warns")]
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

        [Tooltip("Seconds without a jetpack after a respawn, so nobody launches into the spawn roof")]
        [Min(0f)] public float respawnLockSeconds = 0.5f;

        [Header("Touch")]
        [Tooltip("Stick: move stick at its edge in the air. HoldJump: hold the Jump button. Both: either one")]
        public TouchFlyMode touchFlyMode = TouchFlyMode.Both;

        [Header("Flame")]
        [Tooltip("No flame when empty. Made by Flag Bandits > Setup Jetpack Art")]
        public Material flameMaterial;

        [Tooltip("Flame pieces per second from each of the two nozzles")]
        [Min(0f)] public float flamePiecesPerSecond = 40f;

        [Tooltip("How long a piece lives (seconds)")]
        [Min(0.01f)] public float flameSeconds = 0.25f;

        [Tooltip("Size of a fresh piece (m)")]
        [Min(0f)] public float flameSize = 0.28f;

        [Tooltip("How fast the pieces shoot down (m/s)")]
        [Min(0f)] public float flameSpeed = 5f;

        public Color flameStartColor = new Color(1f, 0.85f, 0.25f);
        public Color flameEndColor = new Color(1f, 0.25f, 0.05f);

        [Tooltip("The right nozzle, measured from the player's center. The left one is mirrored")]
        public Vector3 flameNozzle = new Vector3(0.2f, -0.45f, -0.4f);

        [Tooltip("Flames farther from the camera than this (m) are not drawn")]
        [Min(0f)] public float flameRange = 60f;
    }
}
