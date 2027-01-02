using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>Rules that only some maps have. A scene uses them through a MapRulesSource.</summary>
    [CreateAssetMenu(fileName = "MapRules", menuName = "Flag Bandits/Map Rules")]
    public class MapRules : ScriptableObject
    {
        [Tooltip("Players get a jetpack on this map")]
        public bool jetpackEnabled;
    }
}
