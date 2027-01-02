using System.Collections.Generic;
using UnityEngine;
using FlagBandits.Combat;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.Bots
{
    /// <summary>
    /// Spots enemies, aims with human-like delay and error, and fires the best gun the bot carries.
    /// Runs only on the client that owns the bot (the Master Client).
    /// </summary>
    [RequireComponent(typeof(NetworkShooter))]
    [RequireComponent(typeof(BotLoadout))]
    public class BotCombat : MonoBehaviour
    {
        // Offsets from the body center (the transform origin).
        private static readonly Vector3 EyeOffset = new Vector3(0f, 0.5f, 0f);
        private static readonly Vector3 AimOffset = new Vector3(0f, 0.3f, 0f);
        private static readonly Vector3 MuzzleLocalOffset = new Vector3(0.42f, 0.25f, 0.8f);

        private NetworkPlayer self;
        private NetworkHealth health;
        private NetworkShooter shooter;
        private BotLoadout loadout;
        private WeaponSettings weapon;
        private readonly Dictionary<NetworkHealth, float> damageByVictim = new Dictionary<NetworkHealth, float>();
        private readonly System.Random rng = new System.Random();

        private NetworkPlayer target;
        private Vector3 aimPoint;
        private Vector3 targetLastPosition;
        private Vector3 targetVelocity;
        private float trackedTime;
        private float lastSeenTime;
        private float nextScanTime;
        private float nextShotTime;

        private float lastHealth;
        private float alertUntil;

        private float strafeSide = 1f;
        private float nextStrafeSwitchTime;

        public bool HasTarget => target != null;
        /// <summary>How fast the gun in hand lets the bot run. 1 = full speed.</summary>
        public float MoveSpeedFactor => weapon != null ? weapon.moveSpeedFactor : 1f;

        /// <summary>In a fight: it has a target or was just hurt.</summary>
        public bool IsBusy => HasTarget || Time.time < alertUntil;

        /// <summary>Flat direction the bot should face while fighting.</summary>
        public Vector3 AimDirection => aimPoint - transform.position;

        private void Awake()
        {
            self = GetComponent<NetworkPlayer>();
            health = GetComponent<NetworkHealth>();
            shooter = GetComponent<NetworkShooter>();
            loadout = GetComponent<BotLoadout>();
        }

        private void OnEnable() => health.OnHealthChanged += HandleHealthChanged;
        private void OnDisable() => health.OnHealthChanged -= HandleHealthChanged;

        public void ClearTarget()
        {
            target = null;
            trackedTime = 0f;
        }

        /// <summary>Advances combat by one network tick.</summary>
        public void Tick(BotSettings settings, float deltaTime, bool canFight, bool isCarryingFlag)
        {
            SelectWeapon(settings, isCarryingFlag);
            if (!canFight || weapon == null)
            {
                ClearTarget();
                return;
            }

            if (Time.time >= nextScanTime)
            {
                nextScanTime = Time.time + settings.scanInterval;
                Scan(settings);
            }

            if (!IsValidEnemy(target))
            {
                ClearTarget();
                return;
            }

            // The aim point trails the target, so moving enemies are harder to hit.
            Vector3 wanted = target.transform.position + AimOffset;
            aimPoint = Vector3.Lerp(aimPoint, wanted, 1f - Mathf.Exp(-settings.aimTrackingSpeed * deltaTime));
            trackedTime += deltaTime;
            TrackTargetVelocity(deltaTime);

            if (trackedTime >= settings.reactionSeconds * GetHandicap(settings) && Time.time >= nextShotTime)
            {
                // Right after losing sight, keep aiming but hold fire.
                if (CanSee(target, settings.sightRange)) Fire(settings);
            }
        }

        /// <summary>
        /// Circles the target at a comfortable range instead of running straight past it.
        /// Returns false when the bot should keep heading for its objective.
        /// </summary>
        public bool TryGetStrafeGoal(BotSettings settings, BotGoal botGoal, out Vector3 goal)
        {
            Vector3 objective = botGoal.Position;
            goal = objective;
            if (target == null) return false;

            Vector3 fromTarget = transform.position - target.transform.position;
            if (fromTarget.magnitude > settings.strafeRange) return false;

            // Escorts let distant enemies go (they still shoot at them) and stay with the carrier.
            NetworkPlayer carrier = botGoal.EscortedCarrier;
            if (carrier != null && Vector3.Distance(carrier.transform.position, target.transform.position) > settings.escortFightRadius) return false;

            bool objectiveIsClose = (objective - transform.position).sqrMagnitude < settings.objectiveFocusDistance * settings.objectiveFocusDistance;
            bool objectiveIsTarget = (objective - target.transform.position).sqrMagnitude < 4f;
            if (botGoal.IsUrgent && objectiveIsClose && !objectiveIsTarget) return false;

            if (Time.time >= nextStrafeSwitchTime)
            {
                nextStrafeSwitchTime = Time.time + Random.Range(settings.strafeSwitchMinSeconds, settings.strafeSwitchMaxSeconds);
                strafeSide = Random.value < 0.5f ? -1f : 1f;
            }

            fromTarget.y = 0f;
            if (fromTarget.sqrMagnitude < 0.01f) fromTarget = transform.right;
            Vector3 orbit = Quaternion.Euler(0f, strafeSide * settings.strafeArcDegrees, 0f) * fromTarget.normalized;
            bool hasShotgun = weapon != null && weapon.weaponType == WeaponType.Shotgun;
            goal = target.transform.position + orbit * (hasShotgun ? settings.shotgunFightDistance : settings.preferredFightDistance);
            if (carrier != null)
            {
                Vector3 carrierPosition = carrier.transform.position;
                goal = carrierPosition + Vector3.ClampMagnitude(goal - carrierPosition, settings.escortLeash);
            }
            return true;
        }

        private void SelectWeapon(BotSettings settings, bool isCarryingFlag)
        {
            // With nobody to shoot, hold the special gun so others can see what the bot has.
            float distance = target != null ? Vector3.Distance(transform.position, target.transform.position) : 0f;
            weapon = loadout.ChooseWeapon(distance, isCarryingFlag, settings);
            if (weapon != null && shooter.EquippedWeapon != weapon.weaponType) shooter.SetEquippedWeapon(weapon.weaponType);
        }

        private void Scan(BotSettings settings)
        {
            if (IsValidEnemy(target) && CanSee(target, settings.sightRange))
            {
                lastSeenTime = Time.time;
                return;
            }

            NetworkPlayer best = null;
            float bestScore = float.MaxValue;
            foreach (var candidate in NetworkPlayer.ActivePlayers)
            {
                if (!IsValidEnemy(candidate) || !IsNoticeable(candidate, settings)) continue;

                float score = Vector3.Distance(transform.position, candidate.transform.position);
                if (candidate.IsCarryingFlag && !BotRoles.HasTeamwork(candidate.PlayerTeam, settings)) score -= settings.carrierPriorityBonus;
                if (score >= bestScore || !CanSee(candidate, settings.sightRange)) continue;

                best = candidate;
                bestScore = score;
            }

            if (best != null)
            {
                target = best;
                trackedTime = 0f;
                lastSeenTime = Time.time;
                aimPoint = best.transform.position + AimOffset;
                targetLastPosition = best.transform.position;
                targetVelocity = Vector3.zero;
            }
            else if (Time.time - lastSeenTime > settings.targetMemorySeconds)
            {
                ClearTarget();
            }
        }

        // Measured from positions, because remote humans do not share their velocity.
        private void TrackTargetVelocity(float deltaTime)
        {
            Vector3 position = target.transform.position;
            Vector3 measured = (position - targetLastPosition) / Mathf.Max(0.001f, deltaTime);
            targetVelocity = Vector3.Lerp(targetVelocity, measured, 1f - Mathf.Exp(-VelocitySmoothing * deltaTime));
            targetLastPosition = position;
        }

        private bool IsTargetRunningWithFlag(BotSettings settings)
        {
            return target.IsCarryingFlag
                && targetVelocity.magnitude >= settings.movingCarrierMinSpeed
                && BotRoles.HasTeamwork(target.PlayerTeam, settings);
        }

        private bool IsValidEnemy(NetworkPlayer candidate)
        {
            return candidate != null
                && candidate.Object != null
                && candidate.Object.IsValid
                && !candidate.IsDead
                && candidate.PlayerTeam != Team.None
                && candidate.PlayerTeam != self.PlayerTeam;
        }

        // In front of the bot, close enough to hear, or anywhere just after being hit.
        private bool IsNoticeable(NetworkPlayer candidate, BotSettings settings)
        {
            if (Time.time < alertUntil) return true;
            Vector3 toCandidate = candidate.transform.position - transform.position;
            if (toCandidate.magnitude <= settings.hearingRange) return true;
            toCandidate.y = 0f;
            return Vector3.Angle(transform.forward, toCandidate) <= settings.fieldOfView * 0.5f;
        }

        // Teammates count as blockers, so bots do not fire into them.
        private bool CanSee(NetworkPlayer candidate, float range)
        {
            Vector3 eye = transform.position + EyeOffset;
            Vector3 toTarget = candidate.transform.position + AimOffset - eye;
            if (toTarget.magnitude > range) return false;
            return FlagBandits.Vehicles.NetworkBuggy.RaycastPastRide(self, eye, toTarget, out RaycastHit hit, range, weapon.hitLayers)
                && (hit.collider.GetComponentInParent<NetworkPlayer>() == candidate || FlagBandits.Vehicles.NetworkBuggy.IsRideOf(candidate, hit.collider));
        }

        private void Fire(BotSettings settings)
        {
            float shotsPerSecond = Mathf.Max(0.1f, weapon.fireRate * settings.fireRateFraction);
            nextShotTime = Time.time + Random.Range(0.8f, 1.3f) / shotsPerSecond;

            float settle = Mathf.Clamp01((trackedTime - settings.reactionSeconds * GetHandicap(settings)) / Mathf.Max(0.01f, settings.aimSettleSeconds));
            float errorDegrees = Mathf.Lerp(settings.aimErrorStart, settings.aimErrorSettled, settle) * GetHandicap(settings);
            if (IsTargetRunningWithFlag(settings)) errorDegrees += settings.movingCarrierAimError;

            Vector3 eye = transform.position + EyeOffset;
            Vector3 aimDirection = PlayerShooter.ApplySpread((aimPoint - eye).normalized, errorDegrees, rng);

            // Other clients redraw the shotgun's pellets from this seed.
            int pellets = Mathf.Max(1, weapon.pelletsPerShot);
            int shotSeed = Random.Range(1, int.MaxValue);
            var pelletRng = new System.Random(shotSeed);
            Vector3 hitPoint = eye + aimDirection * weapon.maxRange;
            damageByVictim.Clear();

            for (int i = 0; i < pellets; i++)
            {
                Vector3 direction = PlayerShooter.ApplySpread(aimDirection, weapon.spreadAngleDegrees, pelletRng);
                bool didHit = FlagBandits.Vehicles.NetworkBuggy.RaycastPastRide(self, eye, direction, out RaycastHit hit, weapon.maxRange, weapon.hitLayers);
                if (pellets == 1) hitPoint = didHit ? hit.point : eye + direction * weapon.maxRange;
                if (!didHit) continue;

                var victim = hit.collider.GetComponentInParent<NetworkHealth>();
                if (victim == null) { FlagBandits.Vehicles.NetworkBuggy.TakeBotShot(self, hit.collider, weapon.EvaluateDamage(hit.distance)); continue; }
                damageByVictim.TryGetValue(victim, out float damage);
                damageByVictim[victim] = damage + weapon.EvaluateDamage(hit.distance);
            }

            foreach (var entry in damageByVictim)
            {
                shooter.SendDamageToVictim(entry.Key, entry.Value, transform.position, weapon.maxRange);
            }

            shooter.OnLocalShot(transform.TransformPoint(MuzzleLocalOffset), hitPoint, weapon.weaponType, shotSeed);
            loadout.ConsumeShot(weapon);
        }

        // Above 1 only for a new player alone with bots. Bots run on that player's own client.
        private static float GetHandicap(BotSettings settings)
        {
            if (MatchHistory.CompletedMatches >= settings.easierFirstMatches) return 1f;

            int humans = 0;
            foreach (var p in NetworkPlayer.ActivePlayers)
            {
                if (p != null && !p.IsBot) humans++;
            }
            return humans <= 1 ? Mathf.Max(1f, settings.easierMultiplier) : 1f;
        }

        private void HandleHealthChanged(float current, float max)
        {
            if (current < lastHealth) alertUntil = Time.time + AlertSeconds;
            lastHealth = current;
        }

        private const float AlertSeconds = 2f;
        private const float VelocitySmoothing = 8f;
    }
}
