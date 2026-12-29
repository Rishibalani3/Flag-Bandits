using UnityEngine;
using FlagBandits.Combat;
using FlagBandits.Gameplay;
using FlagBandits.Network;
using FlagBandits.UI;

namespace FlagBandits.Player
{
    public struct AimAssistResult
    {
        public float FrictionMultiplier;
        public Vector2 TrackingDeltaDeg;
        public Vector2 PullDeltaDeg;
        public bool HasTargetInFrictionCone;
        public bool HasTargetInAssistCone;
    }

    /// <summary>
    /// Touch-only aim assist (UI_DESIGN.md section 7.6):
    /// - Never runs for mouse, never in mortar view, never through walls, never at teammates.
    /// - Zero GC per frame (uses RaycastNonAlloc).
    /// - Three components: friction slowdown, target angular velocity tracking, gentle pull while firing.
    /// </summary>
    public static class TouchAimAssist
    {
        private static readonly RaycastHit[] RaycastHits = new RaycastHit[12];
        private static readonly RaycastHit[] CrosshairHits = new RaycastHit[12];

        private static int lastTrackedTargetId;
        private static Vector3 lastTargetDir;
        private static bool hasLastTargetDir;
        private static float flickSuppressTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            lastTrackedTargetId = 0;
            lastTargetDir = Vector3.zero;
            hasLastTargetDir = false;
            flickSuppressTimer = 0f;
        }

        public static void ClearTracking()
        {
            lastTrackedTargetId = 0;
            hasLastTargetDir = false;
        }

        public static void NotifyManualAimSpeed(float degPerSec, MobileControlsSettings settings)
        {
            float threshold = settings != null ? settings.flickSuppressDegPerSec : 150f;
            float suppressTime = settings != null ? settings.flickSuppressSeconds : 0.25f;
            if (degPerSec > threshold)
            {
                flickSuppressTimer = suppressTime;
            }
        }

        public static AimAssistResult Evaluate(
            Transform camTransform,
            MobileControlsSettings settings,
            bool isTouchActive,
            bool isFiring,
            bool isMoving,
            float deltaTime)
        {
            AimAssistResult result = new AimAssistResult
            {
                FrictionMultiplier = 1f,
                TrackingDeltaDeg = Vector2.zero,
                PullDeltaDeg = Vector2.zero
            };

            if (flickSuppressTimer > 0f)
            {
                flickSuppressTimer = Mathf.Max(0f, flickSuppressTimer - deltaTime);
            }

            SettingsStore.EnsureLoaded();
            AimAssistLevel level = SettingsStore.AimAssist;
            if (!isTouchActive || level == AimAssistLevel.Off || camTransform == null)
            {
                ClearTracking();
                return result;
            }

            NetworkPlayer local = NetworkPlayer.LocalHumanPlayer;
            if (local == null || local.IsDead)
            {
                ClearTracking();
                return result;
            }

            if (settings == null) settings = MobileControlsSettings.LoadFallback();
            AimAssistTierSettings tier = level == AimAssistLevel.Strong
                ? settings.aimAssistStrong
                : settings.aimAssistLight;

            float maxRange = ResolveCurrentWeaponMaxRange(local, settings);
            Vector3 camPos = camTransform.position;
            Vector3 camFwd = camTransform.forward;

            NetworkPlayer bestTarget = null;
            Vector3 bestDir = Vector3.zero;
            float bestDist = 0f;
            float bestAngle = float.MaxValue;

            var players = NetworkPlayer.ActivePlayers;
            for (int i = 0; i < players.Count; i++)
            {
                NetworkPlayer p = players[i];
                if (p == null || p == local || p.IsDead) continue;
                if (local.PlayerTeam != Team.None && p.PlayerTeam == local.PlayerTeam) continue;

                Vector3 aimPoint = GetAimPoint(p, settings.assistAimHeightOffset);
                Vector3 toTarget = aimPoint - camPos;
                float dist = toTarget.magnitude;
                if (dist < 0.75f || dist > maxRange) continue;

                Vector3 dir = toTarget / dist;
                float coneHalfAngle = Mathf.Clamp(
                    Mathf.Atan(settings.assistConeWorldRadius / dist) * Mathf.Rad2Deg,
                    settings.assistConeMinDeg,
                    settings.assistConeMaxDeg);

                float angle = Vector3.Angle(camFwd, dir);
                if (angle > coneHalfAngle || angle >= bestAngle) continue;

                if (!HasLineOfSight(camPos, dir, dist, local.transform.root, p.transform.root, RaycastHits))
                {
                    continue;
                }

                bestTarget = p;
                bestDir = dir;
                bestDist = dist;
                bestAngle = angle;
            }

            if (bestTarget == null)
            {
                ClearTracking();
                return result;
            }

            result.HasTargetInAssistCone = true;

            float frictionHalfAngle = Mathf.Atan(tier.frictionConeRadius / Mathf.Max(0.5f, bestDist)) * Mathf.Rad2Deg;
            if (bestAngle <= frictionHalfAngle)
            {
                result.HasTargetInFrictionCone = true;
                result.FrictionMultiplier = tier.frictionMult;
            }

            int targetId = bestTarget.GetInstanceID();
            float desiredYaw = Mathf.Atan2(bestDir.x, bestDir.z) * Mathf.Rad2Deg;
            float desiredPitch = -Mathf.Asin(Mathf.Clamp(bestDir.y, -1f, 1f)) * Mathf.Rad2Deg;

            // Tracking: add share of frame-to-frame angular velocity (counters target movement + own strafe)
            if ((isFiring || isMoving) && hasLastTargetDir && lastTrackedTargetId == targetId && deltaTime > 0.0001f)
            {
                float prevYaw = Mathf.Atan2(lastTargetDir.x, lastTargetDir.z) * Mathf.Rad2Deg;
                float prevPitch = -Mathf.Asin(Mathf.Clamp(lastTargetDir.y, -1f, 1f)) * Mathf.Rad2Deg;

                float dYaw = Mathf.DeltaAngle(prevYaw, desiredYaw);
                float dPitch = desiredPitch - prevPitch;
                float maxStep = settings.trackingMaxDegPerSec * deltaTime;
                dYaw = Mathf.Clamp(dYaw, -maxStep, maxStep);
                dPitch = Mathf.Clamp(dPitch, -maxStep, maxStep);

                result.TrackingDeltaDeg = new Vector2(dYaw * tier.trackingShare, dPitch * tier.trackingShare);
            }

            lastTrackedTargetId = targetId;
            lastTargetDir = bestDir;
            hasLastTargetDir = true;

            // Pull: gentle magnet while firing, suppressed after fast manual flicks
            if (isFiring && flickSuppressTimer <= 0f && tier.pullMaxDegPerSec > 0f && deltaTime > 0.0001f)
            {
                Vector3 camEuler = camTransform.eulerAngles;
                float camYaw = camEuler.y;
                float camPitch = camEuler.x > 180f ? camEuler.x - 360f : camEuler.x;

                float yawErr = Mathf.DeltaAngle(camYaw, desiredYaw);
                float pitchErr = desiredPitch - camPitch;
                float maxPull = tier.pullMaxDegPerSec * deltaTime;

                Vector2 err = new Vector2(yawErr, pitchErr);
                if (err.magnitude > maxPull)
                {
                    err = err.normalized * maxPull;
                }
                result.PullDeltaDeg = err;
            }

            return result;
        }

        /// <summary>
        /// Zero-GC crosshair enemy-under-reticle check for all platforms (UI_DESIGN.md 7.6).
        /// Desktop uses one center raycast; touch checks the friction cone with LOS.
        /// </summary>
        public static bool IsEnemyUnderCrosshair(Transform camTransform, MobileControlsSettings settings)
        {
            if (camTransform == null) return false;
            NetworkPlayer local = NetworkPlayer.LocalHumanPlayer;
            if (local == null || local.IsDead) return false;

            var movement = local.GetComponent<PlayerMovement>();
            if (movement != null && movement.IsOperatingMortar) return false;

            if (settings == null) settings = MobileControlsSettings.LoadFallback();
            float maxRange = ResolveCurrentWeaponMaxRange(local, settings);
            Vector3 camPos = camTransform.position;
            Vector3 camFwd = camTransform.forward;

            // Single center raycast (handles desktop exact aim + fast hit)
            int hitCount = Physics.RaycastNonAlloc(camPos, camFwd, CrosshairHits, maxRange, ~0, QueryTriggerInteraction.Ignore);
            float closestDist = float.MaxValue;
            Transform closestRoot = null;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit h = CrosshairHits[i];
                if (h.collider == null || h.transform.root == local.transform.root) continue;
                if (h.distance < closestDist)
                {
                    closestDist = h.distance;
                    closestRoot = h.transform.root;
                }
            }

            if (closestRoot != null)
            {
                var hitPlayer = closestRoot.GetComponent<NetworkPlayer>();
                if (hitPlayer != null && hitPlayer != local && !hitPlayer.IsDead
                    && (local.PlayerTeam == Team.None || hitPlayer.PlayerTeam != local.PlayerTeam))
                {
                    return true;
                }
            }

            // On touch, also tint while an enemy with LOS sits inside the friction cone
            if (MobileInputState.ShouldShowTouchControls)
            {
                float frictionRadius = settings.aimAssistLight.frictionConeRadius;
                var players = NetworkPlayer.ActivePlayers;
                for (int i = 0; i < players.Count; i++)
                {
                    NetworkPlayer p = players[i];
                    if (p == null || p == local || p.IsDead) continue;
                    if (local.PlayerTeam != Team.None && p.PlayerTeam == local.PlayerTeam) continue;

                    Vector3 aimPoint = GetAimPoint(p, settings.assistAimHeightOffset);
                    Vector3 toTarget = aimPoint - camPos;
                    float dist = toTarget.magnitude;
                    if (dist < 0.75f || dist > maxRange) continue;

                    Vector3 dir = toTarget / dist;
                    float halfAngle = Mathf.Atan(frictionRadius / dist) * Mathf.Rad2Deg;
                    if (Vector3.Angle(camFwd, dir) > halfAngle) continue;

                    if (HasLineOfSight(camPos, dir, dist, local.transform.root, p.transform.root, CrosshairHits))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static float ResolveCurrentWeaponMaxRange(NetworkPlayer local, MobileControlsSettings settings)
        {
            var loadout = local.GetComponent<WeaponLoadout>();
            if (loadout != null && loadout.CurrentWeapon != null)
            {
                if (loadout.CurrentWeapon.weaponType == WeaponType.Melee)
                {
                    return settings.meleeAssistRange;
                }
                return Mathf.Max(4f, loadout.CurrentWeapon.maxRange);
            }
            return 45f;
        }

        private static Vector3 GetAimPoint(NetworkPlayer player, float heightOffset)
        {
            var cc = player.GetComponent<CharacterController>();
            if (cc != null)
            {
                return cc.bounds.center + Vector3.up * heightOffset;
            }
            var col = player.GetComponentInChildren<Collider>();
            if (col != null)
            {
                return col.bounds.center + Vector3.up * heightOffset;
            }
            return player.transform.position + Vector3.up * (0.9f + heightOffset);
        }

        private static bool HasLineOfSight(
            Vector3 origin,
            Vector3 dir,
            float dist,
            Transform localRoot,
            Transform targetRoot,
            RaycastHit[] buffer)
        {
            int count = Physics.RaycastNonAlloc(origin, dir, buffer, dist, ~0, QueryTriggerInteraction.Ignore);
            float closestDist = float.MaxValue;
            Transform closestRoot = null;

            for (int i = 0; i < count; i++)
            {
                RaycastHit h = buffer[i];
                if (h.collider == null) continue;
                Transform root = h.transform.root;
                if (root == localRoot) continue;
                if (h.distance < closestDist)
                {
                    closestDist = h.distance;
                    closestRoot = root;
                }
            }

            return closestRoot == targetRoot;
        }
    }
}
