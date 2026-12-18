#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Fusion;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.Editor
{
    public static class MortarSetup
    {
        private const string SettingsPath = "Assets/_Project/Settings/MortarSettings.asset";
        private const string MortarPrefabPath = "Assets/_Project/Prefabs/CenterMortar.prefab";
        private const string RuinedTownScenePath = "Assets/_Project/Scenes/Map_RuinedTown.unity";

        [MenuItem("Flag Bandits/Setup Mortar (Phase 6)")]
        public static void SetupMortar()
        {
            GameObject mortarPrefab = SetupMortarAssetsOnly();

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != RuinedTownScenePath && AssetDatabase.LoadAssetAtPath<SceneAsset>(RuinedTownScenePath) != null)
            {
                scene = EditorSceneManager.OpenScene(RuinedTownScenePath, OpenSceneMode.Single);
            }

            GameObject mount = GameObject.Find("C_MortarMount");
            if (mount != null)
            {
                var sp = mount.GetComponent<MortarSpawnPoint>();
                if (sp == null)
                {
                    sp = mount.AddComponent<MortarSpawnPoint>();
                }
                sp.Configure(0.6f);
                EditorUtility.SetDirty(mount);
            }
            else
            {
                Debug.LogWarning("[MortarSetup] Could not find 'C_MortarMount' in scene. Run Build Ruined Town Blockout first.");
            }

            var bootstrap = Object.FindAnyObjectByType<NetworkBootstrap>();
            if (bootstrap != null && mortarPrefab != null)
            {
                var so = new SerializedObject(bootstrap);
                var prop = so.FindProperty("mortarPrefab");
                if (prop != null)
                {
                    prop.objectReferenceValue = mortarPrefab.GetComponent<NetworkObject>();
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(bootstrap);
                }
            }
            else if (bootstrap == null)
            {
                Debug.LogWarning("[MortarSetup] Could not find NetworkBootstrap in scene.");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MortarSetup] Configured MortarSettings.asset, CenterMortar.prefab, MortarSpawnPoint, and NetworkBootstrap.mortarPrefab.");
        }

        public static GameObject SetupMortarAssetsOnly()
        {
            MortarSettings settings = EnsureMortarSettingsAsset(SettingsPath);
            GameObject saved = CreateOrUpdateMortarPrefab(settings);
            Fusion.Editor.NetworkProjectConfigImporter.RebuildPrefabHash();
            AssetDatabase.SaveAssets();
            return saved;
        }

        private static MortarSettings EnsureMortarSettingsAsset(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<MortarSettings>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<MortarSettings>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.reloadSeconds = 3.0f;
            asset.minRange = 15.0f;
            asset.maxRange = 27.0f;
            asset.splashRadius = 3.5f;
            asset.flightDuration = 1.6f;
            asset.arcApexHeight = 20.0f;
            asset.skyRaycastHeight = 45.0f;
            asset.maxDamage = 95.0f;
            asset.minDamage = 25.0f;
            asset.selfDamageMultiplier = 0.5f;
            asset.explosionImpulse = 550.0f;
            asset.damageLayers = ~0;
            asset.interactRadius = 2.6f;
            asset.maxInteractHeightDiff = 2.5f;
            asset.maxOperateDistance = 3.4f;
            asset.serverRangeTolerance = 0.85f;
            asset.aimMoveSpeed = 14.0f;
            asset.mouseAimSensitivity = 0.08f;
            asset.overheadCameraHeight = 28.0f;
            asset.overheadCameraBackOffset = 10.0f;

            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static GameObject CreateOrUpdateMortarPrefab(MortarSettings mortarSettings)
        {
            GameObject root = new GameObject("CenterMortar");
            try
            {
                var netObj = root.AddComponent<NetworkObject>();
                var flags = netObj.Flags | NetworkObjectFlags.MasterClientObject;
                flags &= ~NetworkObjectFlags.AllowStateAuthorityOverride;
                flags &= ~NetworkObjectFlags.DestroyWhenStateAuthorityLeaves;
                netObj.Flags = flags;

                var mortar = root.AddComponent<NetworkMortar>();
                mortar.SetSettings(mortarSettings);

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, MortarPrefabPath);
                AssetDatabase.SetLabels(saved, new[] { Fusion.Editor.NetworkProjectConfigImporter.FusionPrefabTag });
                EditorUtility.SetDirty(saved);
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
