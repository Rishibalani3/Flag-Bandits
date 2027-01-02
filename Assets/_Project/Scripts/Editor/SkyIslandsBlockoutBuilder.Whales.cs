#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.ProBuilder;
using FlagBandits.Gameplay;

namespace FlagBandits.Editor
{
    // The sky whales Bonnie and Clyde (MAP_SKY_ISLANDS.md section 7.3). Carrying riders is still missing.
    public static partial class SkyIslandsBlockoutBuilder
    {
        private const string WhaleSettingsPath = SettingsDir + "/WhaleSettings.asset";
        private const string WhaleMaterialPath = MaterialsDir + "/M_Whale.mat";
        private const string PlatformLayer = "MovingPlatform";
        private const int FirstUserLayer = 8;

        private static readonly Color WhaleColor = new Color(0.22f, 0.36f, 0.55f);

        static partial void AddWhales(Transform parent)
        {
            WhaleSettings settings = LoadOrCreate<WhaleSettings>(WhaleSettingsPath);
            Material material = LoadWhaleMaterial();
            int layer = EnsureLayer(PlatformLayer);

            CreateWhale("Whale_Bonnie", settings, 0f, layer, parent, material);
            CreateWhale("Whale_Clyde", settings, 0.5f, layer, parent, material);
        }

        private static void CreateWhale(string name, WhaleSettings settings, float lapOffset, int layer, Transform parent, Material material)
        {
            var size = new Vector3(settings.backSize.x, settings.backThickness, settings.backSize.y);

            var whale = new GameObject(name) { layer = layer };
            whale.transform.SetParent(parent, false);
            var body = whale.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            whale.AddComponent<BoxCollider>().size = size;

            ProBuilderMesh mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
            GameObject visual = mesh.gameObject;
            visual.name = "Body";
            visual.layer = layer;
            visual.transform.SetParent(whale.transform, false);
            ApplyMaterial(mesh, material);
            RemoveColliders(visual);

            var call = whale.AddComponent<AudioSource>();
            call.playOnAwake = false;
            call.spatialBlend = 1f;
            call.dopplerLevel = 0f;
            call.rolloffMode = AudioRolloffMode.Linear;
            call.minDistance = settings.callFullDistance;
            call.maxDistance = settings.callSilentDistance;

            var swimmer = whale.AddComponent<SkyWhale>();
            swimmer.Configure(settings, lapOffset, call);
            swimmer.PlaceAt(0f);
        }

        private static Material LoadWhaleMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(WhaleMaterialPath);
            if (material != null) return material;

            material = new Material(AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/M_Ground.mat"));
            material.SetColor("_BaseColor", WhaleColor);
            AssetDatabase.CreateAsset(material, WhaleMaterialPath);
            return material;
        }

        /// <summary>Returns the layer with this name and adds it to the project if it is missing.</summary>
        private static int EnsureLayer(string layerName)
        {
            int existing = LayerMask.NameToLayer(layerName);
            if (existing >= 0) return existing;

            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            for (int i = FirstUserLayer; i < layers.arraySize; i++)
            {
                SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(layer.stringValue)) continue;
                layer.stringValue = layerName;
                tagManager.ApplyModifiedPropertiesWithoutUndo();
                return i;
            }

            Debug.LogError($"[SkyIslandsBlockoutBuilder] No free layer left for {layerName}.");
            return 0;
        }
    }
}
#endif
