#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.ProBuilder;
using Fusion;
using FlagBandits.Gameplay;
using FlagBandits.Network;
using FlagBandits.Player;
using FlagBandits.UI;
using PlayerSettings = FlagBandits.Player.PlayerSettings;

namespace FlagBandits.Editor
{
    /// <summary>
    /// Builds Assets/_Project/Scenes/Map_SkyIslands.unity from docs/design/MAP_SKY_ISLANDS.md (spec v2): islands, cover,
    /// bases, flags, spawns, pickup pads and the map rules (build step 3). Bots are off. Falling, balloon flag, updrafts,
    /// NavMesh, rings, cannon and the new weapons come in later steps.
    /// Re-runnable: replaces the Map_SkyIslands root and saves the scene. Keeps the values in the settings assets.
    /// The scene is not added to Build Settings or RoomSettings until Rishi says so.
    /// </summary>
    public static partial class SkyIslandsBlockoutBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Map_SkyIslands.unity";
        private const string RootName = "Map_SkyIslands";
        private const string DevSessionName = "dev-sky"; // Own room, so it never meets a dev session of another map.
        private const string MaterialsDir = "Assets/_Project/Materials/Blockout";
        private const string PrefabsDir = "Assets/_Project/Prefabs";
        private const string SettingsDir = "Assets/_Project/Settings";
        private const string PlayerSettingsPath = SettingsDir + "/PlayerSettings.asset";
        private const string RoomSettingsPath = SettingsDir + "/RoomSettings.asset";
        private const string MapRulesPath = SettingsDir + "/MapRules_SkyIslands.asset";

        private enum GroupId { Walkable, Blockers, Cover, Pickups, Bases, Mortar, NavLinks, AirFeatures, Whales, CrackerBridge, Cannon }

        private enum MatId { Ground, Wall, Roof, Cover, Wood, TeamBlue, TeamRed, Interact }

        private enum Shape { Box, WedgeNegX, WedgePosZ }

        /// <summary>One spec table row. Names containing "_W_" also get a mirrored "_E_" twin.</summary>
        private readonly struct Piece
        {
            public readonly string Name;
            public readonly Vector3 Center;
            public readonly Vector3 Size;
            public readonly GroupId Group;
            public readonly MatId Material;
            public readonly Shape Shape;

            public Piece(string name, float cx, float cy, float cz, float sx, float sy, float sz, GroupId group, MatId material, Shape shape = Shape.Box)
            {
                Name = name;
                Center = new Vector3(cx, cy, cz);
                Size = new Vector3(sx, sy, sz);
                Group = group;
                Material = material;
                Shape = shape;
            }
        }

        private static readonly StaticEditorFlags MapStaticFlags =
            StaticEditorFlags.BatchingStatic |
            StaticEditorFlags.OccluderStatic |
            StaticEditorFlags.OccludeeStatic;

        // The spec gives no materials: islands are light, walls darker, cover brown, team colours on pedestal and spawn roof.
        private static readonly Piece[] Pieces =
        {
            // ---- Section 4: Home island (Blue, mirrored to Red) ----
            new Piece("HM_W_Island", -50f, -1.5f, 0f, 20f, 3f, 22f, GroupId.Walkable, MatId.Roof),
            new Piece("B_W_Pedestal", -50f, 0.5f, 0f, 5f, 1f, 5f, GroupId.Walkable, MatId.TeamBlue),
            new Piece("B_W_RampE", -46.25f, 0.5f, 0f, 2.5f, 1f, 2.5f, GroupId.Walkable, MatId.Wall, Shape.WedgeNegX),
            new Piece("B_W_RampS", -50f, 0.5f, -3.75f, 2.5f, 1f, 2.5f, GroupId.Walkable, MatId.Wall, Shape.WedgePosZ),
            new Piece("HM_W_SpawnScreen", -54.75f, 1.2f, 0f, 0.5f, 2.4f, 17f, GroupId.Blockers, MatId.Wall),
            new Piece("HM_W_WallBack", -59.75f, 1.5f, 0f, 0.5f, 3f, 22f, GroupId.Blockers, MatId.Wall),
            new Piece("HM_W_SpawnLip", -53.75f, 2.7f, 0f, 0.5f, 0.6f, 21f, GroupId.Blockers, MatId.Wall),
            new Piece("HM_W_WallN", -56.5f, 1.5f, 10.75f, 6f, 3f, 0.5f, GroupId.Blockers, MatId.Wall),
            new Piece("HM_W_WallS", -56.5f, 1.5f, -10.75f, 6f, 3f, 0.5f, GroupId.Blockers, MatId.Wall),
            new Piece("HM_W_SpawnRoof", -56.75f, 3.15f, 0f, 6.5f, 0.3f, 22f, GroupId.Blockers, MatId.TeamBlue),
            new Piece("HM_W_Cover_N", -42.7f, 0.6f, 5.5f, 0.6f, 1.2f, 3f, GroupId.Cover, MatId.Cover),
            new Piece("HM_W_Cover_S", -42.7f, 0.6f, -5.5f, 0.6f, 1.2f, 3f, GroupId.Cover, MatId.Cover),
            new Piece("PO_W_N", -38f, -6.75f, 8f, 4f, 1.5f, 6f, GroupId.Walkable, MatId.Roof),
            new Piece("PO_W_S", -38f, -6.75f, -8f, 4f, 1.5f, 6f, GroupId.Walkable, MatId.Roof),

            // ---- Section 5.1: Orchard ----
            new Piece("OR_W_Island", -25.5f, 0.5f, 0f, 15f, 3f, 14f, GroupId.Walkable, MatId.Roof),
            new Piece("OR_W_Trunk_1", -28.25f, 4f, 3.25f, 1.5f, 4f, 1.5f, GroupId.Blockers, MatId.Wood),
            new Piece("OR_W_Trunk_2", -23.25f, 4f, -3.25f, 1.5f, 4f, 1.5f, GroupId.Blockers, MatId.Wood),
            new Piece("OR_W_Crate", -20.4f, 2.6f, 2.5f, 1.2f, 1.2f, 2f, GroupId.Cover, MatId.Cover),

            // ---- Section 5.2: Root and Cellar ----
            new Piece("RT_W_Island", -22.25f, -8.75f, 0f, 11.5f, 1.5f, 8f, GroupId.Walkable, MatId.Roof),
            new Piece("RT_W_Stub", -22.4f, -7.25f, 0f, 1.2f, 1.5f, 1.2f, GroupId.Cover, MatId.Wood),
            new Piece("CE_Island", 0f, -9.75f, 0f, 16f, 1.5f, 16f, GroupId.Walkable, MatId.Roof),
            new Piece("CE_W_Barrel", -5.75f, -8.4f, 3.75f, 1.5f, 1.2f, 1.5f, GroupId.Cover, MatId.Cover),

            // ---- Section 5.3: Crown ----
            new Piece("K1_W_Island", -40.75f, 11.25f, 19f, 10.5f, 1.5f, 10f, GroupId.Walkable, MatId.Roof),
            new Piece("K1_W_Crate", -40.75f, 12.6f, 17.75f, 1.5f, 1.2f, 1.5f, GroupId.Cover, MatId.Cover),
            new Piece("K2_W_Island", -22.25f, 13.25f, 22f, 10.5f, 1.5f, 10f, GroupId.Walkable, MatId.Roof),
            new Piece("K2_W_Parapet", -22.5f, 14.3f, 17.35f, 3f, 0.6f, 0.3f, GroupId.Cover, MatId.Cover),
            new Piece("K2_W_Hut", -25f, 15.1f, 23.5f, 2f, 2.2f, 2f, GroupId.Blockers, MatId.Wall),
            new Piece("K3_Island", 0f, 15.25f, 25f, 18f, 1.5f, 10f, GroupId.Walkable, MatId.Roof),
            new Piece("K3_W_Crate", -5f, 16.6f, 24f, 1.2f, 1.2f, 2f, GroupId.Cover, MatId.Cover),

            // ---- Section 5.4: Pier ----
            new Piece("PR_W_Island", -38f, -0.75f, -23.5f, 12f, 1.5f, 9f, GroupId.Walkable, MatId.Roof),
            new Piece("PR_W_Crate", -40.4f, 0.6f, -25f, 1.2f, 1.2f, 2f, GroupId.Cover, MatId.Cover),

            // ---- Section 6.1: Donut and the cannon mount (a plain block until build step 11) ----
            new Piece("DO_N", 0f, 5f, 7f, 22f, 2f, 8f, GroupId.Walkable, MatId.Roof),
            new Piece("DO_S", 0f, 5f, -7f, 22f, 2f, 8f, GroupId.Walkable, MatId.Roof),
            new Piece("DO_W_Side", -7f, 5f, 0f, 8f, 2f, 6f, GroupId.Walkable, MatId.Roof),
            new Piece("DO_W_CoverSide", -8.3f, 6.6f, 0f, 0.6f, 1.2f, 3f, GroupId.Cover, MatId.Cover),
            new Piece("DO_W_CoverS", -4.5f, 6.6f, -8f, 3f, 1.2f, 0.6f, GroupId.Cover, MatId.Cover),
            new Piece("DO_C_CannonMount", 0f, 6.6f, 7.5f, 1.2f, 1.2f, 1.2f, GroupId.Cannon, MatId.Interact),
        };

        // Section 4: Blue positions. The spawn order is the spec's index order.
        private static readonly Vector3 BasePosition = new Vector3(-50f, 0f, 0f);
        private const float PedestalTopY = 1f;
        private const float SpawnX = -57.8f;
        private const float SpawnY = 1.1f;
        private static readonly float[] SpawnZ = { 0f, 1.8f, -1.8f, 3.6f, -3.6f };

        // Section 8.1: Blue pad positions. Only the shotgun exists so far, the other pads are markers.
        private static readonly Vector3 ShotgunPad = new Vector3(-26f, -7.95f, 0f);
        private static readonly Vector3 SmgPad = new Vector3(-30.5f, 2.05f, -4f);
        private static readonly Vector3 SmgPierPad = new Vector3(-34f, 0.05f, -21f);
        private static readonly Vector3 SniperPad = new Vector3(-19f, 14.05f, 24.5f);
        private static readonly Vector3 LauncherPad = new Vector3(0f, -8.95f, -5.5f); // single, in the Cellar

        // Sections 7.1 and 7.2: positions only. Radius of a ring and rise speed of an updraft are settings values.
        private static readonly (string Name, Vector3 Bottom, float Radius, float Height)[] Updrafts =
        {
            ("UP_C_Donut", new Vector3(0f, -9f, 0f), 2.5f, 17f),      // y -9 to 8
            ("UP_W_Geyser", new Vector3(-50f, -6f, 13.5f), 2.5f, 18f), // y -6 to 12
            ("UP_E_Geyser", new Vector3(50f, -6f, 13.5f), 2.5f, 18f),
        };

        private static readonly Vector3 RingAxis = Vector3.right; // Rings face along X and work both ways.
        private static readonly (string Name, Vector3 Center)[] Rings =
        {
            ("RING_1", new Vector3(-24f, 5.5f, -24f)),
            ("RING_2", new Vector3(-12f, 5.5f, -24f)),
            ("RING_3", new Vector3(0f, 5.5f, -24f)),
            ("RING_4", new Vector3(12f, 5.5f, -24f)),
            ("RING_5", new Vector3(24f, 5.5f, -24f)),
        };

        /// <summary>
        /// TODO after the jetpack branch is merged: AirFeatureBuilder comes from there. Call it here:
        /// foreach (var u in Updrafts) AirFeatureBuilder.CreateUpdraft(u.Name, u.Bottom, u.Radius, u.Height, parent);
        /// foreach (var r in Rings) AirFeatureBuilder.CreateRing(r.Name, r.Center, RingAxis, parent);
        /// </summary>
        private static void CreateAirFeatures(Transform parent)
        {
        }

        // Later steps add their part of the map in their own file.
        static partial void AddCrackerBridge(Transform parent, Dictionary<MatId, Material> materials);
        static partial void AddWhales(Transform parent);

        [MenuItem("Flag Bandits/Build Sky Islands Blockout")]
        public static void BuildFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        /// <summary>Builds without asking to save open scenes first. Unsaved changes in them are lost.</summary>
        public static void Build()
        {
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            // Fusion gives scene objects an id when the scene is saved, and that fails in a scene that has no file yet.
            if (string.IsNullOrEmpty(scene.path)) EditorSceneManager.SaveScene(scene, ScenePath);

            // Loaded after the scene, because opening one unloads assets that nothing uses yet.
            Dictionary<MatId, Material> materials = LoadMaterials();

            GameObject oldMap = GameObject.Find(RootName);
            if (oldMap != null) UnityEngine.Object.DestroyImmediate(oldMap);

            var root = new GameObject(RootName);
            Dictionary<GroupId, Transform> groups = CreateGroups(root.transform);

            foreach (Piece piece in Pieces)
            {
                CreatePiece(piece, false, groups[piece.Group], materials);
                if (piece.Name.Contains("_W_")) CreatePiece(piece, true, groups[piece.Group], materials);
            }

            CreatePickups(groups[GroupId.Pickups], materials);

            Transform spawnA = CreateTeamBase("Base_TeamA", Team.TeamA, groups[GroupId.Bases]);
            Transform spawnB = CreateTeamBase("Base_TeamB", Team.TeamB, groups[GroupId.Bases]);
            SetupNetworkingAndCamera(spawnA, spawnB);
            SetupMapRules();

            AddCrackerBridge(groups[GroupId.CrackerBridge], materials);
            AddWhales(groups[GroupId.Whales]);
            CreateAirFeatures(groups[GroupId.AirFeatures]);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SkyIslandsBlockoutBuilder] Built {ScenePath}.");
        }

        private static Dictionary<GroupId, Transform> CreateGroups(Transform root)
        {
            var groups = new Dictionary<GroupId, Transform>();
            foreach (GroupId id in Enum.GetValues(typeof(GroupId)))
            {
                var group = new GameObject(id.ToString());
                group.transform.SetParent(root, false);
                groups[id] = group.transform;
            }
            return groups;
        }

        private static void CreatePiece(Piece piece, bool east, Transform parent, Dictionary<MatId, Material> materials)
        {
            MatId material = east && piece.Material == MatId.TeamBlue ? MatId.TeamRed : piece.Material;
            bool isWedge = piece.Shape != Shape.Box;

            ProBuilderMesh mesh = isWedge
                ? CreateWedgeMesh(piece.Size, GetHighDirection(piece.Shape, east))
                : ShapeGenerator.GenerateCube(PivotLocation.Center, piece.Size);

            GameObject go = mesh.gameObject;
            go.name = east ? piece.Name.Replace("_W_", "_E_") : piece.Name;
            go.transform.SetParent(parent, false);
            go.transform.position = Mirror(piece.Center, east);
            ApplyMaterial(mesh, materials[material]);
            RemoveColliders(go);

            if (isWedge) go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            else go.AddComponent<BoxCollider>().size = piece.Size;

            GameObjectUtility.SetStaticEditorFlags(go, MapStaticFlags);
        }

        private static Vector3 GetHighDirection(Shape shape, bool east)
        {
            if (shape == Shape.WedgeNegX) return east ? Vector3.right : Vector3.left;
            return Vector3.forward;
        }

        /// <summary>A ramp that fills the box "size" and rises towards highDirection (a world axis).</summary>
        private static ProBuilderMesh CreateWedgeMesh(Vector3 size, Vector3 highDirection)
        {
            // Built rising towards +X, then turned. A quarter turn swaps the box's X and Z.
            Quaternion turn = Quaternion.FromToRotation(Vector3.right, highDirection);
            if (highDirection == Vector3.left) turn = Quaternion.Euler(0f, 180f, 0f);
            bool alongZ = Mathf.Abs(highDirection.z) > 0.5f;
            float hx = (alongZ ? size.z : size.x) * 0.5f;
            float hy = size.y * 0.5f;
            float hz = (alongZ ? size.x : size.z) * 0.5f;

            Vector3 lowS = turn * new Vector3(-hx, -hy, -hz);
            Vector3 lowN = turn * new Vector3(-hx, -hy, hz);
            Vector3 baseS = turn * new Vector3(hx, -hy, -hz);
            Vector3 baseN = turn * new Vector3(hx, -hy, hz);
            Vector3 topS = turn * new Vector3(hx, hy, -hz);
            Vector3 topN = turn * new Vector3(hx, hy, hz);

            var vertices = new[]
            {
                topS, lowS, lowN, topN,     // slope
                topN, baseN, baseS, topS,   // back
                topS, baseS, lowS,          // side
                topN, lowN, baseN,          // side
                lowS, baseS, baseN, lowN    // bottom
            };
            var faces = new[]
            {
                new Face(new[] { 0, 1, 2, 0, 2, 3 }),
                new Face(new[] { 4, 5, 6, 4, 6, 7 }),
                new Face(new[] { 8, 9, 10 }),
                new Face(new[] { 11, 12, 13 }),
                new Face(new[] { 14, 15, 16, 14, 16, 17 })
            };
            return ProBuilderMesh.Create(vertices, faces);
        }

        private static void CreatePickups(Transform parent, Dictionary<MatId, Material> materials)
        {
            Material real = materials[MatId.Interact];
            Material markerOnly = materials[MatId.Wall];
            for (int side = 0; side < 2; side++)
            {
                bool east = side == 1;
                string suffix = east ? "_E" : "_W";
                CreatePickup("PK_Shotgun" + suffix, Mirror(ShotgunPad, east), PickupType.Shotgun, parent, real);
                CreatePad("PK_SMG" + suffix, Mirror(SmgPad, east), parent, markerOnly);
                CreatePad("PK_SMG_Pier" + suffix, Mirror(SmgPierPad, east), parent, markerOnly);
                CreatePad("PK_Sniper" + suffix, Mirror(SniperPad, east), parent, markerOnly);
            }
            CreatePad("PK_GrenadeLauncher", LauncherPad, parent, markerOnly);
        }

        /// <summary>A flat plate without a collider.</summary>
        private static GameObject CreatePad(string name, Vector3 position, Transform parent, Material material)
        {
            ProBuilderMesh mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(1.2f, 0.1f, 1.2f));
            GameObject pad = mesh.gameObject;
            pad.name = name;
            pad.transform.SetParent(parent, false);
            pad.transform.position = position;
            ApplyMaterial(mesh, material);
            RemoveColliders(pad);
            return pad;
        }

        private static void CreatePickup(string name, Vector3 position, PickupType type, Transform parent, Material material)
        {
            GameObject pad = CreatePad(name, position, parent, material);
            pad.AddComponent<PickupSpawnPoint>().Configure(type);

            var trigger = new GameObject($"{name}_Trigger");
            trigger.transform.SetParent(pad.transform, false);
            trigger.transform.localPosition = Vector3.up;
            var sphere = trigger.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 1f;
        }

        /// <summary>Creates the TeamBaseZone with its flag spot and spawn points. Returns the first spawn point.</summary>
        private static Transform CreateTeamBase(string name, Team team, Transform parent)
        {
            bool east = team == Team.TeamB;
            var baseObject = new GameObject(name);
            baseObject.transform.SetParent(parent, false);
            baseObject.transform.position = Mirror(BasePosition, east);

            var pedestal = new GameObject("FlagPedestal");
            pedestal.transform.SetParent(baseObject.transform, false);
            pedestal.transform.localPosition = Vector3.up * PedestalTopY;

            var so = new SerializedObject(baseObject.AddComponent<TeamBaseZone>());
            so.FindProperty("team").intValue = (int)team;
            so.FindProperty("flagPedestal").objectReferenceValue = pedestal.transform;
            SerializedProperty spawns = so.FindProperty("spawnPoints");
            spawns.arraySize = SpawnZ.Length;

            Transform first = null;
            for (int i = 0; i < SpawnZ.Length; i++)
            {
                var spawn = new GameObject($"SpawnPoint_{(east ? "B" : "A")}_{i}");
                spawn.transform.SetParent(baseObject.transform, false);
                spawn.transform.position = Mirror(new Vector3(SpawnX, SpawnY, SpawnZ[i]), east);
                spawn.transform.rotation = Quaternion.Euler(0f, east ? -90f : 90f, 0f);
                spawns.GetArrayElementAtIndex(i).objectReferenceValue = spawn.transform;
                if (first == null) first = spawn.transform;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return first;
        }

        // No bot prefab and no bot settings are wired, so no bots start until build step 8.
        private static void SetupNetworkingAndCamera(Transform spawnA, Transform spawnB)
        {
            var bootstrap = UnityEngine.Object.FindAnyObjectByType<NetworkBootstrap>();
            if (bootstrap == null)
            {
                bootstrap = new GameObject("NetworkBootstrap", typeof(CtfDebugHud)).AddComponent<NetworkBootstrap>();
            }

            var so = new SerializedObject(bootstrap);
            SetPrefab(so, "playerPrefab", "Player");
            SetPrefab(so, "matchManagerPrefab", "MatchManager");
            SetPrefab(so, "flagBluePrefab", "Flag_Blue");
            SetPrefab(so, "flagRedPrefab", "Flag_Red");
            SetPrefab(so, "pickupPrefab", "WeaponPickup");
            so.FindProperty("sessionName").stringValue = DevSessionName;
            var roomSettings = AssetDatabase.LoadAssetAtPath<RoomSettings>(RoomSettingsPath);
            if (roomSettings != null) so.FindProperty("fixedRegion").stringValue = roomSettings.fixedRegion;

            SerializedProperty spawns = so.FindProperty("spawnPoints");
            spawns.arraySize = 2;
            spawns.GetArrayElementAtIndex(0).objectReferenceValue = spawnA;
            spawns.GetArrayElementAtIndex(1).objectReferenceValue = spawnB;
            so.ApplyModifiedPropertiesWithoutUndo();

            if (UnityEngine.Object.FindAnyObjectByType<CrosshairUI>() == null)
            {
                new GameObject("CrosshairUI").AddComponent<CrosshairUI>();
            }
            GameHudSetup.EnsureGameHudInCurrentScene(); // The HUD also adds the TeamMaterialSwapper.

            Camera camera = Camera.main;
            if (camera == null) return;
            if (!camera.TryGetComponent(out ThirdPersonCamera follow)) follow = camera.gameObject.AddComponent<ThirdPersonCamera>();
            follow.Settings = AssetDatabase.LoadAssetAtPath<PlayerSettings>(PlayerSettingsPath);
        }

        private static void SetPrefab(SerializedObject bootstrap, string property, string prefabName)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/{prefabName}.prefab");
            if (prefab == null) Debug.LogError($"[SkyIslandsBlockoutBuilder] Prefab {prefabName} not found.");
            else bootstrap.FindProperty(property).objectReferenceValue = prefab.GetComponent<NetworkObject>();
        }

        private static void SetupMapRules()
        {
            MapRules rules = LoadOrCreate<MapRules>(MapRulesPath);
            rules.jetpackEnabled = true;
            EditorUtility.SetDirty(rules);

            var source = UnityEngine.Object.FindAnyObjectByType<MapRulesSource>();
            if (source == null) source = new GameObject("MapRules").AddComponent<MapRulesSource>();
            var so = new SerializedObject(source);
            so.FindProperty("rules").objectReferenceValue = rules;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // Shares Ruined Town's blockout materials. TeamMaterialSwapper finds M_TeamBlue and M_TeamRed by name.
        private static Dictionary<MatId, Material> LoadMaterials()
        {
            var materials = new Dictionary<MatId, Material>();
            foreach (MatId id in Enum.GetValues(typeof(MatId)))
            {
                string path = $"{MaterialsDir}/M_{id}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null) Debug.LogError($"[SkyIslandsBlockoutBuilder] Material {path} not found.");
                materials[id] = material;
            }
            return materials;
        }

        private static void ApplyMaterial(ProBuilderMesh mesh, Material material)
        {
            mesh.SetMaterial(mesh.faces, material);
            mesh.ToMesh();
            mesh.Refresh();
            mesh.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void RemoveColliders(GameObject go)
        {
            foreach (Collider collider in go.GetComponents<Collider>()) UnityEngine.Object.DestroyImmediate(collider);
        }

        private static Vector3 Mirror(Vector3 blue, bool east)
        {
            return east ? new Vector3(-blue.x, blue.y, blue.z) : blue;
        }
    }
}
#endif
