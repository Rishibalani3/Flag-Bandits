using UnityEngine;
using Fusion;

namespace FlagBandits.Network
{
    /// <summary>
    /// Networked wrapper for the Health system. Syncs health state via [Networked] properties.
    /// State Authority (the player's owner) processes damage; other clients see the results.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class NetworkHealth : NetworkBehaviour, Combat.IDamageable
    {
        [Header("Settings")]
        [SerializeField] private Combat.HealthSettings settings;

        // ---- Networked State ----
        [Networked] public float CurrentHealth { get; set; }
        [Networked] public NetworkBool IsDead { get; set; }

        // ---- Events (fired on ALL clients via OnChanged) ----
        public event System.Action<float, float> OnHealthChanged;   // current, max
        public event System.Action<Vector3> OnDeath;                // death position
        public event System.Action OnRespawned;
        public event System.Action<Vector3, float> OnLocalDamagedFrom;

        public float MaxHealth => settings != null ? settings.maxHealth : 100f;
        public float RespawnDelay => settings != null ? settings.respawnDelay : 3f;
        public string LastAttackerName { get; private set; }
        public string LastAttackerWeapon { get; private set; }
        public Gameplay.Team LastAttackerTeam { get; private set; }

        private const float FallDamage = 9999f;

        private NetworkPlayer networkPlayer;
        private float lastDamageTime;

        // Owner only: the last enemy who hurt this player, for kills by knocking someone off the map
        private NetworkId lastEnemyId;
        private Gameplay.Team lastEnemyTeam;
        private float lastEnemyHitTime;

        private void Awake()
        {
            networkPlayer = GetComponent<NetworkPlayer>();
        }

        public bool IsFriendlyFire(Gameplay.Team attackerTeam)
        {
            return attackerTeam != Gameplay.Team.None && networkPlayer != null && networkPlayer.PlayerTeam == attackerTeam;
        }

        public override void Spawned()
        {
            if (HasStateAuthority)
            {
                CurrentHealth = MaxHealth;
                IsDead = false;
                lastDamageTime = CurrentSimulationTime();
            }
            cachedHealth = CurrentHealth;
            cachedIsDead = IsDead;
            OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || IsDead || settings == null || !settings.enableRegen) return;
            if (CurrentHealth >= MaxHealth) return;

            float delay = Mathf.Max(0f, settings.regenDelaySeconds);
            if (CurrentSimulationTime() - lastDamageTime < delay) return;

            float rate = Mathf.Max(0f, settings.regenRatePerSecond);
            if (networkPlayer != null && networkPlayer.IsCarryingFlag)
            {
                rate *= Mathf.Clamp01(settings.flagCarrierRegenMultiplier);
            }

            if (rate <= 0f) return;
            CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + rate * Runner.DeltaTime);
        }

        private float CurrentSimulationTime()
        {
            return (Runner != null && Runner.IsRunning) ? Runner.SimulationTime : Time.time;
        }

        // --- Networked property change detection ---
        // Fusion 2 Shared Mode: we detect changes in Render() by comparing
        // against locally cached values, since Changed<T> is not available.
        private float cachedHealth;
        private bool cachedIsDead;

        public override void Render()
        {
            if (Mathf.Abs(CurrentHealth - cachedHealth) > 0.01f)
            {
                cachedHealth = CurrentHealth;
                OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
            }

            if ((bool)IsDead != cachedIsDead)
            {
                bool wasDead = cachedIsDead;
                cachedIsDead = IsDead;

                if (IsDead)
                {
                    OnDeath?.Invoke(transform.position);
                }
                else if (wasDead)
                {
                    OnRespawned?.Invoke();
                }
            }
        }

        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal)
        {
            if (HasStateAuthority)
            {
                ApplyDamage(amount);
            }
        }

        /// <summary>
        /// Called by the VICTIM'S client to apply validated damage.
        /// Only the State Authority (owner) can modify [Networked] state.
        /// </summary>
        public void ApplyDamage(
            float amount,
            Vector3 shooterPos = default,
            Gameplay.Team attackerTeam = Gameplay.Team.None,
            NetworkId attackerId = default,
            string weaponLabel = null,
            string attackerName = null)
        {
            if (!HasStateAuthority) return;
            if (IsDead) return;
            if (settings != null && settings.isInvulnerable) return;

            string killerName = string.IsNullOrEmpty(attackerName) ? ResolveAttackerName(attackerId, attackerTeam) : attackerName;
            string weaponName = string.IsNullOrEmpty(weaponLabel) ? "Weapon" : weaponLabel;
            LastAttackerTeam = attackerTeam;
            LastAttackerName = killerName;
            LastAttackerWeapon = weaponName;
            if (attackerId.IsValid && attackerTeam != Gameplay.Team.None && !IsFriendlyFire(attackerTeam))
            {
                lastEnemyId = attackerId;
                lastEnemyTeam = attackerTeam;
                lastEnemyHitTime = CurrentSimulationTime();
            }

            if (shooterPos != default)
            {
                OnLocalDamagedFrom?.Invoke(shooterPos, amount);
                if (networkPlayer != null && !networkPlayer.IsBot)
                {
                    float shake = Mathf.Clamp(amount / 120f, 0.08f, 0.28f);
                    FlagBandits.Player.ThirdPersonCamera.AddShake(shake, 0.14f);
                }
            }

            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            lastDamageTime = CurrentSimulationTime();

            if (CurrentHealth <= 0f)
            {
                IsDead = true;
                if (Object != null && Object.IsValid && Runner != null && Runner.IsRunning)
                {
                    Gameplay.Team victimTeam = networkPlayer != null ? networkPlayer.PlayerTeam : Gameplay.Team.None;
                    string victimName = networkPlayer != null ? networkPlayer.DisplayName : gameObject.name;
                    ReportDeathStats(attackerId);
                    RPC_BroadcastKill(attackerId, attackerTeam, killerName, weaponName, Object.Id, victimTeam, victimName);
                }
            }
        }

        /// <summary>
        /// Damage from the map itself, such as the train. Nobody gets points, and the kill feed shows hazardName.
        /// Call it on the victim's client.
        /// </summary>
        public void ApplyHazardDamage(float amount, Vector3 source, string hazardName, string label)
        {
            ApplyDamage(amount, source, weaponLabel: label, attackerName: hazardName);
        }

        /// <summary>
        /// The player fell off the map. An enemy who hurt them shortly before gets the kill, otherwise nobody does.
        /// Call it on the victim's client.
        /// </summary>
        public void ApplyFallDeath(Gameplay.MapRules rules)
        {
            bool wasKnockedOff = lastEnemyId.IsValid
                && CurrentSimulationTime() - lastEnemyHitTime <= rules.knockoutCreditSeconds
                && NetworkPlayer.TryGetPlayer(lastEnemyId, out _);

            if (wasKnockedOff) ApplyDamage(FallDamage, default, lastEnemyTeam, lastEnemyId, rules.fallLabel);
            else ApplyHazardDamage(FallDamage, default, rules.fallKillerName, rules.fallLabel);
        }

        private void ReportDeathStats(NetworkId attackerId)
        {
            if (networkPlayer == null) return;
            Gameplay.PlayerStats.Report(networkPlayer, Gameplay.StatEvent.Death);

            if (!attackerId.IsValid || attackerId == Object.Id || !NetworkPlayer.TryGetPlayer(attackerId, out var killer)) return;
            bool wasCarrying = Gameplay.NetworkFlag.IsPlayerCarryingAnyFlag(networkPlayer);
            Gameplay.PlayerStats.Report(killer, wasCarrying ? Gameplay.StatEvent.CarrierKill : Gameplay.StatEvent.Kill);
        }

        private string ResolveAttackerName(NetworkId attackerId, Gameplay.Team attackerTeam)
        {
            if (attackerId.IsValid && NetworkPlayer.TryGetPlayer(attackerId, out var attacker) && attacker != null)
            {
                return attacker.DisplayName;
            }
            if (attackerTeam == Gameplay.Team.None) return "Self";
            return attackerTeam == Gameplay.Team.TeamA ? "Blue" : "Red";
        }

        /// <summary>
        /// Called on the victim's client when receiving a damage RPC from a shooter.
        /// Validates the hit before applying damage.
        /// </summary>
        public void ValidateAndApplyDamage(
            float damage,
            Vector3 shooterPos,
            float maxRange,
            Gameplay.Team attackerTeam = Gameplay.Team.None,
            NetworkId attackerId = default,
            string weaponLabel = null)
        {
            if (!HasStateAuthority) return;
            if (IsDead) return;

            // Validation: check range
            float distance = Vector3.Distance(transform.position, shooterPos);
            if (distance > maxRange * 1.2f) // 20% tolerance for lag
            {
                Debug.LogWarning($"[NetworkHealth] Rejected damage from {distance:F1}m (max {maxRange}m)");
                return;
            }

            // Validation: check line of sight
            Vector3 dirToShooter = (shooterPos - transform.position).normalized;
            if (Physics.Raycast(transform.position + Vector3.up, dirToShooter, distance, LayerMask.GetMask("Default")))
            {
                // Something blocks LoS — but could be the shooter's own collider, so be lenient
                // For MVP, just apply the damage. Stricter validation in Phase 9.
            }

            ApplyDamage(damage, shooterPos, attackerTeam, attackerId, weaponLabel);
        }

        /// <summary>
        /// Respawn: reset health. Only State Authority can call.
        /// </summary>
        public void Respawn()
        {
            if (!HasStateAuthority) return;

            LastAttackerName = null;
            LastAttackerWeapon = null;
            LastAttackerTeam = Gameplay.Team.None;
            lastEnemyId = default;
            CurrentHealth = MaxHealth;
            IsDead = false;
            lastDamageTime = CurrentSimulationTime();
        }

        public void SetSettings(Combat.HealthSettings newSettings)
        {
            settings = newSettings;
        }

        // ---- RPC: Shooter → Victim ----

        /// <summary>
        /// Called by the shooter's client. Executes on the victim's State Authority.
        /// Validates and applies damage. Pass Team.None for self-damage.
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ReceiveDamage(float damage, Vector3 shooterPos, float maxRange, Gameplay.Team attackerTeam)
        {
            if (IsFriendlyFire(attackerTeam)) return;
            ValidateAndApplyDamage(damage, shooterPos, maxRange, attackerTeam);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ReceiveAttributedDamage(
            float damage,
            Vector3 shooterPos,
            float maxRange,
            Gameplay.Team attackerTeam,
            NetworkId attackerId,
            NetworkString<_16> weaponLabel)
        {
            if (IsFriendlyFire(attackerTeam)) return;
            damage *= Vehicles.NetworkBuggy.GetShotDamageShare(networkPlayer);
            ValidateAndApplyDamage(damage, shooterPos, maxRange, attackerTeam, attackerId, weaponLabel.ToString());
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_BroadcastKill(
            NetworkId killerId,
            Gameplay.Team killerTeam,
            NetworkString<_16> killerName,
            NetworkString<_16> weaponName,
            NetworkId victimId,
            Gameplay.Team victimTeam,
            NetworkString<_16> victimName)
        {
            FlagBandits.UI.HudEvents.NotifyKill(new FlagBandits.UI.KillEventInfo
            {
                KillerRawId = (int)killerId.Raw,
                KillerTeam = killerTeam,
                KillerName = killerName.ToString(),
                WeaponName = weaponName.ToString(),
                VictimRawId = (int)victimId.Raw,
                VictimTeam = victimTeam,
                VictimName = victimName.ToString()
            });

            NetworkPlayer local = NetworkPlayer.LocalHumanPlayer;
            if (killerId.IsValid
                && local != null
                && local.Object != null
                && local.Object.IsValid
                && local.Object.Id == killerId
                && victimId != killerId)
            {
                FlagBandits.UI.CrosshairUI.TriggerKillMarker();
            }
        }
    }
}
