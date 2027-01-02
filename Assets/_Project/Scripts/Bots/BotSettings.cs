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

        [Tooltip("A bot that is one too many may finish its fight for this long before it has to leave. A bot with the flag always stays")]
        public float leaveMaxWaitSeconds = 8f;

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

        [Tooltip("Seconds away from any walkable ground before the bot is put back at its base")]
        public float lostSeconds = 2f;

        [Header("Goals")]
        [Tooltip("Seconds between goal decisions")]
        public float thinkInterval = 0.25f;

        [Tooltip("Distance (m) an escorting bot keeps from its flag carrier")]
        public float escortDistance = 3.5f;

        [Header("Teamwork")]
        [Tooltip("Team size (humans included) from which bots group up, guard their flag carrier, and aim worse at moving ones. 3 = 1v1 and 2v2 are not affected")]
        public int teamworkMinTeamSize = 3;

        [Tooltip("Attackers wait for each other until this many are together (or all of them, if the team has fewer). 1 = never wait")]
        public int attackGroupSize = 3;

        [Tooltip("Attackers wait at this distance (m) from the enemy flag. The bases are about 67 m apart")]
        public float rallyDistance = 42f;

        [Tooltip("On long maps attackers wait this close (m) to their own flag instead. Only counts where that is farther from the enemy flag than rallyDistance plus rallySlack, so not on Ruined Town")]
        public float rallyFromHome = 25f;

        [Tooltip("Attackers up to this much farther (m) from the enemy flag already count as arrived")]
        public float rallySlack = 6f;

        [Tooltip("Max seconds an attacker waits before going in anyway")]
        public float rallyMaxSeconds = 8f;

        [Tooltip("Escorts only leave the carrier's side to fight enemies this close (m) to the carrier")]
        public float escortFightRadius = 12f;

        [Tooltip("Max distance (m) from the carrier while an escort circles an enemy")]
        public float escortLeash = 6f;

        [Tooltip("Extra aim error in degrees when shooting at a flag carrier who is on the move")]
        public float movingCarrierAimError = 4f;

        [Tooltip("Minimum speed (m/s) for a carrier to count as on the move")]
        public float movingCarrierMinSpeed = 2f;

        [Header("Roles: Defenders")]
        [Tooltip("Share of each team (humans included) that bots defend with, rounded down. 0.4 = none in 1v1/2v2, one in 3v3/4v4, two in 5v5")]
        [Range(0f, 1f)]
        public float defenderShare = 0.4f;

        [Tooltip("Defenders run at any enemy this close (m) to their flag's base")]
        public float guardAlertRadius = 14f;

        [Tooltip("Defenders wander within this radius (m) of their post")]
        public float guardRadius = 5f;

        [Tooltip("How far (m) the post is from the flag, towards the enemy base")]
        public float guardForwardDistance = 4f;

        [Tooltip("Seconds between guard positions")]
        public float guardMoveMinSeconds = 2f;
        public float guardMoveMaxSeconds = 5f;

        [Tooltip("Standing defenders look around within this arc (degrees) facing the enemy base")]
        public float guardWatchArcDegrees = 120f;

        [Header("Weapon Pickups")]
        [Tooltip("Extra walking distance (m) an attacker accepts to grab a rifle or shotgun")]
        public float attackerMaxDetour = 18f;

        [Tooltip("Extra walking distance (m), there and back, a defender accepts to grab a gun")]
        public float defenderMaxDetour = 60f;

        [Tooltip("Bots look for a new gun at or below this share of the gun's pickup ammo")]
        [Range(0f, 1f)]
        public float lowAmmoFraction = 0.2f;

        [Tooltip("Seconds between searches for a pickup")]
        public float pickupSearchInterval = 1f;

        [Header("Buggies: Riding as Gunner")]
        [Tooltip("Attackers look for a buggy with a human teammate at the wheel within this distance (m)")]
        public float rideSearchRadius = 12f;

        [Tooltip("They only get in while it is slower than this (m/s)")]
        public float rideBoardSpeed = 3f;

        [Tooltip("This close (m) to the flag they want, or to their own base with the flag, they get out")]
        public float rideLeaveDistance = 14f;

        [Tooltip("They only get out while it is slower than this (m/s)")]
        public float rideLeaveSpeed = 6f;

        [Tooltip("Seconds without a driver before they get out")]
        public float rideDriverlessSeconds = 2f;

        [Tooltip("Slower than this (m/s) counts as standing still")]
        public float rideStandingSpeed = 1f;

        [Tooltip("Seconds of standing still before they get out")]
        public float rideStandingSeconds = 10f;

        [Tooltip("Seconds after getting out before they want a ride again. A bot that got out to fetch the flag may return with it at once")]
        public float rideAgainSeconds = 10f;

        [Tooltip("Max distance (m) at which a bot gunner can see and shoot an enemy")]
        public float gunnerSightRange = 45f;

        [Tooltip("How fast a bot swings the mounted gun around (degrees per second)")]
        public float gunnerTurnSpeed = 200f;

        [Tooltip("The gun fires once it points this close to the target (degrees)")]
        public float gunnerOnTargetDegrees = 4f;

        [Header("Buggies: Stepping Aside")]
        [Tooltip("Bots notice an enemy buggy that would hit them within this many seconds")]
        public float dodgeLookAheadSeconds = 1f;

        [Tooltip("Seconds until they start to move. Varies by 30%")]
        public float dodgeReactionSeconds = 0.35f;

        [Tooltip("Free space (m) they want between themselves and the buggy")]
        public float dodgeMargin = 0.8f;

        [Tooltip("They step to the other side if there is less walkable ground than this (m)")]
        public float dodgeRoom = 2.5f;

        [Tooltip("Buggies further above or below them than this (m) are ignored")]
        public float dodgeMaxHeight = 3f;

        [Header("New Player Help")]
        [Tooltip("Bots are easier for this many of a player's first matches, only while they are the only human. 0 = off")]
        public int easierFirstMatches = 2;

        [Tooltip("Reaction time and aim error are multiplied by this in those matches")]
        public float easierMultiplier = 1.8f;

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

        [Tooltip("Flag carriers are targeted as if they were this much closer (m). Only below teamworkMinTeamSize; in bigger teams escorts can draw fire")]
        public float carrierPriorityBonus = 12f;

        [Header("Combat: Aim (difficulty)")]
        [Tooltip("Seconds between spotting an enemy and the first shot")]
        public float reactionSeconds = 0.45f;

        [Tooltip("Share of each gun's maximum fire rate that bots use (0.5 = 2.5 pistol shots per second)")]
        [Range(0.05f, 1f)]
        public float fireRateFraction = 0.5f;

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

        [Tooltip("Distance (m) bots try to keep while circling with a shotgun")]
        public float shotgunFightDistance = 4f;

        [Tooltip("Beyond this range (m) bots use the pistol instead of the shotgun")]
        public float shotgunMaxDistance = 12f;

        [Tooltip("How far around the enemy (degrees) each strafe move aims")]
        public float strafeArcDegrees = 35f;

        public float strafeSwitchMinSeconds = 0.7f;
        public float strafeSwitchMaxSeconds = 1.6f;

        [Tooltip("This close (m) to its objective, a bot ignores strafing and goes for it")]
        public float objectiveFocusDistance = 5f;
    }
}
