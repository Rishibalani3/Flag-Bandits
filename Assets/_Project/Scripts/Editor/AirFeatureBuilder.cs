#if UNITY_EDITOR
using System.IO;
using UnityEngine;
using UnityEditor;
using FlagBandits.Gameplay;

namespace FlagBandits.Editor
{
    /// <summary>
    /// Makes boost rings and updrafts for scene builders, with a simple look. Map builders call CreateRing and
    /// CreateUpdraft. The shared settings, the ring mesh and the material are made on first use.
    /// </summary>
    public static class AirFeatureBuilder
    {
        private const string RingSettingsPath = "Assets/_Project/Settings/RingSettings.asset";
        private const string UpdraftSettingsPath = "Assets/_Project/Settings/UpdraftSettings.asset";
        private const string MeshFolder = "Assets/_Project/Meshes";
        private const string RingMeshPath = MeshFolder + "/BoostRing.asset";
        private const string AirMaterialPath = "Assets/_Project/Materials/M_Updraft.mat";
        private const string RingMaterialPath = "Assets/_Project/Materials/Blockout/M_Interact.mat";
        private const string ParticleShader = "Universal Render Pipeline/Particles/Unlit";

        private const float TubeRadius = 0.15f;
        private const int RingSegments = 28;
        private const int TubeSegments = 6;

        private const float PiecesPerSecond = 24f;
        private const float PieceSize = 0.22f;
        private static readonly Color PieceColor = new Color(0.8f, 0.95f, 1f);

        /// <summary>A ring around "center". Players fly through it along "axis", in both directions.</summary>
        public static BoostRing CreateRing(string name, Vector3 center, Vector3 axis, Transform parent)
        {
            RingSettings settings = LoadOrCreate<RingSettings>(RingSettingsPath);

            var ring = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            ring.transform.SetParent(parent, false);
            ring.transform.SetPositionAndRotation(center, Quaternion.LookRotation(axis));
            ring.GetComponent<MeshFilter>().sharedMesh = LoadOrCreateRingMesh(settings.radius + TubeRadius);
            ring.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(RingMaterialPath);

            var boost = ring.AddComponent<BoostRing>();
            boost.Configure(settings);
            return boost;
        }

        /// <summary>A column of rising air. "bottom" is the middle of its lower end.</summary>
        public static Updraft CreateUpdraft(string name, Vector3 bottom, float radius, float height, Transform parent)
        {
            UpdraftSettings settings = LoadOrCreate<UpdraftSettings>(UpdraftSettingsPath);

            var column = new GameObject(name);
            column.transform.SetParent(parent, false);
            column.transform.position = bottom;
            var updraft = column.AddComponent<Updraft>();
            updraft.Configure(settings, radius, height);
            AddRisingPieces(column, radius, height / settings.riseSpeed, settings.riseSpeed);
            return updraft;
        }

        private static void AddRisingPieces(GameObject column, float radius, float seconds, float speed)
        {
            var system = column.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = system.main;
            main.startLifetime = seconds;
            main.startSpeed = 0f;
            main.startSize = PieceSize;
            main.startColor = PieceColor;
            main.maxParticles = Mathf.CeilToInt(PiecesPerSecond * seconds) + 1;
            main.prewarm = true;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = PiecesPerSecond;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.rotation = new Vector3(90f, 0f, 0f); // lies flat

            ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0f);
            velocity.y = new ParticleSystem.MinMaxCurve(speed);
            velocity.z = new ParticleSystem.MinMaxCurve(0f);

            var renderer = column.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = LoadOrCreateAirMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static Material LoadOrCreateAirMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(AirMaterialPath);
            if (material != null) return material;

            material = new Material(Shader.Find(ParticleShader)); // solid, so it costs no overdraw on phones
            AssetDatabase.CreateAsset(material, AirMaterialPath);
            return material;
        }

        private static Mesh LoadOrCreateRingMesh(float ringRadius)
        {
            Mesh mesh = BuildRingMesh(ringRadius);
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(RingMeshPath);
            if (saved != null)
            {
                EditorUtility.CopySerialized(mesh, saved); // keeps the references of finished scenes
                Object.DestroyImmediate(mesh);
                return saved;
            }

            Directory.CreateDirectory(MeshFolder);
            AssetDatabase.Refresh();
            AssetDatabase.CreateAsset(mesh, RingMeshPath);
            return mesh;
        }

        private static Mesh BuildRingMesh(float ringRadius)
        {
            var vertices = new Vector3[RingSegments * TubeSegments];
            var normals = new Vector3[vertices.Length];
            var triangles = new int[vertices.Length * 6];
            for (int i = 0; i < RingSegments; i++)
            {
                Quaternion around = Quaternion.Euler(0f, 0f, 360f * i / RingSegments);
                for (int j = 0; j < TubeSegments; j++)
                {
                    float angle = 2f * Mathf.PI * j / TubeSegments;
                    Vector3 normal = around * new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    int index = i * TubeSegments + j;
                    normals[index] = normal;
                    vertices[index] = around * new Vector3(ringRadius, 0f, 0f) + normal * TubeRadius;

                    int nextRing = (i + 1) % RingSegments * TubeSegments;
                    int nextTube = (j + 1) % TubeSegments;
                    int corner = index * 6;
                    triangles[corner] = index;
                    triangles[corner + 1] = nextRing + j;
                    triangles[corner + 2] = i * TubeSegments + nextTube;
                    triangles[corner + 3] = nextRing + j;
                    triangles[corner + 4] = nextRing + nextTube;
                    triangles[corner + 5] = i * TubeSegments + nextTube;
                }
            }

            var mesh = new Mesh { name = "BoostRing", vertices = vertices, normals = normals, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
#endif
