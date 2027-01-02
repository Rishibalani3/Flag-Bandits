using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Fusion;
using FlagBandits.Combat;
using FlagBandits.Network;
using FlagBandits.Player;
using FlagBandits.UI;
using FlagBandits.Vehicles;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Master-Client authoritative mortar in the middle of a map: the Ruined Town clock tower or the Desert Rally skull.
    /// Operator stays exposed on top while steering a tactical reticle inside the range ring. The map's
    /// MortarSpawnPoint can bring its own MortarSettings.
    /// Roofed structures (Corridor roofs, Market Hall) block descending shells via sky-down raycast.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class NetworkMortar : NetworkBehaviour
    {
        private static readonly List<NetworkMortar> activeMortars = new List<NetworkMortar>();
        public static IReadOnlyList<NetworkMortar> ActiveMortars => activeMortars;
        public static NetworkMortar Instance => activeMortars.Count > 0 ? activeMortars[0] : null;

        [Header("Configuration")]
        [SerializeField] private MortarSettings settings;

        [Networked] public Vector3 AnchorPosition { get; set; }
        [Networked] public PlayerRef OperatorPlayer { get; set; }
        [Networked] public Team OperatorTeam { get; set; }
        [Networked] public Vector3 AimTarget { get; set; }
        [Networked] public TickTimer ReloadTimer { get; set; }
        [Networked] public NetworkBool IsShellInFlight { get; set; }
        [Networked] public Vector3 ShellStartPos { get; set; }
        [Networked] public Vector3 ShellTargetPos { get; set; }
        [Networked] public TickTimer ShellFlightTimer { get; set; }
        [Networked] public Vector3 LastImpactPos { get; set; }
        [Networked] public int ImpactCounter { get; set; }

        // Local visual / state tracking
        private Transform turretYawPivot;
        private Transform barrelPitchPivot;
        private Transform shellVisual;
        private LineRenderer minRingLine;
        private LineRenderer maxRingLine;
        private LineRenderer aimReticleLine;
        private LineRenderer warningRingLine;
        private Material baseMat;
        private Material barrelMat;
        private Material shellMat;
        private Material rangeLineMat;
        private Material aimLineMat;
        private Material warningLineMat;

        private bool isLocalOperating;
        public bool IsLocalOperating => isLocalOperating;
        public float ReloadRemainingSeconds => (Runner != null && Runner.IsRunning && !ReloadTimer.ExpiredOrNotRunning(Runner))
            ? (ReloadTimer.RemainingTime(Runner) ?? 0f)
            : 0f;
        public float ReloadProgress01 => ReloadRemainingSeconds <= 0f ? 1f : Mathf.Clamp01(1f - (ReloadRemainingSeconds / ReloadSeconds));

        public void RequestLocalExit()
        {
            if (!isLocalOperating || Runner == null || !Runner.IsRunning) return;
            RPC_RequestExit(Runner.LocalPlayer);
            ReleaseLocalControl();
        }
        private Vector3 localAimXZ;
        private float nextToggleRequestTime;
        private float nextFireRequestTime;
        private float nextAimSyncTime;
        private int lastHandledImpactCounter = -1;
        private int lastHandledMatchRound;
        private bool isLocalPromptActive;
        private string localPromptText;

        private PlayerMovement cachedLocalMovement;
        private ThirdPersonCamera cachedCamera;
        private Team inFlightTeam = Team.None;
        private PlayerRef inFlightPlayer = PlayerRef.None;
        private bool hasMapSettings;

        private float ReloadSeconds => settings != null && settings.reloadSeconds > 0f ? settings.reloadSeconds : 3f;
        private float MinRange => settings != null && settings.minRange > 0f ? settings.minRange : 15f;
        private float MaxRange => settings != null && settings.maxRange > MinRange ? settings.maxRange : 27f;
        private float SplashRadius => settings != null && settings.splashRadius > 0f ? settings.splashRadius : 3.5f;
        private float FlightDuration => settings != null && settings.flightDuration > 0f ? settings.flightDuration : 1.6f;
        private float ArcApexHeight => settings != null && settings.arcApexHeight > 0f ? settings.arcApexHeight : 20f;
        private float SkyRaycastHeight => settings != null && settings.skyRaycastHeight > 10f ? settings.skyRaycastHeight : 45f;
        private float InteractRadius => settings != null && settings.interactRadius > 0f ? settings.interactRadius : 2.6f;
        private float MaxInteractHeightDiff => settings != null && settings.maxInteractHeightDiff > 0f ? settings.maxInteractHeightDiff : 2.5f;
        private float MaxOperateDistance => settings != null && settings.maxOperateDistance > 0f ? settings.maxOperateDistance : 3.4f;
        private float ServerRangeTolerance => settings != null ? settings.serverRangeTolerance : 0.85f;
        private float AimMoveSpeed => settings != null && settings.aimMoveSpeed > 0f ? settings.aimMoveSpeed : 14f;
        private float MouseAimSensitivity => settings != null && settings.mouseAimSensitivity > 0f ? settings.mouseAimSensitivity : 0.08f;
        private float OverheadHeight => settings != null && settings.overheadCameraHeight > 5f ? settings.overheadCameraHeight : 28f;
        private float OverheadBackOffset => settings != null ? settings.overheadCameraBackOffset : 10f;

        public void InitializeFromMaster(Vector3 baseAnchorPosition)
        {
            UseMapSettings();
            AnchorPosition = baseAnchorPosition;
            OperatorPlayer = PlayerRef.None;
            OperatorTeam = Team.None;
            AimTarget = new Vector3((MinRange + MaxRange) * 0.5f, 0f, 0f) + new Vector3(baseAnchorPosition.x, 0f, baseAnchorPosition.z);
            ReloadTimer = TickTimer.None;
            IsShellInFlight = false;
            ShellFlightTimer = TickTimer.None;
            ImpactCounter = 0;
        }

        public void SetSettings(MortarSettings mortarSettings)
        {
            if (mortarSettings != null)
            {
                settings = mortarSettings;
            }
        }

        // Every client reads them from its own copy of the map, so nothing has to be synced. Someone who joins late
        // can get the mortar before the map has loaded: Render tries again until the marker is there.
        private void UseMapSettings()
        {
            if (hasMapSettings) return;
            var marker = FindAnyObjectByType<MortarSpawnPoint>();
            if (marker == null) return;
            hasMapSettings = true;
            SetSettings(marker.Settings);
        }

        public override void Spawned()
        {
            UseMapSettings();
            if (!activeMortars.Contains(this))
            {
                activeMortars.Add(this);
            }

            if (settings == null)
            {
                settings = Resources.Load<MortarSettings>("MortarSettings");
            }

            if (HasStateAuthority && AnchorPosition == Vector3.zero)
            {
                AnchorPosition = transform.position;
                AimTarget = new Vector3(AnchorPosition.x + (MinRange + MaxRange) * 0.5f, 0f, AnchorPosition.z);
            }

            transform.position = AnchorPosition != Vector3.zero ? AnchorPosition : transform.position;
            localAimXZ = AimTarget != Vector3.zero
                ? AimTarget
                : new Vector3(transform.position.x + (MinRange + MaxRange) * 0.5f, 0f, transform.position.z);

            lastHandledImpactCounter = ImpactCounter;

            if (NetworkMatchManager.Instance != null && NetworkMatchManager.Instance.Object != null && NetworkMatchManager.Instance.Object.IsValid)
            {
                lastHandledMatchRound = NetworkMatchManager.Instance.MatchRound;
            }

            BuildVisuals();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            activeMortars.Remove(this);
            if (isLocalOperating)
            {
                ReleaseLocalControl();
            }
            isLocalPromptActive = false;
        }

        private void OnDestroy()
        {
            if (isLocalOperating)
            {
                ReleaseLocalControl();
            }

            DestroyMat(ref baseMat);
            DestroyMat(ref barrelMat);
            DestroyMat(ref shellMat);
            DestroyMat(ref rangeLineMat);
            DestroyMat(ref aimLineMat);
            DestroyMat(ref warningLineMat);
        }

        private static void DestroyMat(ref Material mat)
        {
            if (mat != null)
            {
                Destroy(mat);
                mat = null;
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            var match = NetworkMatchManager.Instance;
            if (match != null && match.Object != null && match.Object.IsValid)
            {
                if (lastHandledMatchRound == 0)
                {
                    lastHandledMatchRound = match.MatchRound;
                }
                else if (match.MatchRound != lastHandledMatchRound)
                {
                    lastHandledMatchRound = match.MatchRound;
                    ResetForNewRound();
                }

                if (match.State == MatchState.Ended)
                {
                    if (OperatorPlayer != PlayerRef.None)
                    {
                        ClearOperator();
                    }
                    return;
                }
            }

            // Validate current operator on the Master Client
            if (OperatorPlayer != PlayerRef.None)
            {
                if (!NetworkPlayer.TryGetPlayer(OperatorPlayer, out var opPlayer)
                    || opPlayer == null
                    || opPlayer.IsDead
                    || opPlayer.IsCarryingFlag
                    || !IsPlayerWithinOperateRange(opPlayer.transform.position))
                {
                    ClearOperator();
                }
            }

            // Handle shell impact on flight timer completion
            if (IsShellInFlight && ShellFlightTimer.Expired(Runner))
            {
                Vector3 impactPos = ShellTargetPos;
                Team firingTeam = inFlightTeam;
                PlayerRef firingPlayer = inFlightPlayer;

                IsShellInFlight = false;
                ShellFlightTimer = TickTimer.None;
                inFlightTeam = Team.None;
                inFlightPlayer = PlayerRef.None;
                LastImpactPos = impactPos;
                ImpactCounter++;

                ApplySplashDamage(impactPos, firingTeam, firingPlayer);
            }
        }

        public override void Render()
        {
            UseMapSettings();
            Vector3 anchor = AnchorPosition != Vector3.zero ? AnchorPosition : transform.position;
            transform.position = anchor;

            // Detect synced explosion VFX on all clients
            if (lastHandledImpactCounter != ImpactCounter)
            {
                bool shouldSpawn = lastHandledImpactCounter >= 0 && ImpactCounter > lastHandledImpactCounter;
                lastHandledImpactCounter = ImpactCounter;
                if (shouldSpawn)
                {
                    SpawnExplosionVisual(LastImpactPos);
                }
            }

            // Keep local operating flag synced to authoritative OperatorPlayer
            bool shouldOperateLocally = Runner != null
                && Runner.IsRunning
                && OperatorPlayer == Runner.LocalPlayer
                && (NetworkMatchManager.Instance == null || NetworkMatchManager.Instance.State != MatchState.Ended);

            if (shouldOperateLocally && !isLocalOperating)
            {
                EnterLocalControl();
            }
            else if (!shouldOperateLocally && isLocalOperating)
            {
                ReleaseLocalControl();
            }

            UpdateTurretOrientation();
            UpdateShellAndWarningVisuals();

            if (isLocalOperating)
            {
                HandleLocalOperating();
            }
            else
            {
                SetLocalOverlaysVisible(false);
                HandleLocalMountPrompt();
            }

            string mortarMobileLabel = null;
            if (isLocalOperating) mortarMobileLabel = "EXIT";
            else if (isLocalPromptActive && localPromptText != null && localPromptText.ToUpperInvariant().Contains("MAN MORTAR")) mortarMobileLabel = "USE MORTAR";
            FlagBandits.UI.HudEvents.ReportPrompt(GetInstanceID(), isLocalPromptActive ? localPromptText : null, isLocalOperating ? 30 : 20, mortarMobileLabel);
        }

        private void ResetForNewRound()
        {
            if (!HasStateAuthority) return;
            ClearOperator();
            inFlightTeam = Team.None;
            inFlightPlayer = PlayerRef.None;
            ReloadTimer = TickTimer.None;
            IsShellInFlight = false;
            ShellFlightTimer = TickTimer.None;
        }

        private void ClearOperator()
        {
            OperatorPlayer = PlayerRef.None;
            OperatorTeam = Team.None;
        }

        private void EnterLocalControl()
        {
            isLocalOperating = true;
            isLocalPromptActive = false;

            if (cachedLocalMovement == null && NetworkPlayer.TryGetPlayer(Runner.LocalPlayer, out var lp) && lp != null)
            {
                cachedLocalMovement = lp.GetComponent<PlayerMovement>();
            }
            if (cachedLocalMovement != null)
            {
                cachedLocalMovement.SetOperatingMortar(true);
            }

            if (cachedCamera == null)
            {
                cachedCamera = FindAnyObjectByType<ThirdPersonCamera>();
            }

            // Start reticle facing the operator's forward direction inside the range ring
            Vector3 anchor = AnchorPosition != Vector3.zero ? AnchorPosition : transform.position;
            Vector3 forward = cachedCamera != null ? cachedCamera.transform.forward : Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.right;
            forward.Normalize();

            float startDist = (MinRange + MaxRange) * 0.5f;
            localAimXZ = new Vector3(anchor.x + forward.x * startDist, 0f, anchor.z + forward.z * startDist);
            localAimXZ = ClampTargetToRing(localAimXZ, anchor);
            nextAimSyncTime = 0f;

            UpdateRangeRingGeometry(anchor);
            SetLocalOverlaysVisible(true);
        }

        private void ReleaseLocalControl()
        {
            isLocalOperating = false;

            if (cachedLocalMovement != null)
            {
                cachedLocalMovement.SetOperatingMortar(false);
            }
            if (cachedCamera != null)
            {
                cachedCamera.ClearExternalViewOverride();
            }

            SetLocalOverlaysVisible(false);
        }

        private void HandleLocalOperating()
        {
            if (!NetworkPlayer.TryGetPlayer(Runner.LocalPlayer, out var localPlayer)
                || localPlayer == null
                || localPlayer.IsDead
                || localPlayer.IsCarryingFlag)
            {
                RPC_RequestExit(Runner.LocalPlayer);
                ReleaseLocalControl();
                return;
            }

            // Exit with E, Right-Click, or mobile Context button
            bool wantsExit = (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                || MobileInputState.ConsumeContextPressed();
            if (!wantsExit && Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
            {
                wantsExit = true;
            }

            if (wantsExit && Time.time >= nextToggleRequestTime)
            {
                nextToggleRequestTime = Time.time + 0.3f;
                RPC_RequestExit(Runner.LocalPlayer);
                ReleaseLocalControl();
                return;
            }

            Vector3 anchor = AnchorPosition != Vector3.zero ? AnchorPosition : transform.position;

            // Gather aim movement from WASD / mobile joystick + mouse/touch delta
            Vector2 moveInput = Vector2.zero;
            if (Keyboard.current != null)
            {
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) moveInput.y += 1f;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) moveInput.y -= 1f;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) moveInput.x += 1f;
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) moveInput.x -= 1f;
            }
            moveInput += MobileInputState.MoveVector;
            if (moveInput.sqrMagnitude > 1f) moveInput.Normalize();

            Vector2 mouseDelta = MobileInputState.ConsumeLookDelta() * 0.6f;
            if (cachedCamera != null && cachedCamera.IsCursorLocked && Mouse.current != null)
            {
                mouseDelta += Mouse.current.delta.ReadValue();
            }

            localAimXZ.x += moveInput.x * AimMoveSpeed * Time.deltaTime + mouseDelta.x * MouseAimSensitivity;
            localAimXZ.z += moveInput.y * AimMoveSpeed * Time.deltaTime + mouseDelta.y * MouseAimSensitivity;
            localAimXZ = ClampTargetToRing(localAimXZ, anchor);

            // Raycast downward from sky so the preview reticle sits accurately on rooftops / Market Hall / ground
            Vector3 previewSurface = ResolveImpactSurface(localAimXZ);

            // Update tactical overhead camera looking at the target ring
            if (cachedCamera != null)
            {
                Vector3 camPos = new Vector3(
                    Mathf.Lerp(anchor.x, previewSurface.x, 0.55f),
                    OverheadHeight,
                    Mathf.Lerp(anchor.z, previewSurface.z, 0.55f) - OverheadBackOffset);
                Vector3 lookTarget = Vector3.Lerp(new Vector3(anchor.x, 0f, anchor.z), previewSurface, 0.72f);
                Quaternion camRot = Quaternion.LookRotation((lookTarget - camPos).normalized, Vector3.up);
                cachedCamera.SetExternalViewOverride(camPos, camRot);
            }

            // Update reticle ring visual
            bool ready = ReloadTimer.ExpiredOrNotRunning(Runner) && !IsShellInFlight;
            if (aimReticleLine != null)
            {
                UpdateCircleLine(aimReticleLine, previewSurface + Vector3.up * 0.15f, SplashRadius, 32);
                if (aimLineMat != null)
                {
                    Color c = ready
                        ? (settings != null ? settings.aimReadyColor : new Color(0.25f, 0.95f, 0.45f, 0.9f))
                        : (settings != null ? settings.aimReloadColor : new Color(1.0f, 0.65f, 0.15f, 0.85f));
                    SetMatColor(aimLineMat, c);
                }
            }

            // Periodically replicate aim direction so other players see the mortar barrel turn
            if (Time.time >= nextAimSyncTime)
            {
                nextAimSyncTime = Time.time + 0.12f;
                RPC_UpdateAim(Runner.LocalPlayer, localAimXZ);
            }

            // Fire with Left-Click or mobile Fire button
            bool wantsFire = (Mouse.current != null
                && Mouse.current.leftButton.wasPressedThisFrame
                && (cachedCamera == null || cachedCamera.IsCursorLocked))
                || MobileInputState.ConsumeFireJustPressed();

            if (wantsFire && ready && Time.time >= nextFireRequestTime)
            {
                nextFireRequestTime = Time.time + 0.25f;
                RPC_RequestFire(Runner.LocalPlayer, localAimXZ);
            }

            isLocalPromptActive = true;
            if (IsShellInFlight)
            {
                localPromptText = "SHELL INCOMING...  |  [WASD/Mouse] AIM  |  [E] EXIT";
            }
            else if (!ready)
            {
                float rem = ReloadTimer.RemainingTime(Runner) ?? 0f;
                localPromptText = $"RELOADING ({rem:0.0}s)  |  [WASD/Mouse] AIM  |  [E] EXIT";
            }
            else
            {
                localPromptText = "[LMB] FIRE MORTAR  |  [WASD/Mouse] AIM  |  [E] EXIT";
            }
        }

        private void HandleLocalMountPrompt()
        {
            isLocalPromptActive = false;
            localPromptText = null;

            if (Runner == null || !Runner.IsRunning) return;
            if (NetworkMatchManager.Instance != null && NetworkMatchManager.Instance.State == MatchState.Ended) return;
            if (!NetworkPlayer.TryGetPlayer(Runner.LocalPlayer, out var localPlayer) || localPlayer == null || localPlayer.IsDead)
            {
                return;
            }

            if (!IsPlayerInInteractRange(localPlayer.transform.position, extraTolerance: 0f))
            {
                return;
            }

            isLocalPromptActive = true;

            if (OperatorPlayer != PlayerRef.None)
            {
                localPromptText = "MORTAR IN USE";
                return;
            }

            if (localPlayer.IsCarryingFlag)
            {
                localPromptText = "DROP FLAG TO USE MORTAR";
                return;
            }

            localPromptText = "[E] MAN MORTAR";
            bool wantsMount = (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                || MobileInputState.ConsumeContextPressed();
            if (wantsMount && Time.time >= nextToggleRequestTime)
            {
                nextToggleRequestTime = Time.time + 0.35f;
                RPC_RequestMount(Runner.LocalPlayer);
            }
        }

        private void UpdateTurretOrientation()
        {
            if (turretYawPivot == null || barrelPitchPivot == null) return;

            Vector3 anchor = AnchorPosition != Vector3.zero ? AnchorPosition : transform.position;
            Vector3 aimPoint = isLocalOperating ? localAimXZ : AimTarget;
            Vector3 flatDir = aimPoint - anchor;
            flatDir.y = 0f;

            if (flatDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetYaw = Quaternion.LookRotation(flatDir.normalized, Vector3.up);
                turretYawPivot.rotation = Quaternion.Slerp(turretYawPivot.rotation, targetYaw, Time.deltaTime * 10f);

                float dist = Mathf.Clamp(flatDir.magnitude, MinRange, MaxRange);
                float t = Mathf.InverseLerp(MinRange, MaxRange, dist);
                // Steep mortar pitch near min range (~70°), flatter toward max range (~48°)
                float pitchUp = Mathf.Lerp(70f, 48f, t);
                barrelPitchPivot.localRotation = Quaternion.Euler(-pitchUp, 0f, 0f);
            }
        }

        private void UpdateShellAndWarningVisuals()
        {
            bool flying = IsShellInFlight && Runner != null && Runner.IsRunning;

            if (shellVisual != null)
            {
                shellVisual.gameObject.SetActive(flying);
            }
            if (warningRingLine != null)
            {
                warningRingLine.enabled = flying;
            }

            if (!flying) return;

            float duration = Mathf.Max(0.1f, FlightDuration);
            float remaining = ShellFlightTimer.RemainingTime(Runner) ?? 0f;
            float progress = Mathf.Clamp01(1f - (remaining / duration));

            Vector3 start = ShellStartPos;
            Vector3 target = ShellTargetPos;
            Vector3 linearPos = Vector3.Lerp(start, target, progress);
            float arcHeight = Mathf.Max(start.y, target.y) + ArcApexHeight;
            float parabola = 4f * progress * (1f - progress);
            float y = Mathf.Lerp(linearPos.y, arcHeight, parabola);
            Vector3 shellPos = new Vector3(linearPos.x, y, linearPos.z);

            if (shellVisual != null)
            {
                shellVisual.position = shellPos;
                float nextP = Mathf.Clamp01(progress + 0.03f);
                Vector3 nextLinear = Vector3.Lerp(start, target, nextP);
                float nextY = Mathf.Lerp(nextLinear.y, arcHeight, 4f * nextP * (1f - nextP));
                Vector3 vel = new Vector3(nextLinear.x, nextY, nextLinear.z) - shellPos;
                if (vel.sqrMagnitude > 0.0001f)
                {
                    shellVisual.rotation = Quaternion.LookRotation(vel.normalized, Vector3.up);
                }
            }

            if (warningRingLine != null)
            {
                float pulse = 0.88f + 0.12f * Mathf.Sin(Time.time * 16f);
                UpdateCircleLine(warningRingLine, target + Vector3.up * 0.12f, SplashRadius * pulse, 32);
            }
        }

        private Vector3 ClampTargetToRing(Vector3 target, Vector3 anchor)
        {
            Vector2 offset = new Vector2(target.x - anchor.x, target.z - anchor.z);
            float dist = offset.magnitude;
            if (dist < 0.01f)
            {
                offset = new Vector2(1f, 0f);
                dist = 1f;
            }
            float clampedDist = Mathf.Clamp(dist, MinRange, MaxRange);
            Vector2 dir = offset / dist;
            return new Vector3(anchor.x + dir.x * clampedDist, 0f, anchor.z + dir.y * clampedDist);
        }

        private Vector3 ResolveImpactSurface(Vector3 targetXZ)
        {
            Vector3 rayOrigin = new Vector3(targetXZ.x, SkyRaycastHeight, targetXZ.z);
            RaycastHit[] hits = Physics.RaycastAll(rayOrigin, Vector3.down, SkyRaycastHeight + 15f, ~0, QueryTriggerInteraction.Ignore);

            float highestY = float.MinValue;
            Vector3 bestPoint = new Vector3(targetXZ.x, 0f, targetXZ.z);

            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null) continue;
                if (col.GetComponentInParent<NetworkPlayer>() != null) continue;
                if (col.GetComponentInParent<TargetDummy>() != null) continue;
                if (col.GetComponentInParent<NetworkMortar>() != null) continue;
                if (col.GetComponentInParent<NetworkGrenade>() != null) continue;
                if (col.GetComponentInParent<NetworkBuggy>() != null) continue; // it may be gone when the shell lands

                if (hits[i].point.y > highestY)
                {
                    highestY = hits[i].point.y;
                    bestPoint = hits[i].point;
                }
            }

            return bestPoint;
        }

        private bool IsPlayerInInteractRange(Vector3 playerPos, float extraTolerance)
        {
            Vector3 anchor = AnchorPosition != Vector3.zero ? AnchorPosition : transform.position;
            float horizDist = Vector2.Distance(new Vector2(playerPos.x, playerPos.z), new Vector2(anchor.x, anchor.z));
            float vertDist = Mathf.Abs(playerPos.y - anchor.y);
            return horizDist <= (InteractRadius + extraTolerance) && vertDist <= (MaxInteractHeightDiff + extraTolerance);
        }

        private bool IsPlayerWithinOperateRange(Vector3 playerPos)
        {
            Vector3 anchor = AnchorPosition != Vector3.zero ? AnchorPosition : transform.position;
            float horizDist = Vector2.Distance(new Vector2(playerPos.x, playerPos.z), new Vector2(anchor.x, anchor.z));
            float vertDist = Mathf.Abs(playerPos.y - anchor.y);
            return horizDist <= MaxOperateDistance && vertDist <= (MaxInteractHeightDiff + 1.0f);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestMount(PlayerRef requester)
        {
            if (!HasStateAuthority) return;
            if (OperatorPlayer != PlayerRef.None) return;
            if (NetworkMatchManager.Instance != null && NetworkMatchManager.Instance.State == MatchState.Ended) return;
            if (!NetworkPlayer.TryGetPlayer(requester, out var player) || player == null || player.IsDead || player.IsCarryingFlag) return;
            if (!IsPlayerInInteractRange(player.transform.position, ServerRangeTolerance)) return;

            OperatorPlayer = requester;
            OperatorTeam = player.PlayerTeam;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestExit(PlayerRef requester)
        {
            if (!HasStateAuthority) return;
            if (OperatorPlayer != requester) return;
            ClearOperator();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_UpdateAim(PlayerRef requester, Vector3 requestedTarget)
        {
            if (!HasStateAuthority) return;
            if (OperatorPlayer != requester) return;

            Vector3 anchor = AnchorPosition != Vector3.zero ? AnchorPosition : transform.position;
            AimTarget = ClampTargetToRing(requestedTarget, anchor);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestFire(PlayerRef requester, Vector3 requestedTarget)
        {
            if (!HasStateAuthority) return;
            if (OperatorPlayer != requester) return;
            if (IsShellInFlight) return;
            if (!ReloadTimer.ExpiredOrNotRunning(Runner)) return;
            if (NetworkMatchManager.Instance != null && NetworkMatchManager.Instance.State == MatchState.Ended) return;

            Vector3 anchor = AnchorPosition != Vector3.zero ? AnchorPosition : transform.position;
            Vector3 clampedXZ = ClampTargetToRing(requestedTarget, anchor);
            Vector3 surfacePos = ResolveImpactSurface(clampedXZ);

            AimTarget = clampedXZ;
            inFlightTeam = OperatorTeam;
            inFlightPlayer = requester;
            ShellStartPos = barrelPitchPivot != null ? barrelPitchPivot.position + barrelPitchPivot.forward * 1.4f : anchor + Vector3.up * 1.5f;
            ShellTargetPos = surfacePos;
            IsShellInFlight = true;
            ShellFlightTimer = TickTimer.CreateFromSeconds(Runner, FlightDuration);
            ReloadTimer = TickTimer.CreateFromSeconds(Runner, ReloadSeconds);
        }

        private void ApplySplashDamage(Vector3 center, Team firingTeam, PlayerRef firingPlayer)
        {
            float radius = SplashRadius;
            float maxDmg = settings != null ? settings.maxDamage : 95f;
            float minDmg = settings != null ? settings.minDamage : 25f;
            float selfMult = settings != null ? settings.selfDamageMultiplier : 0.5f;
            float impulse = settings != null ? settings.explosionImpulse : 550f;
            LayerMask mask = settings != null ? settings.damageLayers : ~0;

            Collider[] hits = Physics.OverlapSphere(center, radius, mask, QueryTriggerInteraction.Ignore);
            var processed = new HashSet<IDamageable>();
            bool hitAnyEnemy = false;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i];
                if (col == null) continue;

                if (col.attachedRigidbody != null && !col.attachedRigidbody.isKinematic)
                {
                    col.attachedRigidbody.AddExplosionForce(impulse, center, radius, 0.7f, ForceMode.Impulse);
                }

                IDamageable dmgTarget = col.GetComponentInParent<IDamageable>();
                if (dmgTarget == null || !processed.Add(dmgTarget)) continue;

                Vector3 closest = col.ClosestPoint(center);
                float dist = Vector3.Distance(center, closest);
                if (dist > radius) continue;

                if (!HasLineOfSight(center, col, mask)) continue;

                float t = Mathf.Clamp01(dist / Mathf.Max(0.01f, radius));
                float damage = Mathf.Lerp(maxDmg, minDmg, t);

                NetworkPlayer victimNetPlayer = col.GetComponentInParent<NetworkPlayer>();
                NetworkHealth victimNetHealth = col.GetComponentInParent<NetworkHealth>();

                if (victimNetPlayer != null && victimNetPlayer.Object != null && victimNetPlayer.Object.IsValid)
                {
                    bool isSelf = !victimNetPlayer.IsBot && victimNetPlayer.Object.StateAuthority == firingPlayer;
                    bool isTeammate = !isSelf && firingTeam != Team.None && victimNetPlayer.PlayerTeam == firingTeam;
                    if (isTeammate || NetworkBuggy.IsShieldedFromBlast(victimNetPlayer)) continue;

                    if (victimNetHealth != null)
                    {
                        damage = GetPlayerDamage(dist, radius, minDmg, victimNetHealth.MaxHealth);
                    }

                    if (isSelf)
                    {
                        damage *= selfMult;
                    }
                    else
                    {
                        hitAnyEnemy = true;
                    }

                    if (damage <= 0.1f) continue;
                    if (victimNetHealth != null)
                    {
                        NetworkId attackerId = firingPlayer != PlayerRef.None && NetworkPlayer.TryGetPlayer(firingPlayer, out var operatorPlayer) && operatorPlayer.Object != null
                            ? operatorPlayer.Object.Id
                            : default;
                        victimNetHealth.RPC_ReceiveAttributedDamage(damage, center, radius + 2.0f, isSelf ? Team.None : firingTeam, attackerId, "Mortar");
                    }
                }
                else if (dmgTarget is NetworkBuggy buggy)
                {
                    NetworkPlayer.TryGetPlayer(firingPlayer, out NetworkPlayer gunner);
                    if (buggy.TakeBlast(GetVehicleDamage(dist, radius), firingTeam, gunner, "Mortar")) hitAnyEnemy = true;
                }
                else
                {
                    hitAnyEnemy = true;
                    Vector3 normal = (closest - center).sqrMagnitude > 0.0001f ? (closest - center).normalized : Vector3.up;
                    dmgTarget.TakeDamage(damage, closest, normal);
                }
            }

            if (hitAnyEnemy && firingPlayer == Runner.LocalPlayer)
            {
                CrosshairUI.TriggerHitMarker();
            }
        }

        // A direct hit is scaled to the victim's max health, so it stays "last HP" when health is retuned.
        private float GetPlayerDamage(float dist, float radius, float minDmg, float victimMaxHealth)
        {
            float directRadius = settings != null ? settings.directHitRadius : 1f;
            float healthLeft = settings != null ? settings.directHitHealthLeft : 1f;
            float directDamage = Mathf.Max(minDmg, victimMaxHealth - healthLeft);
            float t = Mathf.InverseLerp(Mathf.Min(directRadius, radius), radius, dist);
            return Mathf.Lerp(directDamage, minDmg, t);
        }

        private float GetVehicleDamage(float dist, float radius)
        {
            if (settings == null) return 0f;
            return Mathf.Lerp(settings.vehicleDirectDamage, settings.vehicleEdgeDamage, Mathf.InverseLerp(settings.directHitRadius, radius, dist));
        }

        private static bool HasLineOfSight(Vector3 explosionCenter, Collider targetCol, LayerMask mask)
        {
            Vector3 probeOrigin = explosionCenter + Vector3.up * 0.25f;
            Vector3 targetPoint = targetCol.bounds.center;
            Vector3 toTarget = targetPoint - probeOrigin;
            float dist = toTarget.magnitude;
            if (dist < 0.05f) return true;

            Transform targetRoot = targetCol.transform.root;
            RaycastHit[] blockers = Physics.RaycastAll(probeOrigin, toTarget / dist, dist, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < blockers.Length; i++)
            {
                Collider b = blockers[i].collider;
                if (b == null) continue;
                if (b.transform.root == targetRoot) continue;
                if (b.GetComponentInParent<NetworkMortar>() != null) continue;
                if (b.GetComponentInParent<NetworkGrenade>() != null) continue;
                if (NetworkBuggy.IsCrew(b)) continue;
                return false;
            }
            return true;
        }

        private void SpawnExplosionVisual(Vector3 pos)
        {
            GameObject vfxObj = new GameObject("MortarExplosionVFX");
            vfxObj.transform.position = pos;
            var vfx = vfxObj.AddComponent<GrenadeExplosionVisual>();
            vfx.Initialize(SplashRadius * 1.15f);
        }

        private void BuildVisuals()
        {
            if (turretYawPivot != null) return;

            Shader litShader = Shader.Find("Universal Render Pipeline/Simple Lit")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard");
            Shader lineShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");

            baseMat = new Material(litShader);
            SetMatColor(baseMat, settings != null ? settings.baseColor : new Color(0.26f, 0.28f, 0.31f));

            barrelMat = new Material(litShader);
            SetMatColor(barrelMat, settings != null ? settings.barrelColor : new Color(0.18f, 0.20f, 0.23f));

            shellMat = new Material(litShader);
            SetMatColor(shellMat, settings != null ? settings.shellColor : new Color(0.15f, 0.15f, 0.18f));

            // Base plate sitting flush on top of C_MortarMount
            GameObject basePlate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            basePlate.name = "MortarBasePlate";
            Destroy(basePlate.GetComponent<Collider>());
            basePlate.transform.SetParent(transform, false);
            basePlate.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            basePlate.transform.localScale = new Vector3(1.1f, 0.12f, 1.1f);
            ApplyMat(basePlate, baseMat);

            // Rotating yaw pivot
            GameObject yawObj = new GameObject("MortarTurretYaw");
            yawObj.transform.SetParent(transform, false);
            yawObj.transform.localPosition = new Vector3(0f, 0.42f, 0f);
            turretYawPivot = yawObj.transform;

            GameObject bipod = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bipod.name = "MortarCarriage";
            Destroy(bipod.GetComponent<Collider>());
            bipod.transform.SetParent(turretYawPivot, false);
            bipod.transform.localPosition = new Vector3(0f, 0.05f, 0.2f);
            bipod.transform.localScale = new Vector3(0.6f, 0.35f, 0.45f);
            ApplyMat(bipod, baseMat);

            // Pitching barrel pivot
            GameObject pitchObj = new GameObject("MortarBarrelPitch");
            pitchObj.transform.SetParent(turretYawPivot, false);
            pitchObj.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            pitchObj.transform.localRotation = Quaternion.Euler(-60f, 0f, 0f);
            barrelPitchPivot = pitchObj.transform;

            GameObject tube = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tube.name = "MortarTube";
            Destroy(tube.GetComponent<Collider>());
            tube.transform.SetParent(barrelPitchPivot, false);
            tube.transform.localPosition = new Vector3(0f, 0f, 0.72f);
            tube.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            tube.transform.localScale = new Vector3(0.32f, 0.85f, 0.32f);
            ApplyMat(tube, barrelMat);

            // Arcing shell visual (world-positioned during flight)
            GameObject shellObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            shellObj.name = "MortarShellVisual";
            Destroy(shellObj.GetComponent<Collider>());
            shellObj.transform.SetParent(transform, false);
            shellObj.transform.localScale = new Vector3(0.32f, 0.45f, 0.32f);
            ApplyMat(shellObj, shellMat);
            shellObj.SetActive(false);
            shellVisual = shellObj.transform;

            // Ground overlays
            rangeLineMat = new Material(lineShader);
            SetMatColor(rangeLineMat, settings != null ? settings.rangeRingColor : new Color(1f, 0.85f, 0.25f, 0.55f));
            aimLineMat = new Material(lineShader);
            SetMatColor(aimLineMat, settings != null ? settings.aimReadyColor : new Color(0.25f, 0.95f, 0.45f, 0.9f));
            warningLineMat = new Material(lineShader);
            SetMatColor(warningLineMat, settings != null ? settings.warningColor : new Color(0.95f, 0.2f, 0.15f, 0.95f));

            minRingLine = CreateRingLine("MortarMinRing", rangeLineMat, 0.18f);
            maxRingLine = CreateRingLine("MortarMaxRing", rangeLineMat, 0.22f);
            aimReticleLine = CreateRingLine("MortarAimReticle", aimLineMat, 0.22f);
            warningRingLine = CreateRingLine("MortarWarningRing", warningLineMat, 0.24f);

            SetLocalOverlaysVisible(false);
            warningRingLine.enabled = false;
        }

        private LineRenderer CreateRingLine(string objName, Material mat, float width)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.widthMultiplier = width;
            lr.material = mat;
            return lr;
        }

        private void UpdateRangeRingGeometry(Vector3 anchor)
        {
            Vector3 groundCenter = new Vector3(anchor.x, 0.25f, anchor.z);
            if (minRingLine != null) UpdateCircleLine(minRingLine, groundCenter, MinRange, 64);
            if (maxRingLine != null) UpdateCircleLine(maxRingLine, groundCenter, MaxRange, 72);
        }

        private static void UpdateCircleLine(LineRenderer lr, Vector3 center, float radius, int segments)
        {
            if (lr == null) return;
            lr.positionCount = segments;
            float step = Mathf.PI * 2f / segments;
            for (int i = 0; i < segments; i++)
            {
                float a = i * step;
                lr.SetPosition(i, new Vector3(center.x + Mathf.Cos(a) * radius, center.y, center.z + Mathf.Sin(a) * radius));
            }
        }

        private void SetLocalOverlaysVisible(bool visible)
        {
            if (minRingLine != null) minRingLine.enabled = visible;
            if (maxRingLine != null) maxRingLine.enabled = visible;
            if (aimReticleLine != null) aimReticleLine.enabled = visible;
        }

        private static void ApplyMat(GameObject go, Material mat)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null)
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        private static void SetMatColor(Material mat, Color col)
        {
            if (mat == null) return;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            else mat.color = col;
        }

        private void OnDisable()
        {
            FlagBandits.UI.HudEvents.ClearPrompt(GetInstanceID());
        }

        private void OnGUI()
        {
            if (FlagBandits.UI.HudEvents.IsGameHudActive) return;
            if (!isLocalPromptActive || string.IsNullOrEmpty(localPromptText)) return;

            var style = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };

            float w = isLocalOperating ? 440f : 270f;
            float h = 32f;
            float y = isLocalOperating ? Screen.height * 0.80f : Screen.height * 0.54f;
            GUI.Box(new Rect((Screen.width - w) * 0.5f, y, w, h), localPromptText, style);
        }
    }
}
