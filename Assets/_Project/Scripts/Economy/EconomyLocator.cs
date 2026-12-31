using UnityEngine;

namespace FlagBandits.Economy
{
    /// <summary>
    /// Small pointer kept in a Resources folder so code can reach the economy settings in a build.
    /// EconomySettings.asset itself stays in Settings/, where Resources.Load cannot see it.
    /// </summary>
    public class EconomyLocator : ScriptableObject
    {
        private const string ResourceName = "EconomyLocator";

        [SerializeField] private EconomySettings settings;

        private static EconomyLocator cached;

        /// <summary>Null when the asset is missing. Callers then treat everything as switched off.</summary>
        public static EconomySettings Settings
        {
            get
            {
                if (cached == null) cached = Resources.Load<EconomyLocator>(ResourceName);
                return cached != null ? cached.settings : null;
            }
        }
    }
}
