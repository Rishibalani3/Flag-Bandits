using UnityEngine;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.Player
{
    /// <summary>
    /// Subtle touch-only aim assist: a slow, capped pull toward a visible enemy near the crosshair.
    /// Deliberately has no friction or target tracking. The caller decides when touch firing is active.
    /// </summary>
    public class TouchAimAssist
    {
        private const float MinTargetDistance = 1f;

        private readonly RaycastHit[] sightHits = new RaycastHit[16];
        private float suppressedUntil;

        /// <summary>Call on every frame with input, with how far the player's own input turned the camera (degrees).</summary>
        public void TrackPlayerAim(float degreesTurned, float deltaTime, MobileControlsSettings settings)
        {
            if (degreesTurned > settings.aimAssistSuppressSpeed * deltaTime)
            {
                suppressedUntil = Time.time + settings.aimAssistSuppressTime;
            }
        }

        /// <summary>Moves yaw/pitch toward the best target, never past it.</summary>
        public void ApplyPull(
            Vector3 cameraPosition,
            ref float yaw,
            ref float pitch,
            float minPitch,
            float maxPitch,
            float deltaTime,
            MobileControlsSettings settings)
        {
            if (!settings.aimAssistEnabled || Time.time < suppressedUntil || deltaTime <= 0f) return;

            NetworkPlayer local = NetworkPlayer.LocalHumanPlayer;
            if (local == null || local.Object == null || !local.Object.IsValid || local.IsDead) return;

            Team localTeam = local.PlayerTeam;
            if (localTeam == Team.None) return;

            Vector3 forward = Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
            Vector3 bestDirection = Vector3.zero;
            float bestAngle = float.MaxValue;

            var players = NetworkPlayer.ActivePlayers;
            for (int i = 0; i < players.Count; i++)
            {
                NetworkPlayer candidate = players[i];
                if (candidate == null || candidate == local) continue;
                if (candidate.Object == null || !candidate.Object.IsValid || candidate.IsDead) continue;
                if (candidate.PlayerTeam == Team.None || candidate.PlayerTeam == localTeam) continue;

                Vector3 toTarget = candidate.transform.position + Vector3.up * settings.aimAssistAimHeight - cameraPosition;
                float distance = toTarget.magnitude;
                if (distance < MinTargetDistance || distance > settings.aimAssistMaxRange) continue;

                Vector3 direction = toTarget / distance;
                float angle = Vector3.Angle(forward, direction);
                if (angle >= bestAngle || angle > ConeHalfAngle(distance, settings)) continue;
                if (!HasLineOfSight(cameraPosition, direction, distance, local.transform.root, candidate.transform.root, settings)) continue;

                bestAngle = angle;
                bestDirection = direction;
            }

            if (bestAngle > settings.aimAssistMaxConeAngle || bestAngle < 0.001f) return;

            float targetYaw = Mathf.Atan2(bestDirection.x, bestDirection.z) * Mathf.Rad2Deg;
            float targetPitch = -Mathf.Asin(Mathf.Clamp(bestDirection.y, -1f, 1f)) * Mathf.Rad2Deg;

            float fraction = Mathf.Min(1f, settings.aimAssistPullSpeed * deltaTime / bestAngle);
            yaw += Mathf.DeltaAngle(yaw, targetYaw) * fraction;
            pitch = Mathf.Clamp(pitch + (targetPitch - pitch) * fraction, minPitch, maxPitch);
        }

        private static float ConeHalfAngle(float distance, MobileControlsSettings settings)
        {
            float angle = Mathf.Atan(settings.aimAssistTargetRadius / distance) * Mathf.Rad2Deg;
            return Mathf.Clamp(angle, settings.aimAssistMinConeAngle, settings.aimAssistMaxConeAngle);
        }

        private bool HasLineOfSight(
            Vector3 origin,
            Vector3 direction,
            float distance,
            Transform ownRoot,
            Transform targetRoot,
            MobileControlsSettings settings)
        {
            int count = Physics.RaycastNonAlloc(
                origin, direction, sightHits, distance, settings.aimAssistSightLayers, QueryTriggerInteraction.Ignore);

            // A full buffer may have dropped a blocker, so treat it as blocked.
            if (count >= sightHits.Length) return false;

            for (int i = 0; i < count; i++)
            {
                Transform hitRoot = sightHits[i].collider.transform.root;
                if (hitRoot != ownRoot && hitRoot != targetRoot) return false;
            }
            return true;
        }
    }
}
