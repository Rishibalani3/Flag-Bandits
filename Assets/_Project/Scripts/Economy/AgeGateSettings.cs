using UnityEngine;

namespace FlagBandits.Economy
{
    /// <summary>Values of the age question (SHOP_ECONOMY.md sections 9 and 11).</summary>
    [CreateAssetMenu(fileName = "AgeGateSettings", menuName = "Flag Bandits/Age Gate Settings")]
    public class AgeGateSettings : ScriptableObject
    {
        [Tooltip("Younger players cannot play")]
        public int minimumAge = 13;

        [Tooltip("From this age a player counts as an adult, below it as a teen")]
        public int adultAge = 18;

        [Tooltip("Days until a blocked device is asked again")]
        public int retryDays = 30;

        [Tooltip("How many years back the year list goes")]
        public int yearsInList = 100;

        private static AgeGateSettings defaults;

        /// <summary>The asset, or the default values above if it is missing, so the question is never skipped.</summary>
        public static AgeGateSettings Current
        {
            get
            {
                AgeGateSettings asset = EconomyLocator.AgeGate;
                if (asset != null) return asset;
                if (defaults == null) defaults = CreateInstance<AgeGateSettings>();
                return defaults;
            }
        }
    }
}
