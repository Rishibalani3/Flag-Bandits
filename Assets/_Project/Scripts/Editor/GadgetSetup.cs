#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using Fusion;
using FlagBandits.Vehicles;

namespace FlagBandits.Editor
{
    /// <summary>Creates GadgetSettings.asset and MapGadgets.prefab with its placeholder looks. Re-runnable.</summary>
    public static class GadgetSetup
    {
        private const string SettingsPath = "Assets/_Project/Settings/GadgetSettings.asset";
        private const string PrefabPath = "Assets/_Project/Prefabs/MapGadgets.prefab";
        private const string MaterialsDir = "Assets/_Project/Materials/Blockout";
        private const string MeshesDir = "Assets/_Project/Meshes/Gadgets";
        private const int FirePieces = 40;

        [MenuItem("Flag Bandits/Setup Gadgets")]
        public static void SetupGadgets()
        {
            GadgetSettings settings = LoadSettings();
            var root = new GameObject("MapGadgets");
            try
            {
                var networkObject = root.AddComponent<NetworkObject>();
                root.AddComponent<MapGadgets>().Configure(settings);
                root.AddComponent<GadgetHazard>();
                root.AddComponent<GadgetVisuals>().Configure(
                    CreateModel("Mine", CreateMineMesh(), root.transform),
                    CreateModel("Oil", CreateOilMesh(settings), root.transform),
                    CreateFire(settings, root.transform));

                // Kept by whoever is Master Client.
                NetworkObjectFlags flags = networkObject.Flags | NetworkObjectFlags.MasterClientObject;
                flags &= ~NetworkObjectFlags.AllowStateAuthorityOverride;
                flags &= ~NetworkObjectFlags.DestroyWhenStateAuthorityLeaves;
                networkObject.Flags = flags;

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SetLabels(saved, new[] { Fusion.Editor.NetworkProjectConfigImporter.FusionPrefabTag });
                EditorUtility.SetDirty(saved);
                AssetDatabase.SaveAssetIfDirty(saved);
                AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceUpdate);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
            Fusion.Editor.NetworkProjectConfigImporter.RebuildPrefabHash();
            AssetDatabase.Refresh();
            Fusion.Editor.NetworkProjectConfigUtilities.ImportGlobalConfig();
            Debug.Log("[GadgetSetup] GadgetSettings.asset and MapGadgets.prefab are ready.");
        }

        public static GadgetSettings LoadSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<GadgetSettings>(SettingsPath);
            if (settings != null) return settings;
            settings = ScriptableObject.CreateInstance<GadgetSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            return settings;
        }

        /// <summary>What floats above a pad.</summary>
        public static PaletteMesh CreateItemMesh(GadgetKind kind)
        {
            switch (kind)
            {
                case GadgetKind.Rockets: return CreateRocketMesh(2f);
                case GadgetKind.Mines: return CreateMineMesh();
                default:
                    var barrel = new PaletteMesh();
                    barrel.AddCylinder(Vector3.zero, Quaternion.identity, new Vector3(0.8f, 0.5f, 0.8f), Load("M_Ground"));
                    barrel.AddCylinder(Vector3.zero, Quaternion.identity, new Vector3(0.84f, 0.08f, 0.84f), Load("M_Interact"));
                    return barrel;
            }
        }

        public static GameObject CreateRocketModel(Transform parent) => CreateModel("RocketModel", CreateRocketMesh(1f), parent);

        // Points along +Z.
        private static PaletteMesh CreateRocketMesh(float size)
        {
            var mesh = new PaletteMesh();
            Quaternion lying = Quaternion.Euler(90f, 0f, 0f);
            mesh.AddCylinder(Vector3.zero, lying, new Vector3(0.2f, 0.35f, 0.2f) * size, Load("M_Roof"));
            mesh.AddCylinder(Vector3.forward * (0.42f * size), lying, new Vector3(0.14f, 0.1f, 0.14f) * size, Load("M_Signal"));
            mesh.AddBox(Vector3.back * (0.3f * size), new Vector3(0.5f, 0.04f, 0.16f) * size, Load("M_Signal"));
            mesh.AddBox(Vector3.back * (0.3f * size), new Vector3(0.04f, 0.5f, 0.16f) * size, Load("M_Signal"));
            return mesh;
        }

        private static PaletteMesh CreateMineMesh()
        {
            var mesh = new PaletteMesh();
            mesh.AddCylinder(Vector3.up * 0.08f, Quaternion.identity, new Vector3(1f, 0.08f, 1f), Load("M_Ground"));
            mesh.AddCylinder(Vector3.up * 0.2f, Quaternion.identity, new Vector3(0.4f, 0.06f, 0.4f), Load("M_Signal"));
            return mesh;
        }

        private static PaletteMesh CreateOilMesh(GadgetSettings settings)
        {
            var mesh = new PaletteMesh();
            float width = settings.oilRadius * 2f;
            mesh.AddCylinder(Vector3.up * 0.03f, Quaternion.identity, new Vector3(width, 0.01f, width), Load("M_Ground"));
            return mesh;
        }

        private static GameObject CreateModel(string name, PaletteMesh mesh, Transform parent)
        {
            var model = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            model.transform.SetParent(parent, false);
            model.GetComponent<MeshFilter>().sharedMesh = mesh.Save($"{MeshesDir}/{name}.asset");
            model.GetComponent<MeshRenderer>().sharedMaterial = PaletteMesh.LoadMaterial();
            model.SetActive(false); // a template, copies are switched on
            return model;
        }

        private static ParticleSystem CreateFire(GadgetSettings settings, Transform parent)
        {
            var go = new GameObject("Fire");
            go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f); // flames go up
            var particles = go.AddComponent<ParticleSystem>();
            particles.Stop();

            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
            main.maxParticles = FirePieces;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = FirePieces / 0.7f;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = settings.oilRadius * 0.9f;
            shape.arcMode = ParticleSystemShapeMultiModeValue.Random;

            ParticleSystem.VelocityOverLifetimeModule rise = particles.velocityOverLifetime;
            rise.enabled = true;
            rise.space = ParticleSystemSimulationSpace.World;
            rise.y = 2.5f;

            ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            renderer.sharedMaterial = Load("M_Interact");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            go.SetActive(false);
            return particles;
        }

        private static Material Load(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/{name}.mat");
    }
}
#endif
