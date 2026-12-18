using UnityEngine;

namespace FlagBandits.Bots
{
    /// <summary>
    /// Tunable bot values: team fill rules, movement, goal selection, and combat.
    /// Lives at Assets/_Project/Settings/BotSettings.asset.
    /// </summary>
    [CreateAssetMenu(fileName = "BotSettings", menuName = "Flag Bandits/Bot Settings")]
    public class BotSettings : ScriptableObject
    {
        [Header("Team Fill")]
        [Tooltip("Bots even out both teams, and fill each team to at least this many players")]
        public int minPlayersPerTeam = 1;

        [Tooltip("Spawn bots when the map scene is played directly, without going through the Lobby")]
        public bool spawnWithoutLobby = true;

        [Tooltip("Seconds between team balance checks (one bot is added or removed per check)")]
        public float balanceInterval = 0.3f;

        [Tooltip("Max seconds to wait for connected humans to finish loading before filling with bots")]
        public float humanLoadGraceSeconds = 10f;

        [Tooltip("Seconds a client waits after becoming host before adding or removing bots")]
        public float hostTakeoverDelay = 1f;

        [Header("Movement")]
        [Tooltip("Run speed in m/s (human walk = 6, sprint = 9)")]
        public float moveSpeed = 6.5f;

        [Tooltip("Speed multiplier while carrying the flag (matches human carriers)")]
        public float carrierSpeedMultiplier = 0.75f;

        [Tooltip("Ladder climb speed in m/s")]
        public float climbSpeed = 3.5f;

        [Tooltip("Gravity used when dropping off ledges in m/s^2")]
        public float dropGravity = 20f;

        [Tooltip("How quickly the bot reaches full speed in m/s^2")]
        public float acceleration = 30f;

        [Tooltip("How quickly the bot turns to face its movement direction")]
        public float turnSpeed = 10f;

        [Header("Navigation")]
        [Tooltip("Minimum seconds between path recalculations")]
        public float repathInterval = 0.35f;

        [Tooltip("The goal must move this far (m) before the path is recalculated")]
        public float repathDistance = 0.75f;

        [Tooltip("Search radius (m) for the closest walkable point to a goal")]
        public float navSampleRadius = 4f;

        [Tooltip("Seconds without progress before the bot drops its path and plans again")]
        public float stuckSeconds = 2.5f;

        [Header("Goals")]
        [Tooltip("Seconds between goal decisions")]
        public float thinkInterval = 0.25f;

        [Tooltip("Distance (m) an escorting bot keeps from its flag carrier")]
        public float escortDistance = 3.5f;

        [Header("Combat: Spotting Enemies")]
        [Tooltip("Max distance (m) at which a bot can see and shoot an enemy")]
        public float sightRange = 32f;

        [Tooltip("Total vision cone in degrees")]
        public float fieldOfView = 150f;

        [Tooltip("Enemies this close (m) are noticed even from behind")]
        public float hearingRange = 7f;

        [Tooltip("Seconds between looks for enemies")]
        public float scanInterval = 0.2f;

        [Tooltip("Seconds a bot keeps aiming at an enemy it can no longer see")]
        public float targetMemorySeconds = 0.8f;

        [Tooltip("Flag carriers are targeted as if they were this much closer (m)")]
        public float carrierPriorityBonus = 12f;

        [Header("Combat: Aim (difficulty)")]
        [Tooltip("Seconds between spotting an enemy and the first shot")]
        public float reactionSeconds = 0.45f;

        [Tooltip("Bot fire rate (the pistol allows up to 5 per second)")]
        public float shotsPerSecond = 2.5f;

        [Tooltip("How quickly aim follows a moving enemy. Lower = easier to dodge")]
        public float aimTrackingSpeed = 12f;

        [Tooltip("Aim error in degrees on the first shot")]
        public float aimErrorStart = 6f;

        [Tooltip("Aim error in degrees once settled")]
        public float aimErrorSettled = 3f;

        [Tooltip("Seconds of tracking needed to settle aim")]
        public float aimSettleSeconds = 1.5f;

        [Header("Combat: Movement")]
        [Tooltip("Within this range (m) bots circle their enemy instead of running past")]
        public float strafeRange = 10f;

        [Tooltip("Distance (m) bots try to keep while circling")]
        public float preferredFightDistance = 7f;

        [Tooltip("How far around the enemy (degrees) each strafe move aims")]
        public float strafeArcDegrees = 35f;

        public float strafeSwitchMinSeconds = 0.7f;
        public float strafeSwitchMaxSeconds = 1.6f;

        [Tooltip("This close (m) to its objective, a bot ignores strafing and goes for it")]
        public float objectiveFocusDistance = 16f;
    }
}
