using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>Numbers of the anti-air cannon on Sky Islands (docs/design/MAP_SKY_ISLANDS.md, section 6.2).</summary>
    [CreateAssetMenu(fileName = "AACannonSettings", menuName = "Flag Bandits/AA Cannon Settings")]
    public class AACannonSettings : ScriptableObject
    {
        [Header("Aim & Shell")]
        [Tooltip("Shells never burst closer than this to the cannon (m). One that hits something nearer does nothing")]
        [Min(0f)] public float minRange = 8f;
        [Tooltip("Shells burst at this distance at the latest (m)")]
        [Min(0f)] public float maxRange = 38f;
        [Tooltip("Lowest aim in degrees. Negative = down")]
        public float minPitch = -10f;
        [Tooltip("Highest aim in degrees")]
        public float maxPitch = 75f;
        [Min(1f)] public float shellSpeed = 45f;
        [Min(0f)] public float reloadSeconds = 1.2f;

        [Header("Burst")]
        [Min(0.1f)] public float burstRadius = 5f;
        [Tooltip("The shell also bursts where it passes an enemy in the air this closely (m)")]
        [Min(0f)] public float proximityRadius = 3f;
        [Tooltip("Damage in the middle of the burst")]
        [Min(0f)] public float maxDamage = 65f;
        [Tooltip("Damage at the edge of the burst")]
        [Min(0f)] public float minDamage = 25f;
        [Tooltip("Seconds of jetpack fuel a hit takes")]
        [Min(0f)] public float fuelDrain = 0.8f;
        [Tooltip("The same for a flag carrier, who has half a tank")]
        [Min(0f)] public float carrierFuelDrain = 0.2f;
        [Tooltip("Share of damage and drain for players on the ground. 0 = the cannon can't hurt them")]
        [Range(0f, 1f)] public float groundedMultiplier = 0f;
        [Tooltip("Shown in the kill feed. At most 16 characters")]
        public string killLabel = "Cannon";

        [Header("Operator")]
        [Min(0f)] public float interactRadius = 2.6f;
        [Min(0f)] public float maxInteractHeightDiff = 2.5f;
        [Tooltip("An operator farther away than this (m) loses the cannon")]
        [Min(0f)] public float maxOperateDistance = 3.4f;
        [Tooltip("Extra reach (m) the Master Client allows for lag")]
        [Min(0f)] public float serverRangeTolerance = 0.85f;
        [Tooltip("Aim speed with the move stick or WASD (degrees per second)")]
        [Min(0f)] public float stickAimSpeed = 80f;

        [Header("Look")]
        [Tooltip("Height of the barrel's turning point above the mount (m). Shells start there")]
        public float pivotHeight = 0.8f;
        [Tooltip("The operator's camera: this far above and behind the turning point (m)")]
        public float viewHeight = 1.5f;
        public float viewDistance = 2.6f;
        public Material bodyMaterial;
        public Material barrelMaterial;
        public Material shellMaterial;
    }
}
