#if UNITY_EDITOR
using System.IO;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using Fusion;
using FlagBandits.Bots;
using FlagBandits.Combat;
using FlagBandits.Network;
using FlagBandits.Player;

namespace FlagBandits.Editor
{
    /// <summary>Creates BotSettings + Bot.prefab and wires them into the Ruined Town map.</summary>
    public static class BotSetup
    {
        private const string SettingsPath = "Assets/_Project/Settings/BotSettings.asset";
        private const string PistolPath = "Assets/_Project/Settings/WeaponSettings_Pistol.asset";
        private const string RiflePath = "Assets/_Project/Settings/WeaponSettings_Rifle.asset";
        private const string ShotgunPath = "Assets/_Project/Settings/WeaponSettings_Shotgun.asset";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        private const string BotPrefabPath = "Assets/_Project/Prefabs/Bot.prefab";
        private const string RuinedTownScenePath = "Assets/_Project/Scenes/Map_RuinedTown.unity";

        [MenuItem("Flag Bandits/Setup Bots (Phase 7.2)")]
        public static void SetupBots()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != RuinedTownScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(RuinedTownScenePath, OpenSceneMode.Single);
            }

            SetupBotAssetsOnly();

            var bootstrap = Object.FindAnyObjectByType<NetworkBootstrap>();
            if (bootstrap != null) WireBootstrap(bootstrap);
            else Debug.LogWarning("[BotSetup] Could not find NetworkBootstrap in scene.");

            var surface = Object.FindAnyObjectByType<NavMeshSurface>();
            if (surface != null) SaveNavMeshAsAsset(surface, RuinedTownScenePath);
            else Debug.LogWarning("[BotSetup] Could not find a NavMeshSurface in scene.");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[BotSetup] Configured BotSettings.asset, Bot.prefab, NavMesh asset, and NetworkBootstrap.");
        }

        public static void SetupBotAssetsOnly()
        {
            var settings = AssetDatabase.LoadAssetAtPath<BotSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<BotSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }

            CreateOrUpdateBotPrefab(settings);
            Fusion.Editor.NetworkProjectConfigImporter.RebuildPrefabHash();
            AssetDatabase.SaveAssets();
        }

        public static void WireBootstrap(NetworkBootstrap bootstrap)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BotPrefabPath);
            var so = new SerializedObject(bootstrap);
            so.FindProperty("botPrefab").objectReferenceValue = prefab != null ? prefab.GetComponent<NetworkObject>() : null;
            so.FindProperty("botSettings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<BotSettings>(SettingsPath);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bootstrap);
        }

        /// <summary>
        /// Stores baked NavMesh data next to the scene. Left embedded, it forces Unity to save the
        /// whole scene as binary, which Git cannot diff or merge.
        /// </summary>
        public static void SaveNavMeshAsAsset(NavMeshSurface surface, string scenePath)
        {
            NavMeshData data = surface.navMeshData;
            if (data == null || AssetDatabase.IsNativeAsset(data)) return;

            string folder = Path.ChangeExtension(scenePath, null);
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), Path.GetFileName(folder));
            }

            string assetPath = $"{folder}/NavMesh-{surface.gameObject.name}.asset";
            NavMeshData copy = Object.Instantiate(data);
            copy.name = Path.GetFileNameWithoutExtension(assetPath);
            AssetDatabase.DeleteAsset(assetPath);
            AssetDatabase.CreateAsset(copy, assetPath);

            surface.RemoveData();
            surface.navMeshData = copy;
            surface.AddData();
            EditorUtility.SetDirty(surface);
        }

        // Built from Player.prefab so bots share its body, health, hit collider, and weapon visuals.
        private static void CreateOrUpdateBotPrefab(BotSettings settings)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                root.name = "Bot";

                // Local-human components. The ones that require PlayerInput must go first.
                Object.DestroyImmediate(root.GetComponent<FlagDropInput>());
                Object.DestroyImmediate(root.GetComponent<WeaponLoadout>());
                Object.DestroyImmediate(root.GetComponent<PlayerShooter>());
                Object.DestroyImmediate(root.GetComponent<PlayerMovement>());
                Object.DestroyImmediate(root.GetComponent<PlayerInput>());

                var body = root.GetComponent<CharacterController>();
                var agent = root.AddComponent<NavMeshAgent>();
                agent.radius = body.radius;
                agent.height = body.height;
                agent.baseOffset = 0f; // BotMotor adds the body height itself
                agent.stoppingDistance = 0.2f;
                agent.angularSpeed = 720f;
                agent.autoBraking = false;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
                agent.enabled = false;

                root.AddComponent<BotMotor>();
                root.AddComponent<BotPickupFinder>();
                root.AddComponent<BotPassenger>();
                root.AddComponent<BotBrain>();

                var loadout = new SerializedObject(root.AddComponent<BotLoadout>());
                loadout.FindProperty("pistol").objectReferenceValue = AssetDatabase.LoadAssetAtPath<WeaponSettings>(PistolPath);
                loadout.FindProperty("rifle").objectReferenceValue = AssetDatabase.LoadAssetAtPath<WeaponSettings>(RiflePath);
                loadout.FindProperty("shotgun").objectReferenceValue = AssetDatabase.LoadAssetAtPath<WeaponSettings>(ShotgunPath);
                loadout.ApplyModifiedPropertiesWithoutUndo();

                root.AddComponent<BotCombat>();
                root.AddComponent<BotGunner>();

                var so = new SerializedObject(root.AddComponent<NetworkBot>());
                so.FindProperty("settings").objectReferenceValue = settings;
                so.ApplyModifiedPropertiesWithoutUndo();

                // Owned by whoever is Master Client, and survives the host leaving.
                var netObj = root.GetComponent<NetworkObject>();
                var flags = netObj.Flags | NetworkObjectFlags.MasterClientObject;
                flags &= ~NetworkObjectFlags.AllowStateAuthorityOverride;
                flags &= ~NetworkObjectFlags.DestroyWhenStateAuthorityLeaves;
                netObj.Flags = flags;

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, BotPrefabPath);
                AssetDatabase.SetLabels(saved, new[] { Fusion.Editor.NetworkProjectConfigImporter.FusionPrefabTag });
                EditorUtility.SetDirty(saved);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
#endif
