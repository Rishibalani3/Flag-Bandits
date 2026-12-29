using UnityEngine;

namespace FlagBandits.Combat
{
    [CreateAssetMenu(fileName = "HealthSettings", menuName = "Flag Bandits/Health Settings")]
    public class HealthSettings : ScriptableObject
    {
        [Header("Health Values")]
        [Tooltip("Maximum starting health")]
        public float maxHealth = 100f;

        [Tooltip("Whether the entity can take damage")]
        public bool isInvulnerable = false;

        [Tooltip("Seconds before respawning after death")]
        public float respawnDelay = 3f;

        [Header("Auto-Healing (Out of Combat Regen)")]
        [Tooltip("If true, health regenerates automatically after being out of combat")]
        public bool enableRegen = true;

        [Tooltip("Seconds without taking damage before auto-healing starts")]
        public float regenDelaySeconds = 4f;

        [Tooltip("Health restored per second while regenerating")]
        public float regenRatePerSecond = 20f;

        [Tooltip("Regen rate multiplier while carrying a flag (0 disables regen for carriers)")]
        [Range(0f, 1f)]
        public float flagCarrierRegenMultiplier = 0.5f;
    }
}
