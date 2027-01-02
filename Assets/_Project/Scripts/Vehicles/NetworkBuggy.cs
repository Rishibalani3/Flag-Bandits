using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Fusion;
using FlagBandits.Combat;
using FlagBandits.Gameplay;
using FlagBandits.Network;
using FlagBandits.UI;

namespace FlagBandits.Vehicles
{
    /// <summary>
    /// A two-seat buggy. The driver's client owns and drives it; the Master Client owns it while the driver's
    /// seat is empty. The owner decides about seats, health and the return to the bay.
    /// Players follow their seat by themselves (VehicleRider).
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    [RequireComponent(typeof(BoxCollider))]
    public class NetworkBuggy : NetworkBehaviour, IDamageable
    {
        private const float ClaimInterval = 0.5f;
        private const float EnterTolerance = 1.5f; // extra meters, because the owner sees other players a bit late
        private const float ParkedDistance = 2f;
        private const float MinSpeedForBoost = 0.5f; // m/s forwards
        private const float VerticalSmoothing = 0.3f;
        private const string WreckedByShots = "Buggy wreck"; // kill feed

        private static readonly List<NetworkBuggy> activeBuggies = new List<NetworkBuggy>();
        public static IReadOnlyList<NetworkBuggy> ActiveBuggies => activeBuggies;
        private static readonly RaycastHit[] rideHits = new RaycastHit[24];

        [SerializeField] private VehicleSettings settings;
        [SerializeField] private GameObject visual;
        [SerializeField] private GameObject boostFlame;

        [Networked] public NetworkId DriverId { get; set; }
        [Networked] public NetworkId GunnerId { get; set; }
        [Networked] public float Health { get; set; }
        [Networked] public NetworkBool IsWrecked { get; set; }
        /// <summary>Forward speed in m/s, negative in reverse.</summary>
        [Networked] public float Speed { get; set; }
        [Networked] private TickTimer BoostTimer { get; set; }
        [Networked] public Vector3 HomePosition { get; set; }
        [Networked] public float HomeYaw { get; set; }
        /// <summary>Counts down to the return to the bay, after a wreck or when left alone.</summary>
        [Networked] public TickTimer ReturnTimer { get; set; }
        /// <summary>Match round this state belongs to. Seats from an older round don't count.</summary>
        [Networked] public int Round { get; set; }

        // Who destroyed it, so the riders' deaths are credited correctly.
        [Networked] public NetworkId WreckerId { get; set; }
        [Networked] public Team WreckerTeam { get; set; }
        [Networked] public NetworkString<_16> WreckerName { get; set; }
        [Networked] public NetworkString<_16> WreckLabel { get; set; }

        private BoxCollider box;
        private NavMeshObstacle navObstacle;
        private NetworkTransform networkTransform;
        private VehicleMotor motor;
        private float nextClaimTime;
        private bool wasBoosting;
        private bool hasTakenOver;
        private float drawnHeight;
        private float verticalSpeed; // as seen here while someone else owns the buggy

        public VehicleSettings Settings => settings;
        public MountedGun Gun { get; private set; }
        public BuggyGadgets Gadgets { get; private set; }
        public bool IsBoosting => BoostTimer.IsRunning && !BoostTimer.Expired(Runner);
        public bool IsEmpty => !DriverId.IsValid && !GunnerId.IsValid;

        public void Configure(VehicleSettings vehicleSettings, GameObject visualRoot, GameObject flame)
        {
            settings = vehicleSettings;
            visual = visualRoot;
            boostFlame = flame;
        }

        /// <summary>Called by the Master Client while spawning.</summary>
        public void InitializeFromMaster(Vector3 position, float yaw)
        {
            HomePosition = position;
            HomeYaw = yaw;
            Health = settings.maxHealth;
        }

        /// <summary>Finds the buggy a player sits in.</summary>
        public static bool TryGetRide(NetworkPlayer player, out NetworkBuggy ride, out bool isDriver)
        {
            ride = null;
            isDriver = false;
            if (player == null || player.Object == null || !player.Object.IsValid) return false;

            NetworkId id = player.Object.Id;
            for (int i = 0; i < activeBuggies.Count; i++)
            {
                NetworkBuggy buggy = activeBuggies[i];
                if (buggy.DriverId != id && buggy.GunnerId != id) continue;
                if (buggy.Round != GetCurrentRound()) continue;
                ride = buggy;
                isDriver = buggy.DriverId == id;
                return true;
            }
            return false;
        }

        public override void Spawned()
        {
            box = GetComponent<BoxCollider>();
            navObstacle = GetComponent<NavMeshObstacle>();
            networkTransform = GetComponent<NetworkTransform>();
            motor = new VehicleMotor(settings, transform, box);
            Gun = GetComponent<MountedGun>();
            Gadgets = GetComponent<BuggyGadgets>();
            activeBuggies.Add(this);
            if (HasStateAuthority) Round = GetCurrentRound();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            activeBuggies.Remove(this);
        }

        // ---- Owner ----

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            if (!hasTakenOver)
            {
                // Taken over from another client: carry on from where the buggy is and as fast as it rolls.
                hasTakenOver = true;
                motor.TakeOver(Speed, verticalSpeed);
            }

            if (Round != GetCurrentRound())
            {
                ReturnToBay();
                return;
            }

            if (DriverId.IsValid && !IsRiderAlive(DriverId)) DriverId = default;
            if (GunnerId.IsValid && !IsRiderAlive(GunnerId)) GunnerId = default;

            if (ReturnTimer.Expired(Runner))
            {
                ReturnToBay();
                return;
            }
            if (IsWrecked) return;

            UpdateAbandonedTimer();
            Drive();
        }

        private void Drive()
        {
            Vector2 input = Vector2.zero;
            bool canDrive = NetworkMatchManager.Instance == null || NetworkMatchManager.Instance.State == MatchState.Playing;
            if (canDrive && TryGetLocalDriver(out NetworkPlayer driver) && driver.TryGetComponent(out Player.PlayerMovement movement))
            {
                input = movement.ReadDriveInput();
            }

            bool hasFlag = HasFlagAboard();
            float topSpeed = settings.maxSpeed * (hasFlag ? settings.flagSpeedMultiplier : 1f);
            if (UpdateBoost(input.y, hasFlag, topSpeed))
            {
                // Full throttle by itself, so a jump always has the speed it was built for.
                input.y = 1f;
                topSpeed = hasFlag ? settings.flagBoostSpeed : settings.boostSpeed;
            }

            motor.Step(input.y, input.x, topSpeed, Runner.DeltaTime);
            Speed = motor.Speed;
        }

        // Braking or hitting a wall ends a boost early.
        private bool UpdateBoost(float throttle, bool hasFlag, float normalTopSpeed)
        {
            bool isBraking = throttle < 0f;
            if (!isBraking && motor.IsGrounded && motor.Speed > MinSpeedForBoost && BoostPad.IsOnAny(transform.position))
            {
                BoostTimer = TickTimer.CreateFromSeconds(Runner, settings.boostSeconds);
                motor.Boost(hasFlag ? settings.flagBoostSpeed : settings.boostSpeed);
            }
            else if (isBraking || motor.Speed < normalTopSpeed * 0.5f)
            {
                BoostTimer = TickTimer.None;
            }
            return IsBoosting;
        }

        /// <summary>Throws the buggy straight up. Call it on the owner.</summary>
        public void Launch(float upSpeed)
        {
            if (HasStateAuthority && !IsWrecked) motor.Launch(upSpeed);
        }

        /// <summary>An oil slick turns the buggy around once. Call it on the owner.</summary>
        public void SpinOut(float seconds)
        {
            if (HasStateAuthority && !IsWrecked) motor.SpinOut(seconds);
        }

        private void StopMoving()
        {
            motor.Stop();
            Speed = 0f;
            BoostTimer = TickTimer.None;
        }

        private bool TryGetLocalDriver(out NetworkPlayer driver)
        {
            driver = NetworkPlayer.LocalHumanPlayer;
            return driver != null && driver.Object != null && driver.Object.IsValid && driver.Runner == Runner && driver.Object.Id == DriverId;
        }

        public bool HasFlagAboard() => IsCarrying(DriverId) || IsCarrying(GunnerId);

        private static bool IsCarrying(NetworkId rider)
        {
            return rider.IsValid && NetworkPlayer.TryGetPlayer(rider, out var player) && NetworkFlag.IsPlayerCarryingAnyFlag(player);
        }

        private static bool IsRiderAlive(NetworkId rider)
        {
            return NetworkPlayer.TryGetPlayer(rider, out var player) && !player.IsDead;
        }

        private void UpdateAbandonedTimer()
        {
            bool isAbandoned = IsEmpty && (transform.position - HomePosition).sqrMagnitude > ParkedDistance * ParkedDistance;
            if (!isAbandoned) ReturnTimer = TickTimer.None;
            else if (!ReturnTimer.IsRunning) ReturnTimer = TickTimer.CreateFromSeconds(Runner, settings.abandonedReturnSeconds);
        }

        private void ReturnToBay()
        {
            Round = GetCurrentRound();
            DriverId = default;
            GunnerId = default;
            Health = settings.maxHealth;
            IsWrecked = false;
            ReturnTimer = TickTimer.None;
            if (Gadgets != null) Gadgets.Clear();

            Quaternion rotation = Quaternion.Euler(0f, HomeYaw, 0f);
            transform.SetPositionAndRotation(HomePosition, rotation);
            networkTransform.Teleport(HomePosition, rotation);
            StopMoving();
        }

        // ---- Everyone ----

        public override void Render()
        {
            bool isIntact = !IsWrecked;
            if (visual.activeSelf != isIntact) visual.SetActive(isIntact);
            if (box.enabled != isIntact) box.enabled = isIntact;
            if (navObstacle != null && navObstacle.enabled != isIntact) navObstacle.enabled = isIntact;
            ShowBoost(isIntact && IsBoosting);
            if (!HasStateAuthority)
            {
                hasTakenOver = false;
                float height = transform.position.y;
                if (Time.deltaTime > 0f) verticalSpeed = Mathf.Lerp(verticalSpeed, (height - drawnHeight) / Time.deltaTime, VerticalSmoothing);
                drawnHeight = height;
            }

            if (!HasStateAuthority && ShouldOwn() && Time.unscaledTime >= nextClaimTime)
            {
                nextClaimTime = Time.unscaledTime + ClaimInterval;
                Object.RequestStateAuthority();
            }
        }

        private void ShowBoost(bool isBoosting)
        {
            if (isBoosting == wasBoosting) return;
            wasBoosting = isBoosting;
            boostFlame.SetActive(isBoosting);
            NetworkPlayer local = NetworkPlayer.LocalHumanPlayer;
            if (isBoosting && TryGetRide(local, out NetworkBuggy ride, out _) && ride == this) UISoundEffects.PlayBoost();
        }

        // The driver, or the Master Client when nobody drives (also after the driver left the game).
        private bool ShouldOwn()
        {
            if (TryGetLocalDriver(out _)) return true;
            bool hasDriver = DriverId.IsValid && NetworkPlayer.TryGetPlayer(DriverId, out _);
            return !hasDriver && Runner.IsSharedModeMasterClient;
        }

        public Vector3 GetSeatPosition(bool driver) => transform.TransformPoint(driver ? settings.driverSeat : settings.gunnerSeat);

        /// <summary>Distance from a point to the outside of the body.</summary>
        public float GetDistance(Vector3 point) => Vector3.Distance(point, box.ClosestPoint(point));

        /// <summary>
        /// True when this player could get in now. driverSeat tells which seat they would get. Bots only ride as
        /// gunner, and they make room for a human.
        /// </summary>
        public bool HasSeatFor(NetworkPlayer player, out bool driverSeat)
        {
            driverSeat = !DriverId.IsValid;
            if (IsWrecked || Round != GetCurrentRound() || player == null || player.IsDead) return false;
            if (driverSeat && player.IsBot) return false;
            if (!driverSeat && GunnerId.IsValid && (player.IsBot || !HasBotGunner())) return false;

            Team crew = GetCrewTeam();
            return crew == Team.None || crew == player.PlayerTeam;
        }

        /// <summary>
        /// The crew can be shot but the buggy takes every blast for them. Otherwise one grenade would count twice:
        /// for the buggy and for everyone in it.
        /// </summary>
        public static bool IsShieldedFromBlast(NetworkPlayer player)
        {
            return TryGetRide(player, out NetworkBuggy ride, out _) && !ride.IsWrecked;
        }

        /// <summary>True for the body of someone in a buggy. It doesn't shield the buggy itself from a blast.</summary>
        public static bool IsCrew(Collider collider) => IsShieldedFromBlast(collider.GetComponentInParent<NetworkPlayer>());

        /// <summary>True if this is the buggy the player sits in, or the body of whoever sits beside them.</summary>
        public static bool IsRideOf(NetworkPlayer player, Collider collider)
        {
            if (!TryGetRide(player, out NetworkBuggy ride, out _)) return false;
            if (collider.transform.root == ride.transform) return true;
            return TryGetRide(collider.GetComponentInParent<NetworkPlayer>(), out NetworkBuggy other, out _) && other == ride;
        }

        /// <summary>
        /// Like Physics.Raycast, but whoever sits in a buggy sees and shoots past it and past the person beside them.
        /// </summary>
        public static bool RaycastPastRide(NetworkPlayer shooter, Vector3 start, Vector3 direction, out RaycastHit nearest, float distance, int layers)
        {
            if (!TryGetRide(shooter, out _, out _)) return Physics.Raycast(start, direction, out nearest, distance, layers, QueryTriggerInteraction.Ignore);
            nearest = default;
            float best = float.MaxValue;
            int count = Physics.RaycastNonAlloc(start, direction, rideHits, distance, layers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (rideHits[i].distance >= best || IsRideOf(shooter, rideHits[i].collider)) continue;
                best = rideHits[i].distance;
                nearest = rideHits[i];
            }
            return best < float.MaxValue;
        }

        /// <summary>Share of a knife's damage that arrives, for the number the attacker sees. 0 for an own buggy.</summary>
        public static float GetStabDamageShare(Component target)
        {
            if (target is NetworkBuggy buggy) return buggy.GetCrewTeam() == NetworkPlayer.LocalHumanPlayer.PlayerTeam ? 0f : buggy.settings.smallArmsMultiplier;
            return target != null ? GetShotDamageShare(target.GetComponentInParent<NetworkPlayer>()) : 1f;
        }

        /// <summary>Share of a shot's damage this player takes: less for a driver, all of it for everyone else.</summary>
        public static float GetShotDamageShare(NetworkPlayer player)
        {
            return TryGetRide(player, out NetworkBuggy ride, out bool isDriver) && isDriver ? ride.settings.driverDamageMultiplier : 1f;
        }

        private bool HasBotGunner() => NetworkPlayer.TryGetPlayer(GunnerId, out var gunner) && gunner.IsBot;

        public Team GetCrewTeam()
        {
            if (DriverId.IsValid && NetworkPlayer.TryGetPlayer(DriverId, out var driver)) return driver.PlayerTeam;
            if (GunnerId.IsValid && NetworkPlayer.TryGetPlayer(GunnerId, out var gunner)) return gunner.PlayerTeam;
            return Team.None;
        }

        // ---- Requests to the owner ----

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_RequestSeat(NetworkId riderId)
        {
            if (!NetworkPlayer.TryGetPlayer(riderId, out var player) || TryGetRide(player, out _, out _)) return;
            if (!HasSeatFor(player, out bool driverSeat)) return;
            if (GetDistance(player.transform.position) > settings.enterRadius + EnterTolerance) return;

            if (driverSeat)
            {
                DriverId = riderId;
                StopMoving();
            }
            else
            {
                GunnerId = riderId;
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_LeaveSeat(NetworkId riderId)
        {
            if (DriverId == riderId) DriverId = default;
            if (GunnerId == riderId) GunnerId = default;
        }

        /// <summary>
        /// Grenades call this on the thrower's own client, so the local player is the attacker.
        /// </summary>
        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal)
        {
            TakeShot(amount, false);
        }

        /// <summary>
        /// Same for guns. Weapons of players on foot do less damage to a buggy, a mounted gun does all of it.
        /// Returns the damage done: 0 for a wreck or an own buggy.
        /// </summary>
        public float TakeShot(float amount, bool fromMountedGun) => TakeShotFrom(NetworkPlayer.LocalHumanPlayer, amount, fromMountedGun);

        /// <summary>A bot's bullet hit this collider. Does nothing if it isn't a buggy.</summary>
        public static void TakeBotShot(NetworkPlayer bot, Collider collider, float amount)
        {
            var buggy = collider.GetComponentInParent<NetworkBuggy>();
            if (buggy != null) buggy.TakeShotFrom(bot, amount, false);
        }

        public float TakeShotFrom(NetworkPlayer attacker, float amount, bool fromMountedGun)
        {
            if (IsWrecked || attacker == null || attacker.Object == null || !attacker.Object.IsValid) return 0f;
            if (GetCrewTeam() == attacker.PlayerTeam) return 0f;

            float damage = fromMountedGun ? amount : amount * settings.smallArmsMultiplier;
            RPC_ReceiveDamage(damage, attacker.PlayerTeam, attacker.Object.Id, WreckedByShots);
            return damage;
        }

        /// <summary>
        /// Explosions whose owner isn't the one who fired, such as the mortar. Returns false for a wreck or a
        /// buggy of the attacker's own team. attacker can be null when they have left the game.
        /// </summary>
        public bool TakeBlast(float amount, Team attackerTeam, NetworkPlayer attacker, string label)
        {
            if (IsWrecked || attackerTeam == Team.None || GetCrewTeam() == attackerTeam) return false;
            RPC_ReceiveDamage(amount, attackerTeam, attacker != null ? attacker.Object.Id : default, label);
            return true;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ReceiveDamage(float amount, Team attackerTeam, NetworkId attackerId, NetworkString<_16> label)
        {
            if (GetCrewTeam() == attackerTeam) return;
            ApplyDamage(amount, attackerTeam, attackerId, "", label.ToString());
        }

        /// <summary>Damage from the map, such as the train. Call it on the owner.</summary>
        public void ApplyHazardDamage(float amount, string hazardName, string label)
        {
            ApplyDamage(amount, Team.None, default, hazardName, label);
        }

        private void ApplyDamage(float amount, Team attackerTeam, NetworkId attackerId, string attackerName, string label)
        {
            if (!HasStateAuthority || IsWrecked || amount <= 0f) return;

            Health = Mathf.Max(0f, Health - amount);
            if (Health > 0f) return;

            WreckerId = attackerId;
            WreckerTeam = attackerTeam;
            WreckerName = attackerName;
            WreckLabel = label;
            IsWrecked = true; // the riders see this and die, which also drops the flag
            StopMoving();
            if (Gadgets != null) Gadgets.Clear();
            ReturnTimer = TickTimer.CreateFromSeconds(Runner, settings.respawnSeconds);
        }

        private static int GetCurrentRound()
        {
            var match = NetworkMatchManager.Instance;
            return match != null && match.Object != null && match.Object.IsValid ? match.MatchRound : 0;
        }
    }
}
