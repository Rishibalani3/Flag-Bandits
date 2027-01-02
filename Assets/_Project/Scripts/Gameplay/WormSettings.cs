using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>Tunable values of the Desert Rally worm (MAP_DESERT_RALLY.md section 8.2).</summary>
    [CreateAssetMenu(fileName = "WormSettings", menuName = "Flag Bandits/Worm Settings")]
    public class WormSettings : ScriptableObject
    {
        [Header("Timetable")]
        [Tooltip("Seconds after the round starts until the worm breaches for the first time")]
        public float firstBreach = 15f;

        [Tooltip("Seconds between two breaches. The worm goes through the holes in order")]
        public float interval = 12f;

        [Tooltip("The sand starts to bulge this many seconds before a breach")]
        public float warningSeconds = 2.5f;

        [Header("Hit")]
        [Tooltip("Meters around the middle of the hole")]
        public float radius = 4f;

        [Tooltip("Seconds during which the breach hits")]
        public float activeSeconds = 0.3f;

        [Tooltip("Feet or wheels higher than this (m) are missed, so a well-timed jump dodges it")]
        public float maxTriggerHeight = 0.5f;

        public float playerDamage = 56f;
        public float vehicleDamage = 100f;

        [Header("Launch (m/s, straight up)")]
        public float playerLaunchSpeed = 21f;
        public float vehicleLaunchSpeed = 16f;

        [Header("Kill feed (at most 16 characters)")]
        public string killerName = "Worm";
        public string killLabel = "Breach";

        [Header("Look and sound")]
        [Tooltip("The last part of the warning: the bulge waits at the hole and the ground shakes")]
        public float shakeSeconds = 0.8f;

        [Tooltip("Players this close (m) to the hole feel the ground shake")]
        public float shakeDistance = 16f;

        [Range(0f, 1f)] public float shakeStrength = 0.1f;

        [Tooltip("Seconds the worm stays above the ground. Looks only")]
        public float bodySeconds = 1.2f;

        [Range(0f, 1f)] public float rumbleVolume = 0.7f;
    }
}
