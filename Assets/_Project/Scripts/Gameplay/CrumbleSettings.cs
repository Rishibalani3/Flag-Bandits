using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>Tunable values of the Cracker Bridge (MAP_SKY_ISLANDS.md section 5.5).</summary>
    [CreateAssetMenu(fileName = "CrumbleSettings", menuName = "Flag Bandits/Crumble Settings")]
    public class CrumbleSettings : ScriptableObject
    {
        [Header("Timing")]
        [Tooltip("A stone falls this many seconds after the first foot touches it")]
        [Min(0f)] public float fallDelay = 0.8f;

        [Tooltip("A fallen stone is back after this many seconds")]
        [Min(0f)] public float returnSeconds = 8f;

        [Header("Looks")]
        [Tooltip("How far a stone shakes while it warns (m)")]
        [Min(0f)] public float shakeDistance = 0.08f;

        [Tooltip("Shakes per second")]
        [Min(0f)] public float shakeSpeed = 14f;

        [Tooltip("How long a falling stone stays visible. It is already gone for feet")]
        [Min(0f)] public float dropSeconds = 0.5f;

        [Header("Touch")]
        [Tooltip("Feet this close to the top of a stone count as standing on it (m)")]
        [Min(0.05f)] public float touchHeight = 0.3f;
    }
}
