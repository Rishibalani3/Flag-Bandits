using UnityEngine;

namespace FlagBandits.Combat
{
    [CreateAssetMenu(fileName = "WeaponSettings", menuName = "Flag Bandits/Weapon Settings")]
    public class WeaponSettings : ScriptableObject
    {
        [Header("General")]
        [Tooltip("Weapon archetype")]
        public WeaponType weaponType = WeaponType.Pistol;

        [Tooltip("Name of the weapon")]
        public string weaponName = "Basic Pistol";

        [Tooltip("Automatic fire while holding trigger")]
        public bool isAutomatic = true;

        [Header("Combat Stats")]
        [Tooltip("Damage dealt per hit (or per pellet for shotgun)")]
        public float damage = 20f;

        [Tooltip("Rate of fire in rounds (or swings) per second")]
        public float fireRate = 5f;

        [Tooltip("Maximum effective range in meters")]
        public float maxRange = 60f;

        [Header("Damage Falloff")]
        [Tooltip("If true, damage falls off linearly between falloffStartDistance and falloffEndDistance")]
        public bool enableDamageFalloff = true;

        [Tooltip("Distance in meters where damage begins to fall off (full damage inside this range)")]
        public float falloffStartDistance = 15f;

        [Tooltip("Distance in meters where damage reaches minDamageMultiplier")]
        public float falloffEndDistance = 45f;

        [Tooltip("Minimum damage multiplier at or beyond falloffEndDistance")]
        [Range(0f, 1f)]
        public float minDamageMultiplier = 0.5f;

        public float EvaluateDamage(float distance)
        {
            if (!enableDamageFalloff || falloffEndDistance <= falloffStartDistance)
            {
                return damage;
            }

            float t = Mathf.InverseLerp(falloffStartDistance, falloffEndDistance, distance);
            return damage * Mathf.Lerp(1f, Mathf.Clamp01(minDamageMultiplier), t);
        }

        [Header("Combat Stats (Continued)")]

        [Tooltip("Number of pellets fired per shot (1 for single-shot, >1 for shotgun)")]
        public int pelletsPerShot = 1;

        [Tooltip("Random cone spread in degrees")]
        public float spreadAngleDegrees = 0f;

        [Tooltip("Sweep radius in meters for melee attacks")]
        public float meleeSweepRadius = 0.65f;

        [Tooltip("Physics impulse force applied to rigidbodies upon impact")]
        public float impactForce = 150f;

        [Header("Ammo")]
        [Tooltip("If true, this weapon never runs out of ammo")]
        public bool infiniteAmmo = true;

        [Tooltip("Ammo granted when picked up")]
        public int startingAmmo = 0;

        [Tooltip("Maximum ammo capacity")]
        public int maxAmmo = 0;

        [Header("Movement")]
        [Tooltip("Walk and sprint speed with this weapon in hand. 1 = full speed")]
        [Range(0.5f, 1f)] public float moveSpeedFactor = 1f;

        [Tooltip("Multiplied on top while the other big gun (rifle or shotgun) is carried too")]
        [Range(0.5f, 1f)] public float twoGunsSpeedFactor = 1f;

        [Header("Overheating")]
        [Tooltip("Seconds of non-stop fire until the gun overheats. 0 = never")]
        public float overheatSeconds = 0f;

        [Tooltip("Seconds a hot gun needs to cool down completely")]
        public float cooldownSeconds = 0f;

        [Header("Visuals & FX")]
        [Tooltip("Duration in seconds that the bullet tracer line is visible")]
        public float tracerDuration = 0.04f;

        [Tooltip("Color of the bullet tracer")]
        public Color tracerColor = new Color(1f, 0.95f, 0.3f, 1f);

        [Tooltip("Starting width of the bullet tracer")]
        public float tracerWidth = 0.12f;

        [Tooltip("Layer mask of colliders this weapon can hit")]
        public LayerMask hitLayers = ~0;
    }
}
