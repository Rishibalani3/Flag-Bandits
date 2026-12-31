using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>Tunable values of the Desert Rally train (MAP_DESERT_RALLY.md section 8.1).</summary>
    [CreateAssetMenu(fileName = "TrainSettings", menuName = "Flag Bandits/Train Settings")]
    public class TrainSettings : ScriptableObject
    {
        [Header("Size (m)")]
        public float length = 48f;
        public float width = 4f;
        public float height = 4f;

        [Header("Timetable")]
        [Tooltip("Meters per second")]
        public float speed = 16f;

        [Tooltip("Seconds between two trains")]
        public float period = 40f;

        [Tooltip("Seconds after the round starts until the first train enters the map")]
        public float firstPass = 25f;

        [Tooltip("Bells and lights start this many seconds before the train enters the map")]
        public float warningSeconds = 4f;

        [Header("Damage")]
        public float playerDamage = 200f;

        [Tooltip("Used from build step 3 (buggies)")]
        public float vehicleDamage = 9999f;

        [Tooltip("Shown as the killer, at most 16 characters")]
        public string killerName = "Train";

        [Tooltip("Shown as the weapon, at most 16 characters")]
        public string killLabel = "Run over";

        [Header("Bots")]
        [Tooltip("Bots stop using a crossing this many seconds before the train reaches it")]
        public float botLinkCloseLead = 2.5f;

        [Tooltip("Bots use a crossing again this many seconds after the train has left it")]
        public float botLinkOpenDelay = 0.3f;

        [Header("Warning signals")]
        public float lampBlinkSeconds = 0.35f;

        [Range(0f, 1f)] public float bellVolume = 0.5f;
        [Range(0f, 1f)] public float hornVolume = 0.7f;
        [Range(0f, 1f)] public float rumbleVolume = 0.8f;
    }
}
