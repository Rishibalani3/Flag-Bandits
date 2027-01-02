using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>Put one in a scene to give that map its own rules. Scenes without one play by the normal rules.</summary>
    public class MapRulesSource : MonoBehaviour
    {
        [SerializeField] private MapRules rules;

        public MapRules Rules => rules;
    }
}
