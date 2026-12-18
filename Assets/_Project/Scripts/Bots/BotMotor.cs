using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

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

        private NavMeshAgent agent;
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

        public bool IsActive { get; private set; }
        public bool IsTraversingLink => traversingLink;
        public Vector3 FeetPosition => transform.position + Vector3.down * bodyHeight;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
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

        /// <summary>Advances movement by one network tick. Faces faceDirection if given, else the way it runs.</summary>
        public void Tick(float deltaTime, bool isCarryingFlag, Vector3? faceDirection = null)
        {
            if (!IsActive) return;

            float multiplier = isCarryingFlag ? settings.carrierSpeedMultiplier : 1f;
            agent.speed = settings.moveSpeed * multiplier;

            if (!traversingLink && agent.isOnOffMeshLink)
            {
                BeginLink();
            }

            if (traversingLink)
            {
                TickLink(deltaTime, multiplier);
                return;
            }

            PlaceFeetAt(agent.nextPosition);
            TurnTowards(faceDirection ?? agent.velocity, deltaTime);
            CheckStuck(deltaTime);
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
        }

        private void TickLink(float deltaTime, float speedMultiplier)
        {
            Vector3 flat = new Vector3(linkTo.x - linkFrom.x, 0f, linkTo.z - linkFrom.z);
            float rise = linkTo.y - linkFrom.y;
            bool finished = linkIsLadder
                ? TickLadder(flat, rise, settings.climbSpeed * speedMultiplier * deltaTime)
                : TickDrop(flat, rise, deltaTime, speedMultiplier);

            // Face the wall on ladders (both ways), and the landing spot on drops.
            TurnTowards(linkIsLadder && rise < 0f ? -flat : flat, deltaTime);

            if (!finished) return;

            PlaceFeetAt(linkTo);
            agent.CompleteOffMeshLink();
            ResetNavigationState();
        }

        private bool TickLadder(Vector3 flat, float rise, float step)
        {
            float flatLength = flat.magnitude;
            float climbLength = Mathf.Abs(rise);
            linkProgress += step;

            // Up: climb, then step onto the roof. Down: step off the roof, then climb down.
            float climbed = rise > 0f ? linkProgress : linkProgress - flatLength;
            float stepped = rise > 0f ? linkProgress - climbLength : linkProgress;

            float climbT = climbLength > 0.01f ? Mathf.Clamp01(climbed / climbLength) : 1f;
            float flatT = flatLength > 0.01f ? Mathf.Clamp01(stepped / flatLength) : 1f;
            PlaceFeetAt(linkFrom + flat * flatT + Vector3.up * (rise * climbT));

            return linkProgress >= flatLength + climbLength;
        }

        private bool TickDrop(Vector3 flat, float rise, float deltaTime, float speedMultiplier)
        {
            float fallTime = Mathf.Sqrt(2f * Mathf.Abs(rise) / Mathf.Max(0.1f, settings.dropGravity));
            float runTime = flat.magnitude / Mathf.Max(0.1f, settings.moveSpeed * speedMultiplier);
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
