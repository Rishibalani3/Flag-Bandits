using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Rules that only some maps have. A scene uses them through a MapRulesSource.
    /// The start values are those of Sky Islands (docs/design/MAP_SKY_ISLANDS.md, section 12).
    /// </summary>
    [CreateAssetMenu(fileName = "MapRules", menuName = "Flag Bandits/Map Rules")]
    public class MapRules : ScriptableObject
    {
        [Tooltip("Players get a jetpack on this map")]
        public bool jetpackEnabled;

        [Header("Falling")]
        [Tooltip("Falling below killY kills. Off = the player is put back at their spawn, like on maps without these rules")]
        public bool fallKills = true;

        [Tooltip("Height below which a falling player dies")]
        public float killY = -24f;

        [Tooltip("An enemy who hurt the player at most this many seconds before the fall gets the kill")]
        [Min(0f)] public float knockoutCreditSeconds = 5f;

        [Tooltip("Shown as the killer when nobody gets the kill. At most 16 characters")]
        public string fallKillerName = "The Void";

        [Tooltip("Shown instead of a weapon in the kill feed. At most 16 characters")]
        public string fallLabel = "Fall";

        [Header("Balloon Flag")]
        [Tooltip("A flag dropped over nothing hangs in the air, at least this high")]
        public float flagBalloonMinY = -6f;

        [Tooltip("And at most this high")]
        public float flagBalloonMaxY = 16f;
    }
}
