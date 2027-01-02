using UnityEngine;

namespace FlagBandits.Vehicles
{
    /// <summary>Tunable values of the buggy (MAP_DESERT_RALLY.md sections 2.2 and 9.1).</summary>
    [CreateAssetMenu(fileName = "VehicleSettings", menuName = "Flag Bandits/Vehicle Settings")]
    public class VehicleSettings : ScriptableObject
    {
        [Header("Body (m)")]
        public float width = 2.2f;
        public float height = 1.5f;
        public float length = 3.4f;

        [Header("Driving")]
        public float maxSpeed = 18f;
        [Tooltip("Top speed is multiplied by this while the flag is aboard")]
        public float flagSpeedMultiplier = 0.75f;
        public float acceleration = 12f;
        public float brake = 24f;
        [Tooltip("Slowing down without pressing anything")]
        public float coastDrag = 6f;
        public float reverseSpeed = 7f;
        [Tooltip("Degrees per second")]
        public float turnRate = 110f;
        [Tooltip("Below this speed (m/s) the buggy turns slower, down to 0 when it stands still")]
        public float fullTurnSpeed = 5f;
        public float gravity = -20f;
        [Tooltip("Higher edges than this stop the buggy")]
        public float maxStep = 0.5f;
        [Tooltip("Steeper ground than this counts as a wall (degrees)")]
        public float maxSlope = 30f;

        [Header("Boost pads")]
        public float boostSpeed = 26f;
        [Tooltip("Boost speed while the flag is aboard")]
        public float flagBoostSpeed = 22f;
        public float boostSeconds = 1.2f;

        [Header("Roadkill")]
        [Tooltip("Slower than this (m/s) the buggy hurts nobody")]
        public float roadkillMinSpeed = 9f;
        public float roadkillDamage = 160f;
        [Tooltip("Players whose feet are higher than this above the ground are jumped over")]
        public float roadkillHeight = 1.5f;

        [Header("Health")]
        public float maxHealth = 400f;
        [Tooltip("Damage multiplier for guns and grenades of players on foot")]
        public float smallArmsMultiplier = 0.5f;
        [Tooltip("Share of a shot's damage the driver takes. The gunner takes all of it")]
        public float driverDamageMultiplier = 0.5f;
        [Tooltip("Seconds until a destroyed buggy is back in its bay")]
        public float respawnSeconds = 20f;
        [Tooltip("Seconds until an empty buggy left somewhere returns to its bay")]
        public float abandonedReturnSeconds = 25f;

        [Header("Seats")]
        [Tooltip("How close to the body a player must stand to get in")]
        public float enterRadius = 2.5f;
        [Tooltip("How far beside the center a player gets out")]
        public float exitOffset = 1.8f;
        [Tooltip("Where the center of the driver's body sits")]
        public Vector3 driverSeat = new Vector3(0f, 1f, 0.45f);
        [Tooltip("Where the center of the gunner's body sits")]
        public Vector3 gunnerSeat = new Vector3(0f, 1.4f, -0.9f);

        [Header("Rooms")]
        [Tooltip("Team size from which each team gets its third buggy")]
        public int thirdBuggyMinTeamSize = 8;

        [Header("Camera")]
        [Tooltip("Added to the normal camera distance while riding")]
        public float extraCameraDistance = 3f;
        [Tooltip("Seconds the camera takes to swing to the front after getting in")]
        public float faceFrontSeconds = 0.4f;
    }
}
