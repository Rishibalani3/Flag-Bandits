#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.ProBuilder;
using Fusion;
using FlagBandits.Gameplay;

namespace FlagBandits.Editor
{
    // The Cracker Bridge (MAP_SKY_ISLANDS.md section 5.5, build step 15).
    public static partial class SkyIslandsBlockoutBuilder
    {
        private const string CrumbleSettingsPath = SettingsDir + "/CrumbleSettings.asset";
        private const string BridgeStatePrefabPath = PrefabsDir + "/CrackerBridgeState.prefab";

        // Nine stones of 3 x 3 m with 1 m gaps, top at y 2, west to east.
        private const float StoneSpacing = 4f;
        private const float StoneY = 1.75f;
        private const float StoneZ = -14.5f;
        private static readonly Vector3 StoneSize = new Vector3(3f, 0.5f, 3f);

        static partial void AddCrackerBridge(Transform parent, Dictionary<MatId, Material> materials)
        {
            CrumbleSettings settings = LoadOrCreate<CrumbleSettings>(CrumbleSettingsPath);
            NetworkObject statePrefab = CreateBridgeStatePrefab(settings);

            var stones = new CrumbleStone[CrackerBridgeState.StoneCount];
            int middle = stones.Length / 2;
            for (int i = 0; i < stones.Length; i++)
            {
                int fromMiddle = i - middle;
                string name = fromMiddle == 0 ? "CB_C" : $"CB_{(fromMiddle < 0 ? "W" : "E")}_{Mathf.Abs(fromMiddle)}";
                stones[i] = CreateStone(name, new Vector3(fromMiddle * StoneSpacing, StoneY, StoneZ), parent, materials[MatId.Wood]);
            }

            parent.gameObject.AddComponent<CrackerBridge>().Configure(settings, statePrefab, stones);
        }

        // Not static: a stone shakes, falls and comes back.
        private static CrumbleStone CreateStone(string name, Vector3 position, Transform parent, Material material)
        {
            // The same layer as the whales: a dropped flag ignores it and hangs on a balloon instead (section 7.5).
            int layer = EnsureLayer(PlatformLayer);

            var stone = new GameObject(name) { layer = layer };
            stone.transform.SetParent(parent, false);
            stone.transform.position = position;
            var solid = stone.AddComponent<BoxCollider>();
            solid.size = StoneSize;

            ProBuilderMesh mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, StoneSize);
            GameObject visual = mesh.gameObject;
            visual.name = "Visual";
            visual.layer = layer;
            visual.transform.SetParent(stone.transform, false);
            ApplyMaterial(mesh, material);
            RemoveColliders(visual);

            var crumble = stone.AddComponent<CrumbleStone>();
            crumble.Configure(solid, visual.GetComponent<MeshRenderer>());
            return crumble;
        }

        // Owned by the Master Client and handed on with it, like the match manager.
        private static NetworkObject CreateBridgeStatePrefab(CrumbleSettings settings)
        {
            var root = new GameObject("CrackerBridgeState");
            var networkObject = root.AddComponent<NetworkObject>();
            var flags = networkObject.Flags | NetworkObjectFlags.MasterClientObject;
            flags &= ~NetworkObjectFlags.AllowStateAuthorityOverride;
            flags &= ~NetworkObjectFlags.DestroyWhenStateAuthorityLeaves;
            networkObject.Flags = flags;

            var so = new SerializedObject(root.AddComponent<CrackerBridgeState>());
            so.FindProperty("settings").objectReferenceValue = settings;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, BridgeStatePrefabPath);
            Object.DestroyImmediate(root);
            Fusion.Editor.NetworkProjectConfigImporter.RebuildPrefabHash();
            return prefab.GetComponent<NetworkObject>();
        }
    }
}
#endif
