using UnityEngine;
using UnityEngine.InputSystem;
using FlagBandits.Combat;
using FlagBandits.Gameplay;
using FlagBandits.UI;

namespace FlagBandits.Player
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInput))]
    public class PlayerMovement : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private PlayerSettings settings;

        [Header("References")]
        [SerializeField] private Transform cameraTransform;

        // Covers frames without a network tick
        private const float SprintMemorySeconds = 0.1f;

        private CharacterController controller;
        private PlayerInput playerInput;
        private WeaponLoadout weaponLoadout;
        private InputAction moveAction;
        private InputAction jumpAction;
        private InputAction sprintAction;

        private Vector3 verticalVelocity;
        private bool isGrounded;
        private bool isCarryingFlag;
        private bool isOperatingMortar;
        private bool jumpRequested;
        private float jumpBufferTimer;
        private float coyoteTimer;
        private Vector2 lastInput;
        private bool touchSprint;
        private float lastSprintTime = float.NegativeInfinity;

        private PlayerJetpack jetpack; // null on maps without one
        private bool isJumpHeld;
        private bool isWaitingForJumpTop;
        private bool isThrustCutByCeiling;
        private bool hasPressedJumpSinceGround;
        private readonly TouchFlyInput touchFly = new TouchFlyInput();
        private readonly RingBoost ringBoost = new RingBoost();
        private Vector3 lastStepPosition;

        private LadderZone activeLadder;
        private float ladderDetachCooldown;
        private int ladderMask;
        private readonly Collider[] ladderOverlapBuffer = new Collider[8];
        private readonly LadderZone[] laddersInReach = new LadderZone[8];

        private Vector3 spawnPosition;
        private Quaternion spawnRotation;
        private bool hasExplicitSpawnPoint;

        public bool IsGrounded => isGrounded;
        public bool IsMoving { get; private set; }
        /// <summary>Sprint is on and the body really moves that fast, so not against a wall.</summary>
        public bool IsSprinting => Time.time - lastSprintTime < SprintMemorySeconds;
        public bool IsClimbingLadder => activeLadder != null;
        public bool IsOperatingMortar => isOperatingMortar;
        /// <summary>Set by VehicleRider while this player sits at a buggy's wheel.</summary>
        public bool IsDriving { get; set; }
        /// <summary>No shooting or throwing right now.</summary>
        public bool AreHandsBusy => IsClimbingLadder || IsOperatingMortar || IsDriving;
        /// <summary>Move input for driving: x = steer, y = throttle.</summary>
        public Vector2 ReadDriveInput() => ReadMoveInput();
        public void SetOperatingMortar(bool operating)
        {
            isOperatingMortar = operating;
            if (operating)
            {
                jumpRequested = false;
                IsMoving = false;
            }
        }
        public bool IsNetworked { get; set; } = false;
        public Vector3 Velocity => controller != null ? controller.velocity : Vector3.zero;
        public Vector3 SpawnPosition => spawnPosition;
        public Quaternion SpawnRotation => spawnRotation;
        public bool HasExplicitSpawnPoint => hasExplicitSpawnPoint;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            playerInput = GetComponent<PlayerInput>();
            weaponLoadout = GetComponent<WeaponLoadout>();
            ladderMask = LayerMask.GetMask("Ladder");

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            SetupInputActions();
        }

        private void OnEnable()
        {
            SetupInputActions();
        }

        private void OnDisable()
        {
            DetachFromLadder(0f);
            isOperatingMortar = false;
            isJumpHeld = false;
            if (jetpack != null) jetpack.StopThrust();
            FlagBandits.UI.HudEvents.ClearPrompt(GetInstanceID());
            moveAction?.Disable();
            jumpAction?.Disable();
            sprintAction?.Disable();
        }

        private void Start()
        {
            if (!hasExplicitSpawnPoint)
            {
                spawnPosition = transform.position;
                spawnRotation = transform.rotation;
            }

            AddJetpackIfMapHasOne();
        }

        private void AddJetpackIfMapHasOne()
        {
            MapRules rules = MapRulesSource.Current;
            if (rules == null || !rules.jetpackEnabled) return;

            JetpackSettings jetpackSettings = settings != null ? settings.jetpack : null;
            if (jetpackSettings == null) jetpackSettings = ScriptableObject.CreateInstance<JetpackSettings>();

            lastStepPosition = transform.position;
            jetpack = gameObject.AddComponent<PlayerJetpack>();
            jetpack.Setup(jetpackSettings);
            jetpack.SetCarryingFlag(isCarryingFlag);

            // Flames for every player, and the fuel display and hint for this one
            new GameObject("JetpackEffects", typeof(JetpackFuelUI), typeof(JetpackHintUI)).AddComponent<JetpackFlames>().Setup(jetpackSettings);
        }

        private void SetupInputActions()
        {
            if (playerInput == null) playerInput = GetComponent<PlayerInput>();
            if (playerInput != null && playerInput.actions != null)
            {
                var playerMap = playerInput.actions.FindActionMap("Player");
                if (playerMap != null && !playerMap.enabled)
                {
                    playerMap.Enable();
                }

                moveAction = playerInput.actions["Move"];
                jumpAction = playerInput.actions["Jump"];
                sprintAction = playerInput.actions["Sprint"];

                moveAction?.Enable();
                jumpAction?.Enable();
                sprintAction?.Enable();
            }
        }

        private void Update()
        {
            // Buffer jump input in Update so key taps are never missed between network ticks
            if ((jumpAction != null && jumpAction.WasPressedThisFrame())
                || (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                || FlagBandits.UI.MobileInputState.ConsumeJumpPressed())
            {
                jumpRequested = true;
            }

            isJumpHeld = !FlagBandits.UI.MobileInputState.IsEditingLayout
                && ((jumpAction != null && jumpAction.IsPressed())
                    || (Keyboard.current != null && Keyboard.current.spaceKey.isPressed));

            // In offline mode (no Fusion runner), drive movement from Unity's Update
            if (!IsNetworked)
            {
                ExecuteMovement(Time.deltaTime);
            }
        }

        public void ExecuteMovement(float deltaTime)
        {
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<PlayerSettings>();
            }

            if (controller == null)
            {
                controller = GetComponent<CharacterController>();
            }

            if (controller != null && !controller.enabled)
            {
                controller.enabled = true;
            }

            if (controller == null || !controller.enabled) return;

            // Between ticks Fusion draws the player at a smoothed, older position, and physics copies that
            // into the CharacterController. Fusion puts the transform back before the tick, but the
            // controller only follows after a sync. Without it, every step starts too far back.
            if (IsNetworked)
            {
                Physics.SyncTransforms();
            }

            if (ladderDetachCooldown > 0f)
            {
                ladderDetachCooldown = Mathf.Max(0f, ladderDetachCooldown - deltaTime);
            }

            CheckFallReset();

            if (isOperatingMortar)
            {
                FlagBandits.UI.HudEvents.ClearPrompt(GetInstanceID());
                jumpRequested = false;
                jumpBufferTimer = 0f;
                IsMoving = false;
                CheckGrounded();
                HandleJumpAndGravity(deltaTime);
                return;
            }

            if (activeLadder != null)
            {
                if (jetpack != null) jetpack.EndFlight();
                FlagBandits.UI.HudEvents.ReportPrompt(GetInstanceID(), "Climbing ladder", 5);
                HandleLadderClimb(deltaTime);
                return;
            }

            RideWhale(deltaTime);
            CheckGrounded();
            Vector3 moveDirection = HandleMovement(deltaTime);
            HandleJumpAndGravity(deltaTime);
            TryAttachToLadder(moveDirection);

            if (activeLadder != null)
            {
                FlagBandits.UI.HudEvents.ReportPrompt(GetInstanceID(), "Climbing ladder", 5);
            }
            else if (ladderDetachCooldown <= 0f && FindLaddersInReach(0.2f) > 0)
            {
                FlagBandits.UI.HudEvents.ReportPrompt(GetInstanceID(), "Climb ladder", 4);
            }
            else
            {
                FlagBandits.UI.HudEvents.ClearPrompt(GetInstanceID());
            }
        }

        // The back of a sky whale takes you along (MAP_SKY_ISLANDS.md 7.3).
        private void RideWhale(float deltaTime)
        {
            if (jetpack == null || !MapClock.TryGetTickTime(out float time)) return;
            Vector3 feet = transform.position + controller.center + Vector3.down * (controller.height * 0.5f);
            if (!SkyWhale.TryCarry(feet, time - deltaTime, time, out Vector3 step) || !isGrounded) return;
            // Pressed down a little, because a level move makes the controller report "in the air".
            controller.Move(step + Vector3.down * controller.skinWidth);
        }

        private void CheckFallReset()
        {
            MapRules rules = MapRulesSource.Current;
            if (rules != null && rules.fallKills && IsNetworked && TryGetComponent(out Network.NetworkHealth health))
            {
                if (transform.position.y < rules.killY) health.ApplyFallDeath(rules);
                return;
            }

            float resetThreshold = settings != null ? settings.fallResetY : -10f;
            if (transform.position.y < resetThreshold)
            {
                Debug.LogWarning($"[PlayerMovement] ResetToSpawn triggered! Y={transform.position.y} < {resetThreshold}");
                ResetToSpawn();
            }
        }

        public void ResetToSpawn(bool keepControllerDisabled = false)
        {
            DetachFromLadder(0f);

            if (controller != null)
            {
                controller.enabled = false;
            }

            transform.position = spawnPosition;
            transform.rotation = spawnRotation;
            verticalVelocity = Vector3.zero;
            isWaitingForJumpTop = false;
            isThrustCutByCeiling = false;
            ringBoost.Stop();
            lastStepPosition = spawnPosition;
            if (jetpack != null) jetpack.RestartAtSpawn();

            if (controller != null && !keepControllerDisabled)
            {
                controller.enabled = true;
            }
        }

        public void SetSpawnPoint(Vector3 position, Quaternion rotation)
        {
            spawnPosition = position;
            spawnRotation = rotation;
            hasExplicitSpawnPoint = true;
        }

        private void CheckGrounded()
        {
            isGrounded = controller.isGrounded;
            if (isGrounded)
            {
                coyoteTimer = settings != null ? settings.coyoteTime : 0.10f;
                if (verticalVelocity.y < 0f)
                {
                    verticalVelocity.y = settings.groundedGravity;
                }
            }
        }

        private Vector2 ReadMoveInput()
        {
            if (FlagBandits.UI.MobileInputState.IsEditingLayout)
            {
                lastInput = Vector2.zero;
                return Vector2.zero;
            }

            Vector2 input = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;

            // Direct keyboard fallback in case PlayerInput device pairing or control scheme is unassigned
            if (input.sqrMagnitude < 0.001f && Keyboard.current != null)
            {
                float x = 0f;
                float y = 0f;
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) y += 1f;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) y -= 1f;
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) x -= 1f;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) x += 1f;

                Vector2 kbInput = new Vector2(x, y);
                if (kbInput.sqrMagnitude > 0.001f)
                {
                    input = kbInput.normalized;
                }
            }

            // Mobile floating joystick input (left half)
            Vector2 mobileMove = FlagBandits.UI.MobileInputState.MoveVector;
            if (mobileMove.sqrMagnitude > 0.001f)
            {
                input = Vector2.ClampMagnitude(input + mobileMove, 1f);
            }

            lastInput = input;
            return input;
        }

        private Vector3 HandleMovement(float deltaTime)
        {
            Vector2 input = ReadMoveInput();
            Vector3 moveDirection = Vector3.zero;

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            if (input.sqrMagnitude > 0.001f)
            {
                if (cameraTransform != null)
                {
                    Vector3 camForward = cameraTransform.forward;
                    Vector3 camRight = cameraTransform.right;
                    camForward.y = 0f;
                    camRight.y = 0f;
                    if (camForward.sqrMagnitude < 0.001f) camForward = Vector3.forward;
                    if (camRight.sqrMagnitude < 0.001f) camRight = Vector3.right;
                    camForward.Normalize();
                    camRight.Normalize();

                    moveDirection = (camForward * input.y + camRight * input.x).normalized;

                    // Body turns to face camera aim direction when moving
                    Quaternion targetRotation = Quaternion.LookRotation(camForward, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, settings.rotationSpeed * deltaTime);
                }
                else
                {
                    moveDirection = new Vector3(input.x, 0f, input.y).normalized;
                    Quaternion targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, settings.rotationSpeed * deltaTime);
                }

                IsMoving = true;
            }
            else
            {
                IsMoving = false;
            }

            bool isSprinting = ((sprintAction != null && sprintAction.IsPressed())
                || (Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed))
                || IsTouchSprintOn())
                && !isCarryingFlag;
            float targetSpeed = isSprinting ? settings.sprintSpeed : settings.walkSpeed;

            if (isCarryingFlag)
            {
                targetSpeed *= settings.flagCarrierSpeedMultiplier;
            }
            if (weaponLoadout != null) targetSpeed *= weaponLoadout.MoveSpeedFactor;

            if (jetpack != null) targetSpeed = GetJetpackMapSpeed(targetSpeed); // after every other speed change

            Vector3 start = transform.position;
            controller.Move(moveDirection * (targetSpeed * deltaTime));
            if (isSprinting)
            {
                Vector3 step = transform.position - start;
                step.y = 0f;
                if (step.magnitude > settings.sprintMinSpeed * deltaTime) lastSprintTime = Time.time;
            }
            return moveDirection;
        }

        // With the sprint button a jump keeps the speed it started with, until you land (MAP_SKY_ISLANDS.md 17.4).
        private bool IsTouchSprintOn()
        {
            bool keepsTakeOffSpeed = !isGrounded && SettingsStore.SprintMode == TouchSprintMode.SprintButton;
            if (!keepsTakeOffSpeed) touchSprint = MobileInputState.SprintHeld;
            return touchSprint;
        }

        private void TryAttachToLadder(Vector3 moveDirection)
        {
            if (ladderDetachCooldown > 0f || moveDirection.sqrMagnitude < 0.001f)
            {
                return;
            }

            int ladderCount = FindLaddersInReach(0.05f);
            if (ladderCount <= 0) return;

            float feetY = transform.position.y + controller.center.y - (controller.height * 0.5f);
            Vector3 moveDirFlat = new Vector3(moveDirection.x, 0f, moveDirection.z).normalized;

            for (int i = 0; i < ladderCount; i++)
            {
                LadderZone ladder = laddersInReach[i];

                if (feetY >= ladder.TopY - 0.15f) continue;

                Vector3 climbDir = ladder.ClimbDirection;
                if (Vector3.Dot(moveDirFlat, climbDir) > 0.35f && Vector3.Dot(transform.forward, climbDir) > 0.2f)
                {
                    activeLadder = ladder;
                    verticalVelocity = Vector3.zero;
                    jumpRequested = false;
                    isGrounded = false;
                    return;
                }
            }
        }

        private void HandleLadderClimb(float deltaTime)
        {
            if (activeLadder == null || !activeLadder.gameObject.activeInHierarchy)
            {
                DetachFromLadder(0f);
                return;
            }

            if (jumpRequested || jumpBufferTimer > 0f)
            {
                jumpRequested = false;
                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
                DetachFromLadder(0.35f);
                verticalVelocity.y = Mathf.Sqrt(2f * settings.jumpHeight * -settings.gravity);
                isWaitingForJumpTop = true;
                hasPressedJumpSinceGround = true;
                return;
            }

            Vector3 climbDir = activeLadder.ClimbDirection;
            Quaternion faceLadderRot = Quaternion.LookRotation(climbDir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, faceLadderRot, settings.rotationSpeed * deltaTime);

            Vector2 input = ReadMoveInput();
            float climbInput = Mathf.Clamp(input.y, -1f, 1f);
            IsMoving = Mathf.Abs(climbInput) > 0.05f;

            float climbSpeed = settings.ladderClimbSpeed > 0f ? settings.ladderClimbSpeed : 3.5f;
            if (isCarryingFlag)
            {
                climbSpeed *= settings.flagCarrierSpeedMultiplier;
            }

            // Gently center laterally along the ladder axis so top parapet gaps stay clear.
            Vector3 triggerPos = activeLadder.transform.position;
            Vector3 toTrigger = new Vector3(triggerPos.x - transform.position.x, 0f, triggerPos.z - transform.position.z);
            Vector3 lateralOffset = toTrigger - climbDir * Vector3.Dot(toTrigger, climbDir);
            Vector3 lateralMove = Vector3.ClampMagnitude(lateralOffset, 4f * deltaTime);

            float forwardDist = Vector3.Dot(toTrigger, climbDir);
            Vector3 forwardNudge = forwardDist > 0.05f ? climbDir * Mathf.Min(forwardDist, 2f * deltaTime) : Vector3.zero;
            Vector3 verticalMove = Vector3.up * (climbInput * climbSpeed * deltaTime);

            controller.Move(lateralMove + forwardNudge + verticalMove);

            float feetY = transform.position.y + controller.center.y - (controller.height * 0.5f);
            if (climbInput > 0.05f && feetY >= activeLadder.TopY - 0.05f)
            {
                float targetCenterY = activeLadder.TopY + (controller.height * 0.5f) - controller.center.y + 0.08f;
                float stepUp = Mathf.Max(0f, targetCenterY - transform.position.y);
                if (stepUp > 0f)
                {
                    controller.Move(Vector3.up * stepUp);
                }

                Vector3 landingPos = triggerPos + climbDir * activeLadder.TopStepForwardDistance;
                Vector3 stepForward = new Vector3(landingPos.x - transform.position.x, 0f, landingPos.z - transform.position.z);
                if (stepForward.sqrMagnitude > 0.001f)
                {
                    controller.Move(stepForward);
                }

                DetachFromLadder(0.35f);
                return;
            }

            if (climbInput < -0.05f && controller.isGrounded)
            {
                DetachFromLadder(0.35f);
                return;
            }

            if (!IsOverlappingLadder(activeLadder))
            {
                DetachFromLadder(0.2f);
            }
        }

        /// <summary>Fills laddersInReach with the ladders the player touches and returns how many.</summary>
        private int FindLaddersInReach(float radiusPadding)
        {
            Vector3 center = transform.TransformPoint(controller.center);
            float halfCyl = Mathf.Max(0f, (controller.height * 0.5f) - controller.radius);
            Vector3 p1 = center + Vector3.up * halfCyl;
            Vector3 p2 = center - Vector3.up * halfCyl;
            int hitCount = Physics.OverlapCapsuleNonAlloc(p1, p2, controller.radius + radiusPadding, ladderOverlapBuffer, ladderMask, QueryTriggerInteraction.Collide);

            // The ladder's wooden mesh is on the same layer, so keep only the LadderZone triggers.
            int ladderCount = 0;
            for (int i = 0; i < hitCount; i++)
            {
                if (ladderOverlapBuffer[i].TryGetComponent(out LadderZone ladder))
                {
                    laddersInReach[ladderCount++] = ladder;
                }
            }
            return ladderCount;
        }

        private bool IsOverlappingLadder(LadderZone ladder)
        {
            if (ladder == null) return false;
            int ladderCount = FindLaddersInReach(0.2f);
            for (int i = 0; i < ladderCount; i++)
            {
                if (laddersInReach[i] == ladder) return true;
            }
            return false;
        }

        private void DetachFromLadder(float cooldown)
        {
            activeLadder = null;
            ladderDetachCooldown = cooldown;
        }

        private void HandleJumpAndGravity(float deltaTime)
        {
            if (jumpRequested || isGrounded)
            {
                // A new press starts the jetpack at once. If that press is a jump, it waits again below.
                isWaitingForJumpTop = false;
                isThrustCutByCeiling = false;
                hasPressedJumpSinceGround = jumpRequested;
                if (isGrounded && jetpack != null) jetpack.EndFlight();
            }

            if (jumpRequested)
            {
                jumpBufferTimer = settings != null ? settings.jumpBufferTime : 0.12f;
                jumpRequested = false;
            }
            else if (jumpBufferTimer > 0f)
            {
                jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - deltaTime);
            }

            if (!isGrounded && coyoteTimer > 0f)
            {
                coyoteTimer = Mathf.Max(0f, coyoteTimer - deltaTime);
            }

            if (jumpBufferTimer > 0f && coyoteTimer > 0f)
            {
                verticalVelocity.y = Mathf.Sqrt(2f * settings.jumpHeight * -settings.gravity);
                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
                isGrounded = false;
                isWaitingForJumpTop = true;
                hasPressedJumpSinceGround = true;
            }

            verticalVelocity.y += settings.gravity * deltaTime;
            Vector3 velocity = verticalVelocity;
            if (jetpack != null)
            {
                ApplyUpdraft();
                ApplyJetpack(deltaTime);
                velocity = verticalVelocity + ringBoost.Tick(deltaTime);
            }

            CollisionFlags hit = controller.Move(velocity * deltaTime);
            if (jetpack != null && (hit & CollisionFlags.Above) != 0 && verticalVelocity.y > 0f)
            {
                // Without the cut, holding Jump would press the player against the ceiling until the tank is empty.
                verticalVelocity.y = 0f;
                isThrustCutByCeiling = true;
            }
            if (jetpack != null) CheckRings();
        }

        private float GetJetpackMapSpeed(float speed)
        {
            if (ringBoost.IsActive) return 0f; // the push replaces walking
            // The gaps are made for this speed, so a carrier in the air keeps it with any weapon in hand.
            if (isCarryingFlag && !isGrounded) return settings.walkSpeed * settings.flagCarrierSpeedMultiplier;
            return jetpack.LimitSpeed(speed);
        }

        private void ApplyUpdraft()
        {
            Vector3 feet = transform.position + controller.center + Vector3.down * (controller.height * 0.5f);
            if (!Updraft.TryFind(feet, out UpdraftSettings updraft)) return;

            verticalVelocity.y = Mathf.Max(verticalVelocity.y, updraft.riseSpeed);
            isGrounded = false;
            isWaitingForJumpTop = jetpack.WaitsForJumpTop; // like a jump: nothing burns until the rise is over
            if (updraft.refuels) jetpack.AddFuel(jetpack.FuelSeconds);
        }

        private void CheckRings()
        {
            Vector3 position = transform.position;
            if (ringBoost.TryStart(lastStepPosition, position, isCarryingFlag))
            {
                jetpack.AddFuel(jetpack.FuelSeconds);
                verticalVelocity.y = Mathf.Max(0f, verticalVelocity.y);
                UISoundEffects.PlayBoost();
            }
            lastStepPosition = position;
        }

        private void ApplyJetpack(float deltaTime)
        {
            if (verticalVelocity.y <= 0f || !jetpack.WaitsForJumpTop) isWaitingForJumpTop = false;

            bool isFlyHeld = touchFly.IsHeld(jetpack.TouchFlyMode, hasPressedJumpSinceGround) || isJumpHeld;
            jetpack.IsHeldByStick = touchFly.IsHeldByStick;
            bool wantsThrust = isFlyHeld && !isWaitingForJumpTop && !isThrustCutByCeiling && !AreHandsBusy;
            verticalVelocity.y = jetpack.Tick(verticalVelocity.y, wantsThrust, isGrounded, deltaTime);
        }

        public void FaceAimDirection(bool instant = false)
        {
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            if (cameraTransform == null) return;

            Vector3 camForward = cameraTransform.forward;
            camForward.y = 0f;
            if (camForward.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(camForward, Vector3.up);
                if (instant)
                {
                    transform.rotation = targetRotation;
                }
                else
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, settings.rotationSpeed * Time.deltaTime);
                }
            }
        }

        /// <summary>Throws the player straight up, for example when the worm breaches. They keep their air control.</summary>
        public void Launch(float upSpeed)
        {
            DetachFromLadder(0.35f);
            jumpRequested = false;
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            verticalVelocity = Vector3.up * upSpeed;
            controller.Move(Vector3.up * 0.05f); // off the ground, or the next step still counts as standing
        }

        public void SetCarryingFlag(bool carrying)
        {
            isCarryingFlag = carrying;
            if (jetpack != null) jetpack.SetCarryingFlag(carrying);
        }

        public void SetCameraTransform(Transform cam)
        {
            cameraTransform = cam;
        }

        [Header("Debug")]
        [SerializeField] private bool showDebugHUD = false;

        private void OnGUI()
        {
            if (!showDebugHUD) return;

            GUI.color = Color.white;
            GUILayout.BeginArea(new Rect(10, 110, 380, 180), GUI.skin.box);
            GUILayout.Label("<b>--- PlayerMovement Live Debug ---</b>", new GUIStyle(GUI.skin.label) { richText = true });
            GUILayout.Label($"Mode: {(IsNetworked ? "Network (FixedUpdateNetwork)" : "Offline (Update)")}");
            GUILayout.Label($"PM: {enabled} | CC: {(controller != null && controller.enabled)} | Grounded: {isGrounded}");
            GUILayout.Label($"MoveAction: {moveAction?.ReadValue<Vector2>()} | Input: {lastInput}");
            if (Keyboard.current != null)
            {
                bool w = Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed;
                bool a = Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed;
                bool s = Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed;
                bool d = Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed;
                GUILayout.Label($"Keyboard: W/Up:{w} A/Left:{a} S/Down:{s} D/Right:{d}");
            }
            GUILayout.Label($"Position: {transform.position}");
            GUILayout.EndArea();
        }
    }
}
