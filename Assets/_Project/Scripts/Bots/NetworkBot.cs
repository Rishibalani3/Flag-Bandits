using UnityEngine;
using Fusion;
using FlagBandits.Economy;
using FlagBandits.Gameplay;
using FlagBandits.Network;
using FlagBandits.Vehicles;

namespace FlagBandits.Bots
{
    /// <summary>
    /// Bot lifecycle, owned by the Master Client: think, fight, move, die, respawn, reset between rounds.
    /// Everything needed to carry on is networked, so a new Master Client can take over mid-match.
    /// Its presence on a prefab is what marks a NetworkPlayer as a bot.
    /// </summary>
    [RequireComponent(typeof(NetworkPlayer))]
    [RequireComponent(typeof(NetworkHealth))]
    [RequireComponent(typeof(BotMotor))]
    [RequireComponent(typeof(BotBrain))]
    [RequireComponent(typeof(BotCombat))]
    [RequireComponent(typeof(BotLoadout))]
    [RequireComponent(typeof(BotPassenger))]
    [RequireComponent(typeof(BotGunner))]
    [RequireComponent(typeof(VehicleRider))]
    public class NetworkBot : NetworkBehaviour
    {
        // Move to spawn slightly before IsDead clears, so nobody sees the bot alive at its death spot.
        private const float RespawnTeleportLeadTime = 0.25f;
        private const string LostLabel = "Got lost"; // kill feed

        [SerializeField] private BotSettings settings;

        [Networked] public int BotIndex { get; set; }
        [Networked] private TickTimer RespawnTimer { get; set; }
        [Networked] private NetworkBool MovedToSpawn { get; set; }
        [Networked] private int HandledRound { get; set; }

        private NetworkPlayer player;
        private NetworkHealth health;
        private NetworkTransform networkTransform;
        private BotMotor motor;
        private BotBrain brain;
        private BotCombat combat;
        private BotLoadout loadout;
        private BotPassenger passenger;
        private BotGunner gunner;
        private VehicleRider rider;
        private readonly BotDodge dodge = new BotDodge();
        private float nextThinkTime;
        private bool hasGoal;
        private BotGoal goal;
        private float lostTime;

        private bool wasDead; // remembered, because other clients can't read the health any more when the bot goes

        /// <summary>Attack or defend. Only up to date on the Master Client.</summary>
        public BotRole Role { get; private set; }

        private void Awake()
        {
            player = GetComponent<NetworkPlayer>();
            health = GetComponent<NetworkHealth>();
            networkTransform = GetComponent<NetworkTransform>();
            motor = GetComponent<BotMotor>();
            brain = GetComponent<BotBrain>();
            combat = GetComponent<BotCombat>();
            loadout = GetComponent<BotLoadout>();
            passenger = GetComponent<BotPassenger>();
            gunner = GetComponent<BotGunner>();
            rider = GetComponent<VehicleRider>();
        }

        public override void Spawned()
        {
            gameObject.name = $"Bot {BotIndex + 1} ({player.PlayerTeam})";
            if (HasStateAuthority && player != null)
            {
                player.SetPlayerName($"Bot {BotIndex + 1}");
                player.SetCosmetics(EconomyService.PickBotLoadout());
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            motor.Deactivate();
            if (!wasDead && IsMatchRunning(runner)) BotLeavePuff.Play(transform.position);
        }

        // False when the whole room closes, so leaving it does not show ten puffs.
        private static bool IsMatchRunning(NetworkRunner runner)
        {
            if (runner == null || !runner.IsRunning || runner.IsShutdown) return false;
            var match = NetworkMatchManager.Instance;
            return match != null && match.Object != null && match.Object.IsValid && match.State == MatchState.Playing;
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            var match = NetworkMatchManager.Instance;
            if (match != null && match.Object != null && match.Object.IsValid)
            {
                if (HandledRound == 0)
                {
                    HandledRound = match.MatchRound;
                }
                else if (HandledRound != match.MatchRound)
                {
                    HandledRound = match.MatchRound;
                    MoveToSpawn();
                    Revive();
                }

                if (match.State == MatchState.Ended)
                {
                    StandDown();
                    return;
                }
            }

            if (health.IsDead)
            {
                TickDead();
                return;
            }

            bool isCarrying = NetworkFlag.IsPlayerCarryingAnyFlag(player);
            if (rider.TickRide())
            {
                motor.Deactivate();
                if (!health.IsDead && NetworkBuggy.TryGetRide(player, out NetworkBuggy ride, out _)) TickRiding(ride, isCarrying);
                return;
            }
            if (!TryStandOnNavMesh(isCarrying)) return;

            Think();
            combat.Tick(settings, Runner.DeltaTime, canFight: !motor.IsTraversingLink, isCarrying);

            // Carriers shoot while running home; everyone else stops to fight.
            if (!isCarrying && combat.TryGetStrafeGoal(settings, goal, out Vector3 strafeGoal)) motor.SetGoal(strafeGoal);
            else if (hasGoal) motor.SetGoal(goal.Position);
            else motor.Stop();

            Vector3? sidestep = null;
            if (!motor.IsTraversingLink && dodge.TryGetDirection(player, motor, settings, out Vector3 aside)) sidestep = aside;
            motor.Tick(Runner.DeltaTime, isCarrying, GetFaceDirection(), sidestep);
        }

        // A buggy can leave a bot where nobody can walk, for example on the train track. Then it starts over at its base.
        private bool TryStandOnNavMesh(bool isCarrying)
        {
            if (motor.Activate(settings))
            {
                lostTime = 0f;
                return true;
            }

            lostTime += Runner.DeltaTime;
            if (lostTime < settings.lostSeconds) return false;
            lostTime = 0f;
            Debug.LogWarning($"[NetworkBot] {name} has no NavMesh nearby at {transform.position}, moved to its base.");
            // Dying drops the flag here. Moving home with it would score.
            if (isCarrying) health.ApplyHazardDamage(health.MaxHealth, transform.position, LostLabel, LostLabel);
            else MoveToSpawn();
            return false;
        }

        // The buggy moves the bot. It only shoots, and gets out when it has something to do on foot.
        private void TickRiding(NetworkBuggy ride, bool isCarrying)
        {
            hasGoal = false;
            passenger.TickRide(ride, isCarrying, settings);
            if (!isCarrying)
            {
                combat.ClearTarget();
                gunner.Tick(ride, settings, Runner.DeltaTime);
                return;
            }

            // Flag carriers leave the mounted gun alone and use their own weapon, like human carriers.
            gunner.Clear();
            combat.Tick(settings, Runner.DeltaTime, canFight: true, isCarrying);
            Vector3 facing = combat.HasTarget ? combat.AimDirection : ride.transform.forward;
            facing.y = 0f;
            if (facing.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(facing);
        }

        // Null = face the way it runs.
        private Vector3? GetFaceDirection()
        {
            if (combat.HasTarget) return combat.AimDirection;
            if (hasGoal && !motor.IsMoving && goal.WatchDirection != Vector3.zero) return goal.WatchDirection;
            return null;
        }

        private void StandDown()
        {
            motor.Stop();
            combat.ClearTarget();
            gunner.Clear();
            brain.ResetPlans();
            hasGoal = false;
        }

        public override void Render()
        {
            if (!HasStateAuthority) motor.Deactivate();
            wasDead = health.IsDead;
        }

        private void Think()
        {
            if (Time.time < nextThinkTime) return;
            nextThinkTime = Time.time + settings.thinkInterval;
            Role = BotRoles.GetRole(this, player.PlayerTeam, settings);
            TakeNearbyPickups();
            hasGoal = brain.TryChooseGoal(player, Role, loadout, settings, out goal);
        }

        private void TakeNearbyPickups()
        {
            foreach (var pickup in NetworkPickup.ActivePickups)
            {
                if (!loadout.NeedsWeapon(settings)) return;
                if (BotPickupFinder.IsAvailable(pickup) && pickup.TryTakeForBot(player)) loadout.Grant(pickup.Kind, pickup.DroppedAmmo);
            }
        }

        private void TickDead()
        {
            if (!RespawnTimer.IsRunning)
            {
                StandDown();
                if (loadout.TryGetDroppable(out PickupType kind, out int ammo))
                {
                    WeaponDrops.SpawnFromMaster(Runner, kind, ammo, transform.position);
                }
                MovedToSpawn = false;
                RespawnTimer = TickTimer.CreateFromSeconds(Runner, health.RespawnDelay);
                return;
            }

            if (!MovedToSpawn && (RespawnTimer.RemainingTime(Runner) ?? 0f) <= RespawnTeleportLeadTime)
            {
                MoveToSpawn();
            }

            if (RespawnTimer.Expired(Runner)) Revive();
        }

        private void MoveToSpawn()
        {
            MovedToSpawn = true;
            if (!BotManager.TryGetSpawn(player.PlayerTeam, BotIndex, out Vector3 position, out Quaternion rotation)) return;

            motor.Deactivate();
            rider.ForgetRide();
            transform.SetPositionAndRotation(position, rotation);
            if (networkTransform != null) networkTransform.Teleport(position, rotation);
            motor.Activate(settings);
        }

        private void Revive()
        {
            RespawnTimer = TickTimer.None;
            MovedToSpawn = false;
            nextThinkTime = 0f;
            loadout.ResetLoadout();
            brain.ResetPlans();
            health.Respawn();
        }
    }
}
