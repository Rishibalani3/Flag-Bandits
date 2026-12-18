#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Fusion;
using FlagBandits.Network;

namespace FlagBandits.Editor
{
    public static class LobbySetup
    {
        private const string SettingsPath = "Assets/_Project/Settings/RoomSettings.asset";
        private const string RoomStatePrefabPath = "Assets/_Project/Prefabs/RoomState.prefab";
        private const string LobbyScenePath = "Assets/_Project/Scenes/Lobby.unity";
        private const string RuinedTownScenePath = "Assets/_Project/Scenes/Map_RuinedTown.unity";

        [MenuItem("Flag Bandits/Setup Lobby (Phase 7.1)")]
        public static void SetupLobby()
        {
            RoomSettings settings = EnsureRoomSettingsAsset(SettingsPath);
            GameObject roomStatePrefab = CreateOrUpdateRoomStatePrefab(settings);
            Fusion.Editor.NetworkProjectConfigImporter.RebuildPrefabHash();

            CreateOrUpdateLobbyScene(settings, roomStatePrefab);
            EnsureBuildSettingsScenes();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LobbySetup] Created/updated RoomSettings.asset, RoomState.prefab, Lobby.unity, and EditorBuildSettings.");
        }

        private static RoomSettings EnsureRoomSettingsAsset(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<RoomSettings>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<RoomSettings>();
                AssetDatabase.CreateAsset(asset, path);
            }

            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static GameObject CreateOrUpdateRoomStatePrefab(RoomSettings settings)
        {
            GameObject root = new GameObject("RoomState");
            try
            {
                var netObj = root.AddComponent<NetworkObject>();
                var flags = netObj.Flags | NetworkObjectFlags.MasterClientObject;
                flags &= ~NetworkObjectFlags.AllowStateAuthorityOverride;
                flags &= ~NetworkObjectFlags.DestroyWhenStateAuthorityLeaves;
                netObj.Flags = flags;

                var state = root.AddComponent<NetworkRoomState>();
                state.SetSettings(settings);

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, RoomStatePrefabPath);
                AssetDatabase.SetLabels(saved, new[] { Fusion.Editor.NetworkProjectConfigImporter.FusionPrefabTag });
                EditorUtility.SetDirty(saved);
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void CreateOrUpdateLobbyScene(RoomSettings settings, GameObject roomStatePrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x1B, 0x1F, 0x3B, 0xFF);
            camGo.AddComponent<AudioListener>();
            camGo.tag = "MainCamera";

            var mgrGo = new GameObject("RoomManager");
            var mgr = mgrGo.AddComponent<RoomManager>();
            var so = new SerializedObject(mgr);
            so.FindProperty("settings").objectReferenceValue = settings;
            so.FindProperty("roomStatePrefab").objectReferenceValue = roomStatePrefab.GetComponent<NetworkObject>();
            so.ApplyModifiedPropertiesWithoutUndo();

            var uiGo = new GameObject("LobbyDebugUI");
            uiGo.AddComponent<LobbyDebugUI>();

            EditorSceneManager.SaveScene(scene, LobbyScenePath);
        }

        private static void EnsureBuildSettingsScenes()
        {
            var list = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(LobbyScenePath, true),
                new EditorBuildSettingsScene(RuinedTownScenePath, true)
            };

            // Preserve any other existing enabled scenes that aren't duplicates.
            foreach (var existing in EditorBuildSettings.scenes)
            {
                if (existing.path == LobbyScenePath || existing.path == RuinedTownScenePath) continue;
                list.Add(existing);
            }

            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
#endif
