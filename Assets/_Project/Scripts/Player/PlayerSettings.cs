using UnityEngine;

namespace FlagBandits.Player
{
    [CreateAssetMenu(fileName = "PlayerSettings", menuName = "Flag Bandits/Player Settings")]
    public class PlayerSettings : ScriptableObject
    {
        [Header("Movement")]
        [Tooltip("Base walking speed in m/s")]
        public float walkSpeed = 6f;

        [Tooltip("Sprint speed in m/s")]
        public float sprintSpeed = 9f;

        [Tooltip("Flag carrier speed penalty multiplier")]
        public float flagCarrierSpeedMultiplier = 0.75f;

        [Tooltip("Vertical ladder climb speed in m/s (multiplied by flagCarrierSpeedMultiplier when carrying a flag)")]
        public float ladderClimbSpeed = 3.5f;

        [Header("Jump & Gravity")]
        [Tooltip("Jump apex height in meters")]
        public float jumpHeight = 1.8f;

        [Tooltip("Gravity acceleration (negative value)")]
        public float gravity = -20f;

        [Tooltip("Small downward force applied when grounded to stick to ground")]
        public float groundedGravity = -2f;

        [Tooltip("Jump input buffer window before landing (seconds)")]
        public float jumpBufferTime = 0.12f;

        [Tooltip("Coyote time after walking off a ledge (seconds)")]
        public float coyoteTime = 0.10f;

        [Header("Rotation")]
        [Tooltip("How quickly the character turns to face aim/move direction")]
        public float rotationSpeed = 15f;

        [Header("Camera & Mouse Look")]
        [Tooltip("Mouse look sensitivity multiplier")]
        public float mouseSensitivity = 2.0f;

        [Tooltip("Invert vertical look axis")]
        public bool invertY = false;

        [Tooltip("Minimum vertical look angle (looking up)")]
        public float minPitch = -35f;

        [Tooltip("Maximum vertical look angle (looking down)")]
        public float maxPitch = 65f;

        [Tooltip("Camera distance from target")]
        public float cameraDistance = 5.0f;

        [Tooltip("Camera pivot height above player")]
        public float cameraPivotHeight = 1.6f;

        [Tooltip("Side shoulder offset (X = right/left, Y = up/down)")]
        public Vector2 cameraShoulderOffset = new Vector2(0.35f, 0f);

        [Tooltip("Obstacle layers that occlude the camera view")]
        public LayerMask cameraCollisionLayers = ~0;

        [Header("Camera Collision")]
        [Tooltip("Height above the player's center where the collision check starts. Must stay inside the body capsule")]
        public float cameraHeadHeight = 0.5f;

        [Tooltip("Minimum clearance (m) kept between the camera and walls. Raised automatically if the near plane needs more")]
        [Min(0.05f)] public float cameraCollisionRadius = 0.2f;

        [Tooltip("How quickly the camera eases back out after an obstacle clears (higher = faster). Pulling in is instant")]
        [Min(0.1f)] public float cameraReturnSpeed = 6f;

        [Tooltip("Near clip distance (m) applied at runtime when lower than the camera's own. 0 = leave the camera as is")]
        [Min(0f)] public float cameraNearClip = 0.1f;

        [Tooltip("The local character is hidden when the camera is closer than this (m) to the body's center line")]
        [Min(0f)] public float cameraHideBodyDistance = 0.95f;

        [Tooltip("Extra distance (m) before the character is shown again, to avoid flicker")]
        [Min(0f)] public float cameraHideBodyHysteresis = 0.15f;

        [Header("Sprint You Can See")]
        [Tooltip("Zoom-out and dust only show when the body really moves faster than this (m/s)")]
        [Min(0f)] public float sprintMinSpeed = 7f;

        [Tooltip("Degrees added to the camera's field of view while sprinting")]
        [Range(0f, 25f)] public float sprintFovBoost = 8f;

        [Tooltip("Seconds until the zoom-out is complete")]
        [Min(0.01f)] public float sprintFovInSeconds = 0.2f;

        [Tooltip("Seconds until the view is normal again")]
        [Min(0.01f)] public float sprintFovOutSeconds = 0.25f;

        [Tooltip("Seconds between two dust puffs of one player")]
        [Min(0.05f)] public float sprintDustInterval = 0.3f;

        [Tooltip("Players farther from the camera than this (m) leave no dust")]
        [Min(0f)] public float sprintDustRange = 25f;

        [Tooltip("Dust pieces alive at once, for all players together")]
        [Min(0)] public int sprintDustMaxPieces = 24;

        [Min(1)] public int sprintDustPiecesPerPuff = 3;

        [Tooltip("Size of one piece (m)")]
        [Min(0.01f)] public float sprintDustSize = 0.28f;

        [Tooltip("Seconds until a piece is gone")]
        [Min(0.05f)] public float sprintDustSeconds = 0.45f;

        public Color sprintDustColor = new Color(0.86f, 0.78f, 0.64f);

        [Tooltip("No dust when empty")]
        public Material sprintDustMaterial;

        [Header("Mobile")]
        [Tooltip("Touch stick and aim assist values. Code defaults are used when empty")]
        public MobileControlsSettings mobileControls;

        [Header("Jetpack")]
        [Tooltip("Only used on maps whose MapRules turn the jetpack on. Code defaults are used when empty")]
        public JetpackSettings jetpack;

        [Header("Fall & Boundaries")]
        [Tooltip("Y-level below which the player resets back to spawn")]
        public float fallResetY = -10f;
    }
}
