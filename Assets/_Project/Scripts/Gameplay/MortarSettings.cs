using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Tunable settings for the Clock Tower Center Mortar (MAP_RUINED_TOWN §8.3).
    /// </summary>
    [CreateAssetMenu(fileName = "MortarSettings", menuName = "Flag Bandits/Mortar Settings")]
    public class MortarSettings : ScriptableObject
    {
        [Header("Ballistics & Range (MAP_RUINED_TOWN §8.3)")]
        [Tooltip("Cooldown seconds between shots")]
        public float reloadSeconds = 3.0f;

        [Tooltip("Minimum horizontal distance from tower center (m)")]
        public float minRange = 15.0f;

        [Tooltip("Maximum horizontal distance from tower center (m) — keeps flags/spawns unreachable")]
        public float maxRange = 27.0f;

        [Tooltip("Explosion splash radius (m)")]
        public float splashRadius = 3.5f;

        [Tooltip("Shell flight time in seconds (gives enemies time to read warning ring and dodge)")]
        public float flightDuration = 1.6f;

        [Tooltip("Peak height above the higher of start/target for the visual arc")]
        public float arcApexHeight = 20.0f;

        [Tooltip("Height above map center from which the Master Client raycasts downward so roofs block shells")]
        public float skyRaycastHeight = 45.0f;

        [Header("Damage")]
        [Tooltip("Damage at the blast centre for anything that is not a player (e.g. dummies)")]
        public float maxDamage = 95.0f;

        [Tooltip("Players this close to the blast centre (m) take a full direct hit")]
        public float directHitRadius = 1.0f;

        [Tooltip("HP a full-health player is left with after a direct hit. Anyone already hurt dies.")]
        public float directHitHealthLeft = 1.0f;

        [Tooltip("Damage at the outer edge of splashRadius")]
        public float minDamage = 25.0f;
        [Tooltip("Damage to a buggy within directHitRadius of the blast centre. The crew is not hurt, only the buggy")]
        public float vehicleDirectDamage = 200.0f;
        [Tooltip("Damage to a buggy at the outer edge of splashRadius")]
        public float vehicleEdgeDamage = 50.0f;
        public float selfDamageMultiplier = 0.5f;
        public float explosionImpulse = 550.0f;
        public LayerMask damageLayers = ~0;

        [Header("Interaction")]
        [Tooltip("Horizontal radius from C_MortarMount center to show [E] MAN MORTAR")]
        public float interactRadius = 2.6f;

        [Tooltip("Max vertical distance difference from mount center to interact")]
        public float maxInteractHeightDiff = 2.5f;

        [Tooltip("Distance at which the operator is automatically ejected if pushed off")]
        public float maxOperateDistance = 3.4f;

        [Tooltip("Extra server-side validation tolerance for mount RPC")]
        public float serverRangeTolerance = 0.85f;

        [Header("Aiming & Tactical Camera")]
        public float aimMoveSpeed = 14.0f;
        public float mouseAimSensitivity = 0.08f;
        public float overheadCameraHeight = 28.0f;
        public float overheadCameraBackOffset = 10.0f;

        [Header("Visual Colors")]
        public Color baseColor = new Color(0.26f, 0.28f, 0.31f, 1f);
        public Color barrelColor = new Color(0.18f, 0.20f, 0.23f, 1f);
        public Color rangeRingColor = new Color(1.0f, 0.85f, 0.25f, 0.55f);
        public Color aimReadyColor = new Color(0.25f, 0.95f, 0.45f, 0.9f);
        public Color aimReloadColor = new Color(1.0f, 0.65f, 0.15f, 0.85f);
        public Color warningColor = new Color(0.95f, 0.20f, 0.15f, 0.95f);
        public Color shellColor = new Color(0.15f, 0.15f, 0.18f, 1f);
    }
}
