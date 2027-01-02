#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using Fusion;
using FlagBandits.Gameplay;

namespace FlagBandits.Editor
{
    /// <summary>
    /// Makes AACannonSettings.asset and AACannon.prefab. Re-runnable, keeps tuned values.
    /// A map builder calls AddSpawnPoint on its cannon mount.
    /// </summary>
    public static class AACannonSetup
    {
        private const string SettingsPath = "Assets/_Project/Settings/AACannonSettings.asset";
        private const string PrefabPath = "Assets/_Project/Prefabs/AACannon.prefab";
        private const string MaterialsDir = "Assets/_Project/Materials/Blockout";

        [MenuItem("Flag Bandits/Setup AA Cannon")]
        public static void Run()
        {
            SavePrefab(LoadOrCreateSettings());
            AssetDatabase.SaveAssets();
            Debug.Log("[AACannonSetup] AACannonSettings.asset and AACannon.prefab are ready.");
        }

        /// <summary>Puts the cannon on top of a mount. "topOffset" = from the mount's middle to its top.</summary>
        public static void AddSpawnPoint(GameObject mount, float topOffset)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) prefab = SavePrefab(LoadOrCreateSettings());
            if (!mount.TryGetComponent(out AACannonSpawnPoint point)) point = mount.AddComponent<AACannonSpawnPoint>();
            point.Configure(prefab.GetComponent<NetworkObject>(), topOffset);
            EditorUtility.SetDirty(point);
        }

        private static AACannonSettings LoadOrCreateSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<AACannonSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<AACannonSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }
            if (settings.bodyMaterial == null) settings.bodyMaterial = LoadMaterial("M_Wall");
            if (settings.barrelMaterial == null) settings.barrelMaterial = LoadMaterial("M_Cover");
            if (settings.shellMaterial == null) settings.shellMaterial = LoadMaterial("M_Interact");
            EditorUtility.SetDirty(settings);
            return settings;
        }

        private static Material LoadMaterial(string materialName)
        {
            return AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/{materialName}.mat");
        }

        private static GameObject SavePrefab(AACannonSettings settings)
        {
            var root = new GameObject("AACannon");
            try
            {
                // The same flags as the mortar: it belongs to the Master Client and stays when that player leaves.
                var networkObject = root.AddComponent<NetworkObject>();
                NetworkObjectFlags flags = networkObject.Flags | NetworkObjectFlags.MasterClientObject;
                flags &= ~NetworkObjectFlags.AllowStateAuthorityOverride;
                flags &= ~NetworkObjectFlags.DestroyWhenStateAuthorityLeaves;
                networkObject.Flags = flags;
                root.AddComponent<NetworkAACannon>().SetSettings(settings);
                root.AddComponent<AACannonView>(); // brings the operator along

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SetLabels(saved, new[] { Fusion.Editor.NetworkProjectConfigImporter.FusionPrefabTag });
                Fusion.Editor.NetworkProjectConfigImporter.RebuildPrefabHash();
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
#endif
