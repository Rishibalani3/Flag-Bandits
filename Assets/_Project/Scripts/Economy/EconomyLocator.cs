using UnityEngine;

namespace FlagBandits.Economy
{
    /// <summary>
    /// Small pointer kept in a Resources folder so code can reach the economy settings in a build.
    /// The settings assets themselves stay in Settings/, where Resources.Load cannot see them.
    /// </summary>
    public class EconomyLocator : ScriptableObject
    {
        private const string ResourceName = "EconomyLocator";

        [SerializeField] private EconomySettings settings;
        [SerializeField] private AgeGateSettings ageGate;
        [SerializeField] private CosmeticCatalog catalog;

        private static EconomyLocator cached;

        /// <summary>Null when the asset is missing. Callers then treat everything as switched off.</summary>
        public static EconomySettings Settings => Load() != null ? cached.settings : null;

        /// <summary>Null when the asset is missing. Use AgeGateSettings.Current instead.</summary>
        internal static AgeGateSettings AgeGate => Load() != null ? cached.ageGate : null;

        /// <summary>Null when the asset is missing. Everyone then wears the standard look.</summary>
        public static CosmeticCatalog Catalog => Load() != null ? cached.catalog : null;

        private static EconomyLocator Load()
        {
            if (cached == null) cached = Resources.Load<EconomyLocator>(ResourceName);
            return cached;
        }
    }
}
