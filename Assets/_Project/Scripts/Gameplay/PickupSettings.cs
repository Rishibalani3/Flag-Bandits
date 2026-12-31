using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Tunable settings for map weapon/grenade pickups.
    /// </summary>
    [CreateAssetMenu(fileName = "PickupSettings", menuName = "Flag Bandits/Pickup Settings")]
    public class PickupSettings : ScriptableObject
    {
        [Header("Timing & Interaction")]
        [Tooltip("Seconds after collection before the pickup respawns")]
        public float respawnSeconds = 20f;

        [Tooltip("Horizontal pickup radius around the pad center")]
        public float pickupRadius = 1.35f;

        [Tooltip("Maximum vertical difference allowed between player and pad")]
        public float maxInteractionHeightDiff = 2.2f;

        [Tooltip("Extra distance tolerance for Master Client RPC validation")]
        public float serverRangeTolerance = 1.8f;

        [Header("Dropped Weapons")]
        [Tooltip("A dead player's rifle or shotgun stays on the ground with the ammo that was left")]
        public bool dropWeaponOnDeath = true;

        [Tooltip("Seconds until a dropped weapon disappears")]
        public float droppedLifetimeSeconds = 15f;

        [Tooltip("It blinks during its last seconds")]
        public float droppedBlinkSeconds = 3f;

        [Tooltip("When there are more, the oldest one disappears")]
        public int maxDroppedWeapons = 10;

        [Tooltip("Height above the ground where a dropped weapon hovers")]
        public float droppedHoverHeight = 0.5f;

        [Header("Visuals")]
        [Tooltip("Height above the pad center where the floating pickup model hovers")]
        public float hoverHeight = 1.0f;

        [Tooltip("Vertical bobbing amplitude in meters")]
        public float bobAmplitude = 0.14f;

        [Tooltip("Vertical bobbing speed in radians/sec")]
        public float bobSpeed = 2.6f;

        [Tooltip("Rotation speed around Y in degrees/sec")]
        public float rotateSpeed = 75f;

        [Header("Pad Accent Colors")]
        public Color rifleColor = new Color(0.20f, 0.72f, 1.00f);
        public Color shotgunColor = new Color(1.00f, 0.55f, 0.15f);
        public Color grenadesColor = new Color(0.45f, 0.85f, 0.30f);
        public Color cooldownColor = new Color(0.32f, 0.34f, 0.38f);
    }
}
