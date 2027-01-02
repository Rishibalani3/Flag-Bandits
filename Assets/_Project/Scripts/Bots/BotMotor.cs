using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using FlagBandits.Gameplay;

namespace FlagBandits.Bots
{
    /// <summary>
    /// Moves a bot along the NavMesh. The NavMeshAgent only plans and steers; the transform is
    /// written from Tick() (inside FixedUpdateNetwork) so NetworkTransform syncs it correctly.
    /// Runs only on the client that owns the bot (the Master Client).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(CharacterController))]
    public class BotMotor : MonoBehaviour
    {
        private const string LadderAreaName = "Ladder";
        private const float StuckMoveThreshold = 0.6f;
        private const float LadderFacingTolerance = 35f; // degrees
        private const int LadderClimbLeg = 1;

        private NavMeshAgent agent;
        private BotCombat combat;
        private BotSettings settings;
        private float bodyHeight = 1f; // transform origin height above the feet
        private int ladderArea = -1;

        private Vector3 lastGoal;
        private bool hasGoal;
        private float nextRepathTime;

        private Vector3 stuckCheckPosition;
        private float stuckTimer;

        private bool traversingLink;
        private bool linkIsLadder;
        private Vector3 linkFrom;
        private Vector3 linkTo;
        private float linkProgress;

        // Ladder route: walk to the ladder, climb, step off. One target point per leg.
        private readonly Vector3[] ladderRoute = new Vector3[3];
        private int ladderLeg;
        private Vector3 ladderFeet;
        private Vector3 ladderFacing;

        // Slower with a rifle or shotgun in hand, like players. Climbing is not.
        private float RunSpeed => settings.moveSpeed * combat.MoveSpeedFactor;

        public bool IsActive { get; private set; }
        public bool IsTraversingLink => traversingLink;
        public bool IsMoving => traversingLink || (IsActive && agent.velocity.sqrMagnitude > 0.25f);
        public Vector3 FeetPosition => transform.position + Vector3.down * bodyHeight;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            combat = GetComponent<BotCombat>();
            agent.enabled = false;

            var body = GetComponent<CharacterController>();
            bodyHeight = body.height * 0.5f - body.center.y;
            ladderArea = NavMesh.GetAreaFromName(LadderAreaName);
        }

        /// <summary>Starts NavMesh control from the current position. Returns false if no NavMesh is nearby.</summary>
        public bool Activate(BotSettings botSettings)
        {
            settings = botSettings;
            if (IsActive) return true;

            if (!NavMesh.SamplePosition(FeetPosition, out NavMeshHit hit, settings.navSampleRadius, NavMesh.AllAreas))
            {
                return false;
            }

            Vector3 bodyPosition = transform.position;
            agent.updatePosition = false;
            agent.updateRotation = false;
            agent.autoTraverseOffMeshLink = false;
            agent.acceleration = settings.acceleration;
            agent.enabled = true;
            agent.Warp(hit.position);
            transform.position = bodyPosition; // Warp also moves the transform, down to foot level

            IsActive = agent.isOnNavMesh;
            ResetNavigationState();
            return IsActive;
        }

        public void Deactivate()
        {
            if (!IsActive) return;
            IsActive = false;
            traversingLink = false;
            hasGoal = false;
            agent.enabled = false;
        }

        public void Stop()
        {
            hasGoal = false;
            if (IsActive && !traversingLink && agent.isOnNavMesh)
            {
                agent.ResetPath();
                agent.velocity = Vector3.zero;
            }
        }

        public void SetGoal(Vector3 goal)
        {
            if (!IsActive || traversingLink || !agent.isOnNavMesh) return;
            if (Time.time < nextRepathTime || agent.pathPending) return;

            bool goalMoved = !hasGoal || (goal - lastGoal).sqrMagnitude > settings.repathDistance * settings.repathDistance;
            if (!goalMoved && agent.hasPath) return;
            if (!NavMesh.SamplePosition(goal, out NavMeshHit hit, settings.navSampleRadius, NavMesh.AllAreas)) return;

            lastGoal = goal;
            hasGoal = agent.SetDestination(hit.position);
            nextRepathTime = Time.time + settings.repathInterval;
        }

        /// <summary>True if there is walkable ground in this flat direction to step aside.</summary>
        public bool HasRoom(Vector3 direction)
        {
            return IsActive && agent.isOnNavMesh && !agent.Raycast(agent.nextPosition + direction * settings.dodgeRoom, out _);
        }

        /// <summary>
        /// Advances movement by one network tick. Faces faceDirection if given, else the way it runs.
        /// sidestep (flat, length 1) moves the bot that way for this tick instead of along its path.
        /// </summary>
        public void Tick(float deltaTime, bool isCarryingFlag, Vector3? faceDirection = null, Vector3? sidestep = null)
        {
            if (!IsActive) return;

            float multiplier = isCarryingFlag ? settings.carrierSpeedMultiplier : 1f;
            agent.speed = RunSpeed * multiplier;

            if (!traversingLink && agent.isOnOffMeshLink)
            {
                if (IsWaitingForTrain())
                {
                    WaitAtLink(deltaTime, faceDirection);
                    return;
                }
                BeginLink();
            }

            if (traversingLink)
            {
                TickLink(deltaTime, multiplier);
                return;
            }

            if (sidestep.HasValue)
            {
                agent.velocity = Vector3.zero;
                agent.Move(sidestep.Value * (agent.speed * deltaTime));
            }

            PlaceFeetAt(agent.nextPosition);
            TurnTowards(faceDirection ?? sidestep ?? agent.velocity, deltaTime);
            CheckStuck(deltaTime);
        }

        private bool IsWaitingForTrain()
        {
            return agent.currentOffMeshLinkData.owner is NavMeshLink link
                && link.TryGetComponent(out TrainCrossingLink crossing)
                && crossing.IsClosed;
        }

        private void WaitAtLink(float deltaTime, Vector3? faceDirection)
        {
            PlaceFeetAt(agent.nextPosition);
            if (faceDirection.HasValue) TurnTowards(faceDirection.Value, deltaTime);
            stuckCheckPosition = transform.position;
            stuckTimer = 0f;
        }

        private void BeginLink()
        {
            OffMeshLinkData data = agent.currentOffMeshLinkData;
            linkFrom = FeetPosition;

            // Two-way links can be entered from either side: the far end is the destination.
            linkTo = (data.startPos - linkFrom).sqrMagnitude > (data.endPos - linkFrom).sqrMagnitude
                ? data.startPos
                : data.endPos;

            var link = data.owner as NavMeshLink;
            linkIsLadder = link != null && link.area == ladderArea;
            linkProgress = 0f;
            traversingLink = true;
            if (linkIsLadder) PlanLadder();
        }

        // Uses the same line as players: centered on the ladder and facing it, both up and down.
        private void PlanLadder()
        {
            bool goingUp = linkTo.y > linkFrom.y;
            Vector3 bottom = goingUp ? linkFrom : linkTo;
            Vector3 top = goingUp ? linkTo : linkFrom;

            Vector3 rail = bottom;
            ladderFacing = new Vector3(top.x - bottom.x, 0f, top.z - bottom.z).normalized;
            LadderZone ladder = FindNearestLadder(bottom);
            if (ladder != null)
            {
                rail = ladder.transform.position;
                ladderFacing = ladder.ClimbDirection;
            }

            ladderRoute[0] = new Vector3(rail.x, linkFrom.y, rail.z);
            ladderRoute[LadderClimbLeg] = new Vector3(rail.x, linkTo.y, rail.z);
            ladderRoute[2] = linkTo;
            ladderLeg = 0;
            ladderFeet = linkFrom;
        }

        private static LadderZone FindNearestLadder(Vector3 bottom)
        {
            LadderZone nearest = null;
            float best = float.MaxValue;
            foreach (var ladder in FindObjectsByType<LadderZone>(FindObjectsSortMode.None))
            {
                Vector3 offset = ladder.transform.position - bottom;
                offset.y = 0f;
                if (offset.sqrMagnitude >= best) continue;
                best = offset.sqrMagnitude;
                nearest = ladder;
            }
            return nearest;
        }

        private void TickLink(float deltaTime, float speedMultiplier)
        {
            bool finished;
            if (linkIsLadder)
            {
                finished = TickLadder(deltaTime, speedMultiplier);
            }
            else
            {
                Vector3 flat = new Vector3(linkTo.x - linkFrom.x, 0f, linkTo.z - linkFrom.z);
                finished = TickDrop(flat, linkTo.y - linkFrom.y, deltaTime, speedMultiplier);
                TurnTowards(flat, deltaTime);
            }

            if (!finished) return;

            PlaceFeetAt(linkTo);
            agent.CompleteOffMeshLink();
            ResetNavigationState();
        }

        private bool TickLadder(float deltaTime, float speedMultiplier)
        {
            // Turn to the ladder before getting on it.
            TurnTowards(ladderFacing, deltaTime);
            bool isFacingLadder = Vector3.Angle(transform.forward, ladderFacing) <= LadderFacingTolerance;
            if (ladderLeg == 0 && !isFacingLadder)
            {
                PlaceFeetAt(ladderFeet);
                return false;
            }

            float speed = ladderLeg == LadderClimbLeg ? settings.climbSpeed : RunSpeed;
            ladderFeet = Vector3.MoveTowards(ladderFeet, ladderRoute[ladderLeg], speed * speedMultiplier * deltaTime);
            PlaceFeetAt(ladderFeet);

            if (ladderFeet == ladderRoute[ladderLeg]) ladderLeg++;
            return ladderLeg >= ladderRoute.Length;
        }

        private bool TickDrop(Vector3 flat, float rise, float deltaTime, float speedMultiplier)
        {
            float fallTime = Mathf.Sqrt(2f * Mathf.Abs(rise) / Mathf.Max(0.1f, settings.dropGravity));
            float runTime = flat.magnitude / Mathf.Max(0.1f, RunSpeed * speedMultiplier);
            float duration = Mathf.Max(0.1f, fallTime, runTime);

            linkProgress += deltaTime;
            float t = Mathf.Clamp01(linkProgress / duration);
            PlaceFeetAt(linkFrom + flat * t + Vector3.up * (rise * t * t));
            return t >= 1f;
        }

        private void CheckStuck(float deltaTime)
        {
            bool shouldBeMoving = agent.hasPath && !agent.pathPending && agent.remainingDistance > 1.5f;
            if (!shouldBeMoving || (transform.position - stuckCheckPosition).sqrMagnitude > StuckMoveThreshold * StuckMoveThreshold)
            {
                stuckCheckPosition = transform.position;
                stuckTimer = 0f;
                return;
            }

            stuckTimer += deltaTime;
            if (stuckTimer < settings.stuckSeconds) return;

            stuckTimer = 0f;
            hasGoal = false;
            agent.ResetPath();
        }

        private void ResetNavigationState()
        {
            traversingLink = false;
            hasGoal = false;
            nextRepathTime = 0f;
            stuckTimer = 0f;
            stuckCheckPosition = transform.position;
        }

        private void PlaceFeetAt(Vector3 feet)
        {
            transform.position = feet + Vector3.up * bodyHeight;
        }

        private void TurnTowards(Vector3 direction, float deltaTime)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.04f) return;
            Quaternion target = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, settings.turnSpeed * deltaTime);
        }
    }
}
