using UnityEngine;

namespace FlagBandits.Vehicles
{
    /// <summary>Tunable values of rockets, mines and oil (MAP_DESERT_RALLY.md sections 9.2, 9.4, 9.5 and 12).</summary>
    [CreateAssetMenu(fileName = "GadgetSettings", menuName = "Flag Bandits/Gadget Settings")]
    public class GadgetSettings : ScriptableObject
    {
        [Header("Pads")]
        public float padRadius = 2f;
        public float padRespawnSeconds = 20f;

        [Header("Rockets (gunner)")]
        public int rocketCount = 2;
        [Tooltip("m/s")]
        public float rocketSpeed = 40f;
        [Tooltip("Seconds until a rocket that hits nothing is gone")]
        public float rocketLifeSeconds = 2.5f;
        [Tooltip("Seconds between two rockets")]
        public float rocketCooldownSeconds = 0.6f;
        [Tooltip("Meters")]
        public float rocketSplash = 3.5f;
        [Tooltip("Direct hit on a buggy")]
        public float rocketVehicleDamage = 200f;
        [Tooltip("Right in the blast. Less further out")]
        public float rocketPlayerDamage = 128f;
        [Tooltip("Share of the damage left at the edge of the splash")]
        [Range(0f, 1f)] public float rocketEdgeShare = 0.25f;

        [Header("Mines (driver)")]
        public int mineCount = 2;
        public float mineVehicleDamage = 250f;
        public float minePlayerDamage = 144f;
        [Tooltip("An enemy this close (m) sets it off. The blast is as wide")]
        public float mineTriggerRadius = 2.5f;
        public float mineArmSeconds = 1f;
        public float mineLifeSeconds = 45f;

        [Header("Oil (driver)")]
        public int oilCount = 1;
        [Tooltip("Meters")]
        public float oilRadius = 3f;
        [Tooltip("Seconds an enemy buggy spins")]
        public float oilSpinSeconds = 1.2f;
        public float oilLifeSeconds = 12f;
        [Tooltip("How fast enemies on foot can change direction on oil (m/s per second)")]
        public float oilFootGrip = 8f;

        [Header("Burning oil")]
        [Tooltip("The slick is gone afterwards")]
        public float oilFireSeconds = 4f;
        public float oilFirePlayerDamagePerSecond = 40f;
        public float oilFireVehicleDamagePerSecond = 25f;
        public float oilFireTickSeconds = 0.25f;

        [Header("All")]
        [Tooltip("Own rockets, mines and fire still hurt yourself, by this share")]
        public float selfDamageMultiplier = 0.5f;

        public int GetCount(GadgetKind kind)
        {
            switch (kind)
            {
                case GadgetKind.Rockets: return rocketCount;
                case GadgetKind.Mines: return mineCount;
                case GadgetKind.Oil: return oilCount;
                default: return 0;
            }
        }
    }
}
