using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>Put one in a scene to give that map its own rules. Scenes without one play by the normal rules.</summary>
    public class MapRulesSource : MonoBehaviour
    {
        [SerializeField] private MapRules rules;

        private static MapRulesSource active;

        /// <summary>The rules of the map being played, or null on maps with the normal rules.</summary>
        public static MapRules Current => active != null ? active.rules : null;

        private void OnEnable()
        {
            active = this;
        }

        private void OnDisable()
        {
            if (active == this) active = null;
        }
    }
}
