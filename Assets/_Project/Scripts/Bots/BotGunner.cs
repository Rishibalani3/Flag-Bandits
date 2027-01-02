using UnityEngine;
using FlagBandits.Combat;
using FlagBandits.Gameplay;
using FlagBandits.Network;
using FlagBandits.Vehicles;

namespace FlagBandits.Bots
{
    /// <summary>
    /// A bot at a buggy's machine gun: picks an enemy on foot or in a buggy, swings the gun over and fires with the
    /// same delay and aim error as on foot. Runs only on the client that owns the bot.
    /// </summary>
    [RequireComponent(typeof(NetworkPlayer))]
    [RequireComponent(typeof(NetworkShooter))]
    public class BotGunner : MonoBehaviour
    {
        private const float OnTargetDegrees = 4f;
        private static readonly Vector3 AimOffset = new Vector3(0f, 0.3f, 0f); // from the body center

        private readonly System.Random rng = new System.Random();
        private readonly RaycastHit[] hits = new RaycastHit[24];
        private NetworkPlayer self;
        private NetworkShooter shooter;
        private NetworkPlayer target;
        private Vector3 aimDirection;
        private float trackedTime;
        private float lastSeenTime;
        private float nextScanTime;
        private float nextShotTime;

        private void Awake()
        {
            self = GetComponent<NetworkPlayer>();
            shooter = GetComponent<NetworkShooter>();
        }

        public void Clear()
        {
            target = null;
            aimDirection = Vector3.zero;
        }

        /// <summary>Advances the gun by one network tick and turns the bot with it.</summary>
        public void Tick(NetworkBuggy ride, BotSettings settings, float deltaTime)
        {
            MountedGun gun = ride.Gun;
            if (shooter.EquippedWeapon != WeaponType.VehicleMG) shooter.SetEquippedWeapon(WeaponType.VehicleMG);
            if (aimDirection == Vector3.zero) aimDirection = ride.transform.forward;

            if (Time.time >= nextScanTime)
            {
                nextScanTime = Time.time + settings.scanInterval;
                Scan(ride, gun, settings);
            }
            if (!IsEnemy(target)) target = null;

            Vector3 wanted = target != null ? GetAimPoint(target) - gun.PivotPosition : ride.transform.forward;
            aimDirection = Vector3.RotateTowards(aimDirection, wanted.normalized, settings.gunnerTurnSpeed * Mathf.Deg2Rad * deltaTime, 0f);
            var flat = new Vector3(aimDirection.x, 0f, aimDirection.z);
            if (flat.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(flat);
            if (target == null) return;

            trackedTime += deltaTime;
            bool isReady = trackedTime >= settings.reactionSeconds && Time.time >= nextShotTime && !gun.IsOverheated;
            if (isReady && Vector3.Angle(aimDirection, wanted) <= OnTargetDegrees && CanSee(ride, gun, target, settings)) Fire(ride, gun, settings);
        }

        private void Scan(NetworkBuggy ride, MountedGun gun, BotSettings settings)
        {
            if (IsEnemy(target) && CanSee(ride, gun, target, settings))
            {
                lastSeenTime = Time.time;
                return;
            }

            NetworkPlayer best = null;
            float bestDistance = float.MaxValue;
            foreach (var candidate in NetworkPlayer.ActivePlayers)
            {
                if (!IsEnemy(candidate)) continue;
                float distance = Vector3.Distance(transform.position, candidate.transform.position);
                if (distance >= bestDistance || !CanSee(ride, gun, candidate, settings)) continue;
                best = candidate;
                bestDistance = distance;
            }

            if (best != null)
            {
                target = best;
                trackedTime = 0f;
                lastSeenTime = Time.time;
            }
            else if (Time.time - lastSeenTime > settings.targetMemorySeconds)
            {
                target = null;
            }
        }

        private bool IsEnemy(NetworkPlayer candidate)
        {
            return candidate != null && candidate.Object != null && candidate.Object.IsValid && !candidate.IsDead
                && candidate.PlayerTeam != Team.None && candidate.PlayerTeam != self.PlayerTeam;
        }

        private static Vector3 GetAimPoint(NetworkPlayer player) => player.transform.position + AimOffset;

        private bool CanSee(NetworkBuggy ride, MountedGun gun, NetworkPlayer candidate, BotSettings settings)
        {
            Vector3 toTarget = GetAimPoint(candidate) - gun.PivotPosition;
            if (toTarget.magnitude > settings.gunnerSightRange) return false;
            return TryHit(ride, gun.PivotPosition, toTarget.normalized, settings.gunnerSightRange, gun.Settings.hitLayers, out RaycastHit hit)
                && (hit.collider.GetComponentInParent<NetworkPlayer>() == candidate || NetworkBuggy.IsRideOf(candidate, hit.collider));
        }

        private void Fire(NetworkBuggy ride, MountedGun gun, BotSettings settings)
        {
            WeaponSettings weapon = gun.Settings;
            nextShotTime = Time.time + Random.Range(0.8f, 1.3f) / Mathf.Max(0.1f, weapon.fireRate * settings.fireRateFraction);

            float settle = Mathf.Clamp01((trackedTime - settings.reactionSeconds) / Mathf.Max(0.01f, settings.aimSettleSeconds));
            float error = Mathf.Lerp(settings.aimErrorStart, settings.aimErrorSettled, settle) + weapon.spreadAngleDegrees;
            Vector3 start = gun.PivotPosition;
            Vector3 direction = PlayerShooter.ApplySpread(aimDirection, error, rng);

            Vector3 end = start + direction * weapon.maxRange;
            if (TryHit(ride, start, direction, weapon.maxRange, weapon.hitLayers, out RaycastHit hit))
            {
                end = hit.point;
                float damage = weapon.EvaluateDamage(hit.distance);
                var victim = hit.collider.GetComponentInParent<NetworkHealth>();
                var buggy = hit.collider.GetComponentInParent<NetworkBuggy>();
                if (victim != null) shooter.SendDamageToVictim(victim, damage, transform.position, weapon.maxRange);
                else if (buggy != null) buggy.TakeShotFrom(self, damage, true);
            }

            shooter.OnLocalShot(start, end, WeaponType.VehicleMG, Random.Range(1, int.MaxValue));
            gun.AddShotHeat();
        }

        // The own buggy and its driver don't stop the gun's bullets, just like for human gunners.
        private bool TryHit(NetworkBuggy ride, Vector3 start, Vector3 direction, float range, LayerMask layers, out RaycastHit nearest)
        {
            nearest = default;
            float best = float.MaxValue;
            int count = Physics.RaycastNonAlloc(start, direction, hits, range, layers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (hits[i].distance >= best || NetworkBuggy.IsRideOf(self, hits[i].collider)) continue;
                best = hits[i].distance;
                nearest = hits[i];
            }
            return best < float.MaxValue;
        }
    }
}
