using UnityEngine;

namespace FlagBandits.Combat
{
    [CreateAssetMenu(fileName = "GrenadeSettings", menuName = "Flag Bandits/Grenade Settings")]
    public class GrenadeSettings : ScriptableObject
    {
        [Header("Inventory")]
        [Tooltip("Grenades a player spawns with")]
        public int startingGrenades = 0;

        [Tooltip("Grenades granted by a pickup")]
        public int pickupGrantCount = 2;

        [Tooltip("Maximum grenades a player can carry")]
        public int maxGrenades = 4;

        [Header("Throw Physics")]
        [Tooltip("Forward throw speed in m/s")]
        public float throwSpeed = 18f;

        [Tooltip("Extra upward velocity boost in m/s")]
        public float upwardThrowBoost = 4.5f;

        [Tooltip("Seconds from throw to detonation")]
        public float fuseSeconds = 2.2f;

        [Tooltip("Minimum seconds between grenade throws")]
        public float throwCooldown = 0.8f;

        [Tooltip("Surface bounciness (0 = no bounce, 1 = full bounce)")]
        [Range(0f, 0.9f)]
        public float bounciness = 0.45f;

        [Header("Explosion & Damage")]
        [Tooltip("Splash damage radius in meters")]
        public float explosionRadius = 4.5f;

        [Tooltip("Damage at explosion center")]
        public float maxDamage = 100f;

        [Tooltip("Minimum damage at outer edge of explosionRadius")]
        public float minDamage = 20f;

        [Tooltip("Multiplier applied if thrower hits themselves")]
        [Range(0f, 1f)]
        public float selfDamageMultiplier = 0.5f;

        [Tooltip("Physics impulse applied to dynamic rigidbodies")]
        public float explosionImpulse = 450f;

        [Tooltip("Layers checked for splash damage and occlusion")]
        public LayerMask damageLayers = ~0;
    }
}
