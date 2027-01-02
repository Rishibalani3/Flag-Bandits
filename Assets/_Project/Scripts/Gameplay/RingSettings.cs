using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>Numbers shared by every boost ring (docs/design/MAP_SKY_ISLANDS.md, section 7.2).</summary>
    [CreateAssetMenu(fileName = "RingSettings", menuName = "Flag Bandits/Ring Settings")]
    public class RingSettings : ScriptableObject
    {
        [Tooltip("Inner radius (m)")]
        [Min(0f)] public float radius = 2.2f;

        [Tooltip("Speed of the push (m/s)")]
        [Min(0f)] public float boostSpeed = 16f;

        [Tooltip("The push for a flag carrier compared to a normal one")]
        [Range(0f, 1f)] public float carrierBoostMultiplier = 0.75f;

        [Tooltip("Seconds of push")]
        [Min(0f)] public float boostSeconds = 0.9f;

        [Tooltip("Seconds until the same player can use the same ring again")]
        [Min(0f)] public float reuseSeconds = 3f;
    }
}
