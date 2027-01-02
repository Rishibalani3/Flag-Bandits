using UnityEngine;
using UnityEngine.Rendering;

namespace FlagBandits.Bots
{
    /// <summary>
    /// Small dust puff where a bot stood that made room for a person. All puffs share one particle system,
    /// which goes away with the map.
    /// </summary>
    public static class BotLeavePuff
    {
        private const int Pieces = 10;
        private const float Seconds = 0.3f;
        private const float PieceSize = 0.35f;
        private const float BodyRadius = 0.4f;
        private const float BodyHalfHeight = 0.8f;
        private static readonly Color DustColor = new Color(0.85f, 0.76f, 0.6f);

        private static ParticleSystem particles;

        /// <param name="center">Middle of the body, which is where a player's transform sits.</param>
        public static void Play(Vector3 center)
        {
            if (particles == null) particles = Build();
            for (int i = 0; i < Pieces; i++)
            {
                Vector2 side = Random.insideUnitCircle;
                particles.Emit(new ParticleSystem.EmitParams
                {
                    position = center + new Vector3(side.x * BodyRadius, Random.Range(-BodyHalfHeight, BodyHalfHeight), side.y * BodyRadius),
                    velocity = new Vector3(side.x * 2f, Random.Range(0.3f, 1.5f), side.y * 2f),
                    startSize = PieceSize * Random.Range(0.7f, 1.2f)
                }, 1);
            }
        }

        private static ParticleSystem Build()
        {
            var pool = new GameObject("BotLeavePuff").AddComponent<ParticleSystem>();
            pool.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = pool.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = Seconds;
            main.maxParticles = Pieces * 4;

            ParticleSystem.EmissionModule emission = pool.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = pool.shape;
            shape.enabled = false;

            // Pops up, then shrinks to nothing. Cheaper on phones than fading out.
            ParticleSystem.SizeOverLifetimeModule size = pool.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.5f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f)));

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var puffRenderer = pool.GetComponent<ParticleSystemRenderer>();
            puffRenderer.renderMode = ParticleSystemRenderMode.Mesh;
            puffRenderer.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            puffRenderer.sharedMaterial = new Material(shader) { color = DustColor };
            puffRenderer.shadowCastingMode = ShadowCastingMode.Off;
            puffRenderer.receiveShadows = false;
            return pool;
        }
    }
}
