using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Tunable values of the sky whales Bonnie and Clyde (MAP_SKY_ISLANDS.md section 7.3). The path and the size of the
    /// back decide where a Trust Fall lands, so recheck it after changing them. Build the map again after changing the size.
    /// </summary>
    [CreateAssetMenu(fileName = "WhaleSettings", menuName = "Flag Bandits/Whale Settings")]
    public class WhaleSettings : ScriptableObject
    {
        [Header("Path: an oval around the map center (m)")]
        [Min(0f)] public float radiusX = 34f;
        [Min(0f)] public float radiusZ = 22f;

        [Tooltip("Seconds for one lap")]
        [Min(1f)] public float lapSeconds = 36f;

        [Header("Rideable back")]
        [Tooltip("Height of the top of the back")]
        public float topY = -12f;

        [Tooltip("x = width, y = length along the swimming direction (m)")]
        public Vector2 backSize = new Vector2(7f, 16f);

        [Min(0.1f)] public float backThickness = 5f;

        [Header("Call")]
        [Tooltip("The whale calls this many seconds before it is level with a flag")]
        [Min(0f)] public float callLeadSeconds = 3f;

        [Range(0f, 1f)] public float callVolume = 0.7f;

        [Tooltip("Full volume up to this distance (m)")]
        [Min(0f)] public float callFullDistance = 15f;

        [Tooltip("Silent from this distance (m)")]
        [Min(0f)] public float callSilentDistance = 75f;
    }
}
