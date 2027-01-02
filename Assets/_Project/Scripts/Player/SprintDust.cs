using System.Collections.Generic;
using UnityEngine;
using FlagBandits.Network;
using FlagBandits.Vehicles;

namespace FlagBandits.Player
{
    /// <summary>
    /// Small dust puffs at the feet of every sprinting player near the camera. They share one particle system, which
    /// is the pool. Sprinting is read from the speed, so other players need no extra network data.
    /// ThirdPersonCamera adds this to itself.
    /// </summary>
    [RequireComponent(typeof(ThirdPersonCamera))]
    public class SprintDust : MonoBehaviour
    {
        private const float MeasureSeconds = 0.1f;
        private const float TeleportFactor = 3f; // faster than this many sprints is a respawn, not a run
        private const float FeetBelowCenter = 1f;
        private const float GroundTolerance = 0.3f;

        private class Track
        {
            public Vector3 position;
            public float nextPuffTime;
        }

        private readonly Dictionary<NetworkPlayer, Track> tracks = new Dictionary<NetworkPlayer, Track>();
        private ThirdPersonCamera view;
        private ParticleSystem particles;
        private float lastMeasureTime;

        /// <summary>Pieces visible right now.</summary>
        public int PieceCount => particles != null ? particles.particleCount : 0;

        private void Awake()
        {
            view = GetComponent<ThirdPersonCamera>();
        }

        private void OnDestroy()
        {
            if (particles != null) Destroy(particles.gameObject);
        }

        private void LateUpdate()
        {
            float elapsed = Time.time - lastMeasureTime;
            PlayerSettings settings = view.Settings;
            if (elapsed < MeasureSeconds || settings == null || settings.sprintDustMaterial == null) return;
            lastMeasureTime = Time.time;

            IReadOnlyList<NetworkPlayer> players = NetworkPlayer.ActivePlayers;
            if (tracks.Count > Mathf.Max(1, players.Count)) tracks.Clear(); // somebody left
            for (int i = 0; i < players.Count; i++) Check(players[i], elapsed, settings);
            if (players.Count == 0) Check(NetworkPlayer.LocalHumanPlayer, elapsed, settings); // offline test scene
        }

        private void Check(NetworkPlayer player, float elapsed, PlayerSettings settings)
        {
            if (player == null) return;

            Vector3 position = player.transform.position;
            if (!tracks.TryGetValue(player, out Track track))
            {
                tracks[player] = new Track { position = position };
                return;
            }

            Vector3 step = position - track.position;
            track.position = position;
            step.y = 0f;
            float speed = step.magnitude / elapsed;
            if (speed < settings.sprintMinSpeed || speed > settings.sprintSpeed * TeleportFactor) return;
            if (Time.time < track.nextPuffTime || player.IsDead) return;
            if ((position - transform.position).sqrMagnitude > settings.sprintDustRange * settings.sprintDustRange) return;
            if (NetworkBuggy.TryGetRide(player, out _, out _)) return;
            if (!Physics.Raycast(position, Vector3.down, out RaycastHit ground, FeetBelowCenter + GroundTolerance, ~0, QueryTriggerInteraction.Ignore)) return;

            track.nextPuffTime = Time.time + settings.sprintDustInterval;
            Puff(ground.point, settings);
        }

        private void Puff(Vector3 feet, PlayerSettings settings)
        {
            if (particles == null) particles = Build(settings);

            for (int i = 0; i < settings.sprintDustPiecesPerPuff; i++)
            {
                Vector2 side = Random.insideUnitCircle;
                float size = settings.sprintDustSize * Random.Range(0.7f, 1.2f);
                particles.Emit(new ParticleSystem.EmitParams
                {
                    position = feet + new Vector3(side.x * 0.2f, size * 0.5f, side.y * 0.2f),
                    velocity = new Vector3(side.x, Random.Range(0.5f, 1.1f), side.y),
                    startSize = size
                }, 1);
            }
        }

        private static ParticleSystem Build(PlayerSettings settings)
        {
            var pool = new GameObject("SprintDust").AddComponent<ParticleSystem>();
            pool.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = pool.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = settings.sprintDustMaxPieces;
            main.startLifetime = settings.sprintDustSeconds;
            main.startColor = settings.sprintDustColor;

            ParticleSystem.EmissionModule emission = pool.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = pool.shape;
            shape.enabled = false;

            // Pops up, then shrinks to nothing. Cheaper on phones than fading out.
            ParticleSystem.SizeOverLifetimeModule size = pool.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.5f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f)));

            var dustRenderer = pool.GetComponent<ParticleSystemRenderer>();
            dustRenderer.sharedMaterial = settings.sprintDustMaterial;
            dustRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            dustRenderer.receiveShadows = false;
            return pool;
        }
    }
}
