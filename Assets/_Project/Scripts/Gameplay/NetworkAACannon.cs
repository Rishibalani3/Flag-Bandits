using System.Collections.Generic;
using UnityEngine;
using Fusion;
using FlagBandits.Network;
using FlagBandits.Player;
using FlagBandits.UI;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// The anti-air cannon on the Donut (docs/design/MAP_SKY_ISLANDS.md, section 6.2). It rarely kills, it makes people
    /// fall: a burst hurts enemies in the air and takes jetpack fuel. Players on the ground are safe.
    /// The Master Client owns the operator, the aim, the shell and the reload. The victim's owner applies a hit.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class NetworkAACannon : NetworkBehaviour
    {
        private const float BodyHalfHeight = 0.5f; // from the body's center to the middle of its round ends
        private const float BodyRadius = 0.5f;
        private const float OperateHeightTolerance = 1f;
        private const int MaxHits = 32;
        private static readonly RaycastHit[] hitBuffer = new RaycastHit[MaxHits];

        public static NetworkAACannon Active { get; private set; }

        [SerializeField] private AACannonSettings settings;

        [Networked] public Vector3 AnchorPosition { get; set; }
        [Networked] public PlayerRef Operator { get; set; }
        [Networked] public float AimYaw { get; set; }
        /// <summary>Degrees above the horizon.</summary>
        [Networked] public float AimPitch { get; set; }
        [Networked] private TickTimer ReloadTimer { get; set; }

        [Networked] public NetworkBool IsShellFlying { get; set; }
        [Networked] public Vector3 ShellDirection { get; set; }
        [Networked] private float ShellRange { get; set; }
        [Networked] private int ShellTick { get; set; }
        [Networked] private Team ShellTeam { get; set; }
        [Networked] private NetworkId ShellGunner { get; set; }

        [Networked] public Vector3 LastBurstPosition { get; set; }
        [Networked] public int BurstCount { get; set; }

        private int lastMatchRound;

        public AACannonSettings Settings => settings;
        public bool IsValid => Object != null && Object.IsValid && Runner != null && Runner.IsRunning;
        public Vector3 PivotPosition => AnchorPosition + Vector3.up * settings.pivotHeight;
        public bool IsOperatedByMe => IsValid && Operator == Runner.LocalPlayer;
        public bool IsReady => ReloadTimer.ExpiredOrNotRunning(Runner) && !IsShellFlying;
        public float ReloadRemainingSeconds => IsValid ? ReloadTimer.RemainingTime(Runner) ?? 0f : 0f;
        public float ReloadProgress01 => settings.reloadSeconds > 0f ? Mathf.Clamp01(1f - ReloadRemainingSeconds / settings.reloadSeconds) : 1f;
        /// <summary>Where the flying shell is drawn.</summary>
        public Vector3 ShellPosition
        {
            get
            {
                float seconds = (float)(Runner.LocalRenderTime - (double)ShellTick * Runner.DeltaTime);
                return PivotPosition + ShellDirection * Mathf.Clamp(seconds * settings.shellSpeed, 0f, ShellRange);
            }
        }

        public void SetSettings(AACannonSettings cannonSettings)
        {
            settings = cannonSettings;
        }

        public override void Spawned()
        {
            Active = this;
            if (HasStateAuthority && AnchorPosition == Vector3.zero) AnchorPosition = transform.position;
            transform.position = AnchorPosition;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (Active == this) Active = null;
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            NetworkMatchManager match = NetworkMatchManager.Instance;
            if (match != null && match.Object != null && match.Object.IsValid)
            {
                if (match.MatchRound != lastMatchRound)
                {
                    lastMatchRound = match.MatchRound;
                    ResetForNewRound();
                }
                if (match.State == MatchState.Ended)
                {
                    Operator = PlayerRef.None;
                    IsShellFlying = false;
                    return;
                }
            }

            if (Operator != PlayerRef.None && !CanStayOperator(Operator)) Operator = PlayerRef.None;
            if (IsShellFlying) TickShell();
        }

        private void ResetForNewRound()
        {
            Operator = PlayerRef.None;
            ReloadTimer = TickTimer.None;
            IsShellFlying = false;
        }

        // ---- Operator ----

        /// <summary>In reach of the cannon. "tolerance" is extra reach for lag.</summary>
        public bool IsInReach(Vector3 playerPosition, float tolerance = 0f)
        {
            return IsNear(playerPosition, settings.interactRadius + tolerance, settings.maxInteractHeightDiff + tolerance);
        }

        private bool CanStayOperator(PlayerRef player)
        {
            return TryGetAbleBody(player, out NetworkPlayer body)
                && IsNear(body.transform.position, settings.maxOperateDistance, settings.maxInteractHeightDiff + OperateHeightTolerance);
        }

        private static bool TryGetAbleBody(PlayerRef player, out NetworkPlayer body)
        {
            return NetworkPlayer.TryGetPlayer(player, out body) && !body.IsDead && !NetworkFlag.IsPlayerCarryingAnyFlag(body);
        }

        private bool IsNear(Vector3 position, float radius, float height)
        {
            Vector3 offset = position - AnchorPosition;
            return Mathf.Abs(offset.y) <= height && offset.x * offset.x + offset.z * offset.z <= radius * radius;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_RequestMount(RpcInfo info = default)
        {
            PlayerRef player = GetSender(info);
            if (Operator != PlayerRef.None || IsMatchOver()) return;
            if (!TryGetAbleBody(player, out NetworkPlayer body) || !IsInReach(body.transform.position, settings.serverRangeTolerance)) return;
            Operator = player;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_RequestExit(RpcInfo info = default)
        {
            if (Operator == GetSender(info)) Operator = PlayerRef.None;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_UpdateAim(float yaw, float pitch, RpcInfo info = default)
        {
            if (Operator == GetSender(info)) SetAim(yaw, pitch);
        }

        private void SetAim(float yaw, float pitch)
        {
            AimYaw = Mathf.Repeat(yaw, 360f);
            AimPitch = Mathf.Clamp(pitch, settings.minPitch, settings.maxPitch);
        }

        private PlayerRef GetSender(RpcInfo info) => info.IsInvokeLocal ? Runner.LocalPlayer : info.Source;

        private static bool IsMatchOver()
        {
            NetworkMatchManager match = NetworkMatchManager.Instance;
            return match != null && match.Object != null && match.Object.IsValid && match.State == MatchState.Ended;
        }

        // ---- Shell ----

        /// <summary>The operator fires at a point. The Master Client keeps it inside the aim limits and the range.</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_RequestFire(Vector3 aimPoint, RpcInfo info = default)
        {
            PlayerRef player = GetSender(info);
            if (Operator != player || !IsReady || IsMatchOver()) return;
            if (!NetworkPlayer.TryGetPlayer(player, out NetworkPlayer gunner)) return;

            Vector3 toTarget = aimPoint - PivotPosition;
            if (toTarget.sqrMagnitude < 0.01f) return;
            float flatDistance = new Vector2(toTarget.x, toTarget.z).magnitude;
            SetAim(Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg, Mathf.Atan2(toTarget.y, flatDistance) * Mathf.Rad2Deg);

            Vector3 direction = Quaternion.Euler(-AimPitch, AimYaw, 0f) * Vector3.forward;
            float range = Mathf.Clamp(toTarget.magnitude, settings.minRange, settings.maxRange);
            if (TryFindObstacle(PivotPosition, direction, range, out float obstacleDistance)) range = obstacleDistance;

            ShellDirection = direction;
            ShellRange = range;
            ShellTick = Runner.Tick;
            ShellTeam = gunner.PlayerTeam;
            ShellGunner = gunner.Object.Id;
            IsShellFlying = true;
            ReloadTimer = TickTimer.CreateFromSeconds(Runner, settings.reloadSeconds);
        }

        private void TickShell()
        {
            float stepLength = settings.shellSpeed * Runner.DeltaTime;
            float flown = (Runner.Tick - ShellTick) * stepLength;

            if (TryFindPassedEnemy(flown - stepLength, Mathf.Min(flown, ShellRange), out float passDistance)) Burst(passDistance);
            else if (flown >= ShellRange) Burst(ShellRange);
        }

        /// <summary>
        /// The first enemy in the air whom the shell passes closely in this step. It bursts at the closest point of
        /// its way, not at the first point in reach, so a well aimed shot does full damage.
        /// </summary>
        private bool TryFindPassedEnemy(float from, float to, out float distance)
        {
            distance = float.MaxValue;
            IReadOnlyList<NetworkPlayer> players = NetworkPlayer.ActivePlayers;
            for (int i = 0; i < players.Count; i++)
            {
                if (!IsEnemyAlive(players[i]) || !players[i].IsAirborne) continue;
                Vector3 toPlayer = players[i].transform.position - PivotPosition;
                float along = Vector3.Dot(toPlayer, ShellDirection);
                if (along <= from || along > to || along < settings.minRange || along >= distance) continue;
                if ((toPlayer - ShellDirection * along).sqrMagnitude <= settings.proximityRadius * settings.proximityRadius) distance = along;
            }
            return distance < float.MaxValue;
        }

        private bool IsEnemyAlive(NetworkPlayer player)
        {
            return player != null && player.Object != null && player.Object.IsValid && !player.IsDead && player.PlayerTeam != ShellTeam;
        }

        private void Burst(float distance)
        {
            Vector3 center = PivotPosition + ShellDirection * distance;
            IsShellFlying = false;
            LastBurstPosition = center;
            BurstCount++;
            if (distance < settings.minRange) return; // hit something right in front of the cannon

            IReadOnlyList<NetworkPlayer> players = NetworkPlayer.ActivePlayers;
            for (int i = 0; i < players.Count; i++)
            {
                NetworkPlayer player = players[i];
                if (!IsEnemyAlive(player) || (!player.IsAirborne && settings.groundedMultiplier <= 0f)) continue;

                float bodyDistance = GetDistanceToBody(center, player.transform.position);
                if (bodyDistance > settings.burstRadius || IsCovered(center, player.transform.position)) continue;
                float damage = Mathf.Lerp(settings.maxDamage, settings.minDamage, bodyDistance / settings.burstRadius);
                RPC_BurstHit(player.Object.Id, damage, center, ShellTeam, ShellGunner);
            }
        }

        private static float GetDistanceToBody(Vector3 point, Vector3 bodyCenter)
        {
            Vector3 offset = point - bodyCenter;
            offset.y -= Mathf.Clamp(offset.y, -BodyHalfHeight, BodyHalfHeight);
            return Mathf.Max(0f, offset.magnitude - BodyRadius);
        }

        private static bool IsCovered(Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            float length = way.magnitude;
            return length > 0.01f && TryFindObstacle(from, way / length, length, out _);
        }

        /// <summary>The nearest thing on a straight way that is not a player.</summary>
        private static bool TryFindObstacle(Vector3 start, Vector3 direction, float length, out float distance)
        {
            distance = float.MaxValue;
            int count = Physics.RaycastNonAlloc(start, direction, hitBuffer, length, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (hitBuffer[i].distance >= distance) continue;
                if (hitBuffer[i].collider.GetComponentInParent<NetworkPlayer>() != null) continue;
                distance = hitBuffer[i].distance;
            }
            return distance < float.MaxValue;
        }

        // ---- Hit ----

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_BurstHit(NetworkId victimId, float damage, Vector3 center, Team gunnerTeam, NetworkId gunnerId)
        {
            if (!NetworkPlayer.TryGetPlayer(victimId, out NetworkPlayer victim)) return;

            NetworkPlayer me = NetworkPlayer.LocalHumanPlayer;
            if (me != null && me.Object != null && me.Object.IsValid && me.Object.Id == gunnerId) CrosshairUI.TriggerHitMarker();

            if (victim.Object.HasStateAuthority) TakeHit(victim, damage, center, gunnerTeam, gunnerId);
        }

        // The victim's owner knows best whether they stand on the ground.
        private void TakeHit(NetworkPlayer victim, float damage, Vector3 center, Team gunnerTeam, NetworkId gunnerId)
        {
            bool isInAir = victim.TryGetComponent(out PlayerMovement movement) ? !movement.IsGrounded : victim.IsAirborne;
            float share = isInAir ? 1f : settings.groundedMultiplier;
            if (share <= 0f || victim.IsDead) return;

            PlayerJetpack jetpack = PlayerJetpack.Local;
            if (jetpack != null && jetpack.gameObject == victim.gameObject)
            {
                bool isCarrier = NetworkFlag.IsPlayerCarryingAnyFlag(victim);
                jetpack.DrainFuel((isCarrier ? settings.carrierFuelDrain : settings.fuelDrain) * share);
            }
            if (victim.TryGetComponent(out NetworkHealth health)) health.ApplyDamage(damage * share, center, gunnerTeam, gunnerId, settings.killLabel);
        }
    }
}
