using System.Collections.Generic;
using UnityEngine;
using FlagBandits.Network;

namespace FlagBandits.Player
{
    /// <summary>
    /// Two small flames under every player whose jetpack burns. All players share one particle system, so this is
    /// one draw call. Added at runtime on maps with a jetpack, and gone together with the local player's jetpack.
    /// </summary>
    public class JetpackFlames : MonoBehaviour
    {
        private const int MaxPlayers = 16;
        private const int NozzlesPerPlayer = 2;

        private JetpackSettings settings;
        private ParticleSystem particles;
        private float pendingPieces;

        /// <summary>Pieces visible right now.</summary>
        public int PieceCount => particles != null ? particles.particleCount : 0;

        public void Setup(JetpackSettings jetpackSettings)
        {
            settings = jetpackSettings;
            if (settings.flameMaterial != null) particles = Build();
        }

        private void LateUpdate()
        {
            if (PlayerJetpack.Local == null)
            {
                Destroy(gameObject);
                return;
            }
            if (particles == null) return;

            pendingPieces += settings.flamePiecesPerSecond * Time.deltaTime;
            int pieces = Mathf.FloorToInt(pendingPieces);
            if (pieces == 0) return;
            pendingPieces -= pieces;

            IReadOnlyList<NetworkPlayer> players = NetworkPlayer.ActivePlayers;
            for (int i = 0; i < players.Count; i++)
            {
                NetworkPlayer player = players[i];
                if (player == null || player.Object == null || !player.Object.IsValid) continue;
                if (player.IsThrusting && !player.IsDead) Burn(player.transform, pieces);
            }
            if (players.Count == 0 && PlayerJetpack.Local.IsThrusting) Burn(PlayerJetpack.Local.transform, pieces); // offline test scene
        }

        private void Burn(Transform player, int pieces)
        {
            Camera view = Camera.main;
            if (view == null || (player.position - view.transform.position).sqrMagnitude > settings.flameRange * settings.flameRange) return;

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 nozzle = settings.flameNozzle;
                nozzle.x *= side;
                Vector3 position = player.TransformPoint(nozzle);
                for (int i = 0; i < pieces; i++)
                {
                    Vector2 spread = Random.insideUnitCircle;
                    particles.Emit(new ParticleSystem.EmitParams
                    {
                        position = position,
                        velocity = new Vector3(spread.x, -settings.flameSpeed, spread.y),
                        startSize = settings.flameSize * Random.Range(0.6f, 1.2f),
                        rotation = Random.Range(0f, 360f)
                    }, 1);
                }
            }
        }

        private ParticleSystem Build()
        {
            var system = gameObject.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = settings.flameSeconds;
            main.maxParticles = Mathf.CeilToInt(settings.flamePiecesPerSecond * settings.flameSeconds) * NozzlesPerPlayer * MaxPlayers;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;

            // Shrinks and turns red. Cheaper on phones than fading out.
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(settings.flameStartColor, 0f), new GradientColorKey(settings.flameEndColor, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            color.color = gradient;

            var flameRenderer = GetComponent<ParticleSystemRenderer>();
            flameRenderer.sharedMaterial = settings.flameMaterial;
            flameRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            flameRenderer.receiveShadows = false;
            return system;
        }
    }
}
