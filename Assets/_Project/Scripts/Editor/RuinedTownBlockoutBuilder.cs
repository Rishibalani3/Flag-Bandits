#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.ProBuilder;
using Unity.AI.Navigation;
using Fusion;
using FlagBandits.Gameplay;
using FlagBandits.Network;
using FlagBandits.Player;
using FlagBandits.UI;

namespace FlagBandits.Editor
{
    /// <summary>
    /// Builds Assets/_Project/Scenes/Map_RuinedTown.unity directly from docs/design/MAP_RUINED_TOWN.md (spec v2).
    /// Re-runnable: replaces any existing Map_RuinedTown root and saves the scene + baked NavMesh.
    /// </summary>
    public static class RuinedTownBlockoutBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Map_RuinedTown.unity";
        private const string MaterialsDir = "Assets/_Project/Materials/Blockout";
        private const string PlayerSettingsPath = "Assets/_Project/Settings/PlayerSettings.asset";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        private const string MatchManagerPrefabPath = "Assets/_Project/Prefabs/MatchManager.prefab";
        private const string FlagBluePrefabPath = "Assets/_Project/Prefabs/Flag_Blue.prefab";
        private const string FlagRedPrefabPath = "Assets/_Project/Prefabs/Flag_Red.prefab";
        private const string PickupPrefabPath = "Assets/_Project/Prefabs/WeaponPickup.prefab";
        private const string DoorPrefabPath = "Assets/_Project/Prefabs/LockableDoor.prefab";
        private const string MortarPrefabPath = "Assets/_Project/Prefabs/CenterMortar.prefab";

        private enum GroupId
        {
            Walkable,
            Blockers,
            Cover,
            Ladders,
            Doors,
            Pickups,
            Bases,
            Mortar,
            NavLinks
        }

        private enum MatId
        {
            Ground,
            Wall,
            Roof,
            Cover,
            Wood,
            TeamBlue,
            TeamRed,
            Interact
        }

        private enum ColliderMode
        {
            Box,
            None
        }

        private enum WedgeHighEdge
        {
            NegX,
            PosX,
            PosZ,
            NegZ
        }

        private readonly struct BoxSpec
        {
            public readonly string Name;
            public readonly Vector3 Center;
            public readonly Vector3 Size;
            public readonly Vector3 Euler;
            public readonly GroupId Group;
            public readonly MatId Material;
            public readonly bool MirrorEast;
            public readonly ColliderMode Collider;

            public BoxSpec(
                string name,
                Vector3 center,
                Vector3 size,
                GroupId group,
                MatId material,
                bool mirrorEast = false,
                Vector3 euler = default,
                ColliderMode collider = ColliderMode.Box)
            {
                Name = name;
                Center = center;
                Size = size;
                Euler = euler;
                Group = group;
                Material = material;
                MirrorEast = mirrorEast;
                Collider = collider;
            }
        }

        private readonly struct LadderSpec
        {
            public readonly string BaseName;
            public readonly Vector3 BlueMeshCenter;
            public readonly Vector3 MeshSize;
            public readonly Vector3 BlueTriggerCenter;
            public readonly Vector3 TriggerSize;
            public readonly Vector3 BlueClimbDir;
            public readonly float TopY;
            public readonly float TopStepDistance;

            public LadderSpec(
                string baseName,
                Vector3 blueMeshCenter,
                Vector3 meshSize,
                Vector3 blueTriggerCenter,
                Vector3 triggerSize,
                Vector3 blueClimbDir,
                float topY,
                float topStepDistance)
            {
                BaseName = baseName;
                BlueMeshCenter = blueMeshCenter;
                MeshSize = meshSize;
                BlueTriggerCenter = blueTriggerCenter;
                TriggerSize = triggerSize;
                BlueClimbDir = blueClimbDir;
                TopY = topY;
                TopStepDistance = topStepDistance;
            }
        }

        private readonly struct NavLinkSpec
        {
            public readonly string BaseName;
            public readonly Vector3 BlueStart;
            public readonly Vector3 BlueEnd;
            public readonly float Width;
            public readonly bool Bidirectional;
            public readonly bool UseLadderArea;

            public NavLinkSpec(string baseName, Vector3 blueStart, Vector3 blueEnd, float width, bool bidirectional, bool useLadderArea)
            {
                BaseName = baseName;
                BlueStart = blueStart;
                BlueEnd = blueEnd;
                Width = width;
                Bidirectional = bidirectional;
                UseLadderArea = useLadderArea;
            }
        }

        private static readonly StaticEditorFlags MapStaticFlags =
            StaticEditorFlags.BatchingStatic |
            StaticEditorFlags.OccluderStatic |
            StaticEditorFlags.OccludeeStatic;

        private static readonly BoxSpec[] BoxSpecs =
        {
            // ---- Section 4: Global geometry ----
            new BoxSpec("ENV_Ground", new Vector3(0f, -0.25f, 0f), new Vector3(82f, 0.5f, 52f), GroupId.Walkable, MatId.Ground),
            new BoxSpec("ENV_Wall_N", new Vector3(0f, 5f, 25.25f), new Vector3(81f, 10f, 0.5f), GroupId.Blockers, MatId.Wall),
            new BoxSpec("ENV_Wall_S", new Vector3(0f, 5f, -25.25f), new Vector3(81f, 10f, 0.5f), GroupId.Blockers, MatId.Wall),
            new BoxSpec("ENV_Wall_W", new Vector3(-40.25f, 5f, 0f), new Vector3(0.5f, 10f, 51f), GroupId.Blockers, MatId.Wall),
            new BoxSpec("ENV_Wall_E", new Vector3(40.25f, 5f, 0f), new Vector3(0.5f, 10f, 51f), GroupId.Blockers, MatId.Wall),
            new BoxSpec("ENV_Backdrop_N", new Vector3(0f, 4.5f, 21.5f), new Vector3(80f, 9f, 7f), GroupId.Blockers, MatId.Wall),
            new BoxSpec("ENV_BackRow_S", new Vector3(0f, 3f, -21.5f), new Vector3(56f, 6f, 7f), GroupId.Blockers, MatId.Wall),

            // ---- Section 5: Bases (Blue _W mirrored to Red _E) ----
            new BoxSpec("B_W_WallE_N", new Vector3(-28.25f, 1.5f, 6.75f), new Vector3(0.5f, 3f, 8.5f), GroupId.Blockers, MatId.Wall, mirrorEast: true),
            new BoxSpec("B_W_WallE_S", new Vector3(-28.25f, 1.5f, -6.75f), new Vector3(0.5f, 3f, 8.5f), GroupId.Blockers, MatId.Wall, mirrorEast: true),
            new BoxSpec("B_W_WallS_W", new Vector3(-37.75f, 1.5f, -11.25f), new Vector3(4.5f, 3f, 0.5f), GroupId.Blockers, MatId.Wall, mirrorEast: true),
            new BoxSpec("B_W_WallS_E", new Vector3(-30.25f, 1.5f, -11.25f), new Vector3(4.5f, 3f, 0.5f), GroupId.Blockers, MatId.Wall, mirrorEast: true),
            new BoxSpec("B_W_Pedestal", new Vector3(-34f, 0.5f, 0f), new Vector3(5f, 1f, 5f), GroupId.Walkable, MatId.TeamBlue, mirrorEast: true),
            new BoxSpec("B_W_Cover_N", new Vector3(-30.5f, 0.6f, 6f), new Vector3(0.6f, 1.2f, 3f), GroupId.Cover, MatId.Cover, mirrorEast: true),
            new BoxSpec("B_W_Cover_S", new Vector3(-30.5f, 0.6f, -6f), new Vector3(0.6f, 1.2f, 3f), GroupId.Cover, MatId.Cover, mirrorEast: true),
            new BoxSpec("B_W_FloorTint", new Vector3(-34f, 0.005f, 0f), new Vector3(11.5f, 0.01f, 21.5f), GroupId.Walkable, MatId.TeamBlue, mirrorEast: true, collider: ColliderMode.None),

            // ---- Section 6.1: Rooftop lane (north) ----
            new BoxSpec("R_W_Lookout", new Vector3(-34f, 2.25f, 14.5f), new Vector3(12f, 4.5f, 7f), GroupId.Walkable, MatId.Roof, mirrorEast: true),
            new BoxSpec("R_W_N1", new Vector3(-24.5f, 2.25f, 12f), new Vector3(7f, 4.5f, 12f), GroupId.Walkable, MatId.Roof, mirrorEast: true),
            new BoxSpec("R_W_N2", new Vector3(-15f, 2.75f, 12f), new Vector3(6f, 5.5f, 12f), GroupId.Walkable, MatId.Roof, mirrorEast: true),
            new BoxSpec("C_TownHall", new Vector3(0f, 2.5f, 13.5f), new Vector3(20f, 5f, 9f), GroupId.Walkable, MatId.Roof),
            new BoxSpec("P_W2", new Vector3(-19.5f, 4.9f, 12f), new Vector3(3.8f, 0.2f, 1.6f), GroupId.Walkable, MatId.Wood, mirrorEast: true, euler: new Vector3(0f, 0f, 18.4f)),
            new BoxSpec("P_W3", new Vector3(-11f, 5.15f, 12f), new Vector3(2.7f, 0.2f, 2.0f), GroupId.Walkable, MatId.Wood, mirrorEast: true, euler: new Vector3(0f, 0f, -14.0f)),

            // Roof cover
            new BoxSpec("RC_W_Tank", new Vector3(-37f, 5.5f, 15f), new Vector3(2f, 2f, 2f), GroupId.Cover, MatId.Cover, mirrorEast: true),
            new BoxSpec("RC_W_Hut", new Vector3(-25.5f, 5.6f, 14f), new Vector3(2.5f, 2.2f, 2.5f), GroupId.Cover, MatId.Cover, mirrorEast: true),
            new BoxSpec("RC_W_Chimney", new Vector3(-15.5f, 6.25f, 15f), new Vector3(1f, 1.5f, 1f), GroupId.Cover, MatId.Cover, mirrorEast: true),
            new BoxSpec("RC_W_Parapet", new Vector3(-14f, 5.8f, 6.3f), new Vector3(3f, 0.6f, 0.3f), GroupId.Cover, MatId.Cover, mirrorEast: true),
            new BoxSpec("RC_W_Skylight", new Vector3(-5f, 5.4f, 14f), new Vector3(2f, 0.8f, 2f), GroupId.Cover, MatId.Cover, mirrorEast: true),

            // ---- Section 6.2: Main street (center) ----
            new BoxSpec("ST_W_Car1", new Vector3(-25f, 0.75f, 3.2f), new Vector3(4.2f, 1.5f, 1.9f), GroupId.Cover, MatId.Cover, mirrorEast: true),
            new BoxSpec("ST_W_Car2", new Vector3(-17f, 0.75f, -3.2f), new Vector3(4.2f, 1.5f, 1.9f), GroupId.Cover, MatId.Cover, mirrorEast: true),
            new BoxSpec("ST_W_Rubble", new Vector3(-21f, 0.5f, 0f), new Vector3(1f, 1f, 3f), GroupId.Cover, MatId.Cover, mirrorEast: true),

            // ---- Section 6.3: Market alleys (south) ----
            new BoxSpec("AL_W_Shop1", new Vector3(-24.75f, 2.25f, -10f), new Vector3(6.5f, 4.5f, 8f), GroupId.Blockers, MatId.Wall, mirrorEast: true),
            new BoxSpec("AL_W_Shop2", new Vector3(-15.25f, 2.25f, -10f), new Vector3(6.5f, 4.5f, 8f), GroupId.Blockers, MatId.Wall, mirrorEast: true),
            new BoxSpec("AL_W_CorridorRoof", new Vector3(-20f, 4.1f, -16f), new Vector3(16f, 0.2f, 4f), GroupId.Blockers, MatId.Roof, mirrorEast: true),
            new BoxSpec("AL_W_Crate", new Vector3(-23.5f, 0.5f, -17.2f), new Vector3(1.2f, 1f, 1.2f), GroupId.Cover, MatId.Cover, mirrorEast: true),
            new BoxSpec("AL_W_DoorFrame1_A", new Vector3(-26f, 2f, -17.6f), new Vector3(0.4f, 4f, 0.8f), GroupId.Blockers, MatId.Wall, mirrorEast: true),
            new BoxSpec("AL_W_DoorFrame1_B", new Vector3(-26f, 2f, -14.4f), new Vector3(0.4f, 4f, 0.8f), GroupId.Blockers, MatId.Wall, mirrorEast: true),
            new BoxSpec("AL_W_DoorFrame1_Top", new Vector3(-26f, 3.3f, -16f), new Vector3(0.4f, 1.4f, 2.4f), GroupId.Blockers, MatId.Wall, mirrorEast: true),
            new BoxSpec("AL_W_DoorFrame2_A", new Vector3(-14f, 2f, -17.6f), new Vector3(0.4f, 4f, 0.8f), GroupId.Blockers, MatId.Wall, mirrorEast: true),
            new BoxSpec("AL_W_DoorFrame2_B", new Vector3(-14f, 2f, -14.4f), new Vector3(0.4f, 4f, 0.8f), GroupId.Blockers, MatId.Wall, mirrorEast: true),
            new BoxSpec("AL_W_DoorFrame2_Top", new Vector3(-14f, 3.3f, -16f), new Vector3(0.4f, 1.4f, 2.4f), GroupId.Blockers, MatId.Wall, mirrorEast: true),
            new BoxSpec("YD_W_Cover", new Vector3(-34f, 0.6f, -17f), new Vector3(3f, 1.2f, 0.6f), GroupId.Cover, MatId.Cover, mirrorEast: true),
            new BoxSpec("YD_W_Crate", new Vector3(-30.5f, 0.75f, -21.5f), new Vector3(1.5f, 1.5f, 1.5f), GroupId.Cover, MatId.Cover, mirrorEast: true),

            // ---- Section 8.1: Square ----
            new BoxSpec("SQ_W_LowWall", new Vector3(-8f, 0.5f, 4f), new Vector3(0.6f, 1f, 3f), GroupId.Cover, MatId.Cover, mirrorEast: true),
            new BoxSpec("SQ_W_Crate", new Vector3(-8f, 0.75f, -5f), new Vector3(1.5f, 1.5f, 1.5f), GroupId.Cover, MatId.Cover, mirrorEast: true),

            // ---- Section 8.2: Clock Tower ----
            new BoxSpec("C_Tower", new Vector3(0f, 4f, 0f), new Vector3(5f, 8f, 5f), GroupId.Walkable, MatId.Roof),
            new BoxSpec("C_Parapet_N", new Vector3(0f, 8.3f, 2.35f), new Vector3(5f, 0.6f, 0.3f), GroupId.Blockers, MatId.Wall),
            new BoxSpec("C_Parapet_S", new Vector3(0f, 8.3f, -2.35f), new Vector3(5f, 0.6f, 0.3f), GroupId.Blockers, MatId.Wall),
            new BoxSpec("C_Parapet_W_N", new Vector3(-2.35f, 8.3f, 1.45f), new Vector3(0.3f, 0.6f, 1.5f), GroupId.Blockers, MatId.Wall, mirrorEast: true),
            new BoxSpec("C_Parapet_W_S", new Vector3(-2.35f, 8.3f, -1.45f), new Vector3(0.3f, 0.6f, 1.5f), GroupId.Blockers, MatId.Wall, mirrorEast: true),
            new BoxSpec("C_MortarMount", new Vector3(0f, 8.6f, 0f), new Vector3(1.2f, 1.2f, 1.2f), GroupId.Mortar, MatId.Interact),
            new BoxSpec("C_ClockFace_N", new Vector3(0f, 6.5f, 2.55f), new Vector3(2f, 2f, 0.1f), GroupId.Blockers, MatId.Interact, collider: ColliderMode.None),
            new BoxSpec("C_ClockFace_S", new Vector3(0f, 6.5f, -2.55f), new Vector3(2f, 2f, 0.1f), GroupId.Blockers, MatId.Interact, collider: ColliderMode.None),
            new BoxSpec("C_ClockFace_W", new Vector3(-2.55f, 6.5f, 0f), new Vector3(0.1f, 2f, 2f), GroupId.Blockers, MatId.Interact, mirrorEast: true, collider: ColliderMode.None),

            // ---- Section 8.4: Market Hall ----
            new BoxSpec("C_HallRoof", new Vector3(0f, 4.1f, -14f), new Vector3(24f, 0.2f, 8f), GroupId.Blockers, MatId.Roof),
            new BoxSpec("C_HallPillar_W2", new Vector3(-10.5f, 2f, -10.3f), new Vector3(0.6f, 4f, 0.6f), GroupId.Blockers, MatId.Wall, mirrorEast: true),
            new BoxSpec("C_HallPillar_W1", new Vector3(-3.5f, 2f, -10.3f), new Vector3(0.6f, 4f, 0.6f), GroupId.Blockers, MatId.Wall, mirrorEast: true),
            new BoxSpec("C_HallStall_W", new Vector3(-5f, 0.5f, -15f), new Vector3(3f, 1f, 1.2f), GroupId.Cover, MatId.Cover, mirrorEast: true),
            new BoxSpec("C_HallStall_C", new Vector3(0f, 0.6f, -14f), new Vector3(1.5f, 1.2f, 1.5f), GroupId.Cover, MatId.Cover),
        };

        private static readonly LadderSpec[] LadderSpecs =
        {
            new LadderSpec("L1", new Vector3(-37f, 2.25f, 10.9f), new Vector3(1f, 4.5f, 0.2f), new Vector3(-37f, 2.75f, 10.5f), new Vector3(1.2f, 5.5f, 0.8f), Vector3.forward, 4.5f, 1.3f),
            new LadderSpec("L2", new Vector3(-22f, 2.25f, 5.9f), new Vector3(1f, 4.5f, 0.2f), new Vector3(-22f, 2.75f, 5.5f), new Vector3(1.2f, 5.5f, 0.8f), Vector3.forward, 4.5f, 1.3f),
            new LadderSpec("L3", new Vector3(-6f, 2.5f, 8.9f), new Vector3(1f, 5f, 0.2f), new Vector3(-6f, 3f, 8.5f), new Vector3(1.2f, 6f, 0.8f), Vector3.forward, 5.0f, 1.3f),
            new LadderSpec("L4", new Vector3(-2.6f, 4f, 0f), new Vector3(0.2f, 8f, 1f), new Vector3(-3.0f, 4.5f, 0f), new Vector3(0.8f, 9f, 1.2f), Vector3.right, 8.0f, 1.4f),
        };

        private static readonly NavLinkSpec[] NavLinkSpecs =
        {
            new NavLinkSpec("LINK_L1", new Vector3(-37f, 0f, 10.2f), new Vector3(-37f, 4.5f, 11.8f), 0.8f, true, true),
            new NavLinkSpec("LINK_L2", new Vector3(-22f, 0f, 5.2f), new Vector3(-22f, 4.5f, 6.8f), 0.8f, true, true),
            new NavLinkSpec("LINK_L3", new Vector3(-6f, 0f, 8.2f), new Vector3(-6f, 5f, 9.8f), 0.8f, true, true),
            new NavLinkSpec("LINK_L4", new Vector3(-3.3f, 0f, 0f), new Vector3(-1.6f, 8f, 0f), 0.8f, true, true),
            new NavLinkSpec("DROP_1", new Vector3(-32f, 4.5f, 11.4f), new Vector3(-32f, 0f, 9.6f), 1.0f, false, false),
            new NavLinkSpec("DROP_2", new Vector3(-16f, 5.5f, 6.4f), new Vector3(-16f, 0f, 4.6f), 1.0f, false, false),
            new NavLinkSpec("DROP_3", new Vector3(-12.4f, 5.5f, 7.5f), new Vector3(-10.8f, 0f, 7.5f), 1.0f, false, false),
            new NavLinkSpec("DROP_4", new Vector3(-3f, 5f, 9.4f), new Vector3(-3f, 0f, 7.8f), 1.0f, false, false),
        };

        [MenuItem("Flag Bandits/Build Ruined Town Blockout")]
        public static void BuildRuinedTownBlockout()
        {
            EnsureFolder("Assets/_Project/Materials", "Blockout");
            EnsureFolder("Assets/_Project", "Scenes");

            int ladderLayer = EnsureTagAndLayer("Ladder", "Ladder");
            int ladderNavArea = EnsureNavMeshConfiguration();
            EnsurePlayerSettingsLadderSpeed();

            Dictionary<MatId, Material> materials = CreateOrLoadMaterials();

            // Load existing scene or create a clean scene with DefaultGameObjects.
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Re-runnable: delete any existing Map_RuinedTown root first.
            GameObject existingMap = GameObject.Find("Map_RuinedTown");
            if (existingMap != null)
            {
                UnityEngine.Object.DestroyImmediate(existingMap);
            }

            GameObject mapRoot = new GameObject("Map_RuinedTown");
            var surface = mapRoot.AddComponent<NavMeshSurface>();
            surface.agentTypeID = 0;
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

            Dictionary<GroupId, Transform> groups = new Dictionary<GroupId, Transform>();
            foreach (GroupId gid in Enum.GetValues(typeof(GroupId)))
            {
                GameObject g = new GameObject(gid.ToString());
                g.transform.SetParent(mapRoot.transform, false);
                groups[gid] = g.transform;

                if (gid == GroupId.Blockers || gid == GroupId.Cover)
                {
                    var mod = g.AddComponent<NavMeshModifier>();
                    mod.overrideArea = true;
                    mod.area = 1; // Not Walkable
                    mod.applyToChildren = true;
                }
            }

            // Build all boxes from the spec table (plus mirrored _E twins).
            foreach (var spec in BoxSpecs)
            {
                CreateSpecBox(spec, isEastMirror: false, groups[spec.Group], materials);
                if (spec.MirrorEast)
                {
                    CreateSpecBox(spec, isEastMirror: true, groups[spec.Group], materials);
                }
            }

            // Build the 4 base ramp wedges.
            CreateWedge("B_W_RampE", new Vector3(-30.25f, 0.5f, 0f), new Vector3(2.5f, 1f, 2.5f), WedgeHighEdge.NegX, groups[GroupId.Walkable], materials[MatId.Roof]);
            CreateWedge("B_E_RampE", new Vector3(30.25f, 0.5f, 0f), new Vector3(2.5f, 1f, 2.5f), WedgeHighEdge.PosX, groups[GroupId.Walkable], materials[MatId.Roof]);
            CreateWedge("B_W_RampS", new Vector3(-34f, 0.5f, -3.75f), new Vector3(2.5f, 1f, 2.5f), WedgeHighEdge.PosZ, groups[GroupId.Walkable], materials[MatId.Roof]);
            CreateWedge("B_E_RampS", new Vector3(34f, 0.5f, -3.75f), new Vector3(2.5f, 1f, 2.5f), WedgeHighEdge.PosZ, groups[GroupId.Walkable], materials[MatId.Roof]);

            // Build ladders (L1-L4 W/E).
            foreach (var ladder in LadderSpecs)
            {
                CreateLadder(ladder, isEastMirror: false, groups[GroupId.Ladders], materials[MatId.Wood], ladderLayer);
                CreateLadder(ladder, isEastMirror: true, groups[GroupId.Ladders], materials[MatId.Wood], ladderLayer);
            }

            // Build lockable door markers (D1/D2 W/E, open in Phase 4b).
            CreateDoorMarker("D1_W", new Vector3(-26f, 1.3f, -16f), groups[GroupId.Doors], materials[MatId.Wood]);
            CreateDoorMarker("D1_E", new Vector3(26f, 1.3f, -16f), groups[GroupId.Doors], materials[MatId.Wood]);
            CreateDoorMarker("D2_W", new Vector3(-14f, 1.3f, -16f), groups[GroupId.Doors], materials[MatId.Wood]);
            CreateDoorMarker("D2_E", new Vector3(14f, 1.3f, -16f), groups[GroupId.Doors], materials[MatId.Wood]);

            // Build weapon pickup markers (6 total, Phase 5 PickupSpawnPoint pads).
            CreatePickupMarker("PK_Shotgun_W", new Vector3(-16.5f, 0.05f, -16f), PickupType.Shotgun, groups[GroupId.Pickups], materials[MatId.Interact]);
            CreatePickupMarker("PK_Shotgun_E", new Vector3(16.5f, 0.05f, -16f), PickupType.Shotgun, groups[GroupId.Pickups], materials[MatId.Interact]);
            CreatePickupMarker("PK_Rifle_W", new Vector3(-13.5f, 5.55f, 8f), PickupType.Rifle, groups[GroupId.Pickups], materials[MatId.Interact]);
            CreatePickupMarker("PK_Rifle_E", new Vector3(13.5f, 5.55f, 8f), PickupType.Rifle, groups[GroupId.Pickups], materials[MatId.Interact]);
            CreatePickupMarker("PK_Grenades_W", new Vector3(-13.5f, 0.05f, -4.5f), PickupType.Grenades, groups[GroupId.Pickups], materials[MatId.Interact]);
            CreatePickupMarker("PK_Grenades_E", new Vector3(13.5f, 0.05f, -4.5f), PickupType.Grenades, groups[GroupId.Pickups], materials[MatId.Interact]);

            // Attach MortarSpawnPoint to C_MortarMount so Phase 6 NetworkMortar spawns on top of the clock tower.
            Transform mortarMount = groups[GroupId.Mortar].Find("C_MortarMount");
            if (mortarMount != null && mortarMount.GetComponent<MortarSpawnPoint>() == null)
            {
                var mortarSp = mortarMount.gameObject.AddComponent<MortarSpawnPoint>();
                mortarSp.Configure(0.6f);
            }

            // Build TeamBaseZones + 5 spawns per team.
            Transform spawnA0 = CreateTeamBase("Base_TeamA", Team.TeamA, new Vector3(-34f, 0f, 0f), groups[GroupId.Bases]);
            Transform spawnB0 = CreateTeamBase("Base_TeamB", Team.TeamB, new Vector3(34f, 0f, 0f), groups[GroupId.Bases]);

            // Ensure network & camera scene objects match NetworkTest.unity.
            SetupSceneNetworkingAndCamera(spawnA0, spawnB0);

            // Bake the NavMesh before attaching NavMeshLinks so endpoints snap inside baked polygons.
            surface.BuildNavMesh();
            BotSetup.SaveNavMeshAsAsset(surface, ScenePath);

            // Build NavMeshLinks (Blue + Red mirrored).
            foreach (var linkSpec in NavLinkSpecs)
            {
                CreateNavLink(linkSpec, isEastMirror: false, groups[GroupId.NavLinks], ladderNavArea);
                CreateNavLink(linkSpec, isEastMirror: true, groups[GroupId.NavLinks], ladderNavArea);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[RuinedTownBlockoutBuilder] Built {ScenePath} and baked NavMesh cleanly.");
        }

        private static void CreateSpecBox(BoxSpec spec, bool isEastMirror, Transform parent, Dictionary<MatId, Material> materials)
        {
            string objName = isEastMirror ? MirrorName(spec.Name) : spec.Name;
            Vector3 center = isEastMirror ? new Vector3(-spec.Center.x, spec.Center.y, spec.Center.z) : spec.Center;
            Vector3 euler = isEastMirror ? new Vector3(spec.Euler.x, -spec.Euler.y, -spec.Euler.z) : spec.Euler;

            MatId matId = spec.Material;
            if (isEastMirror && matId == MatId.TeamBlue)
            {
                matId = MatId.TeamRed;
            }

            ProBuilderMesh pb = ShapeGenerator.GenerateCube(PivotLocation.Center, spec.Size);
            GameObject go = pb.gameObject;
            go.name = objName;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.rotation = Quaternion.Euler(euler);

            ApplyProBuilderMaterial(pb, materials[matId]);
            ReplaceWithColliderMode(go, spec.Collider, spec.Size);
            GameObjectUtility.SetStaticEditorFlags(go, MapStaticFlags);
        }

        private static void CreateWedge(string name, Vector3 center, Vector3 size, WedgeHighEdge highEdge, Transform parent, Material material)
        {
            float hx = size.x * 0.5f;
            float hy = size.y * 0.5f;
            float hz = size.z * 0.5f;

            Vector3 bBL = new Vector3(-hx, -hy, -hz);
            Vector3 bBR = new Vector3(hx, -hy, -hz);
            Vector3 bFL = new Vector3(-hx, -hy, hz);
            Vector3 bFR = new Vector3(hx, -hy, hz);

            Vector3[] verts;
            Face[] faces;

            switch (highEdge)
            {
                case WedgeHighEdge.NegX:
                {
                    Vector3 tBL = new Vector3(-hx, hy, -hz);
                    Vector3 tFL = new Vector3(-hx, hy, hz);
                    verts = new[]
                    {
                        tFL, bFR, bBR, tBL,   // 0..3 slope (+X,+Y)
                        tBL, bBL, bFL, tFL,   // 4..7 back (-X)
                        tBL, bBR, bBL,        // 8..10 south (-Z)
                        tFL, bFL, bFR,        // 11..13 north (+Z)
                        bBL, bBR, bFR, bFL    // 14..17 bottom (-Y)
                    };
                    faces = new[]
                    {
                        new Face(new[] { 0, 1, 2, 0, 2, 3 }),
                        new Face(new[] { 4, 5, 6, 4, 6, 7 }),
                        new Face(new[] { 8, 9, 10 }),
                        new Face(new[] { 11, 12, 13 }),
                        new Face(new[] { 14, 15, 16, 14, 16, 17 })
                    };
                    break;
                }
                case WedgeHighEdge.PosX:
                {
                    Vector3 tBR = new Vector3(hx, hy, -hz);
                    Vector3 tFR = new Vector3(hx, hy, hz);
                    verts = new[]
                    {
                        tBR, bBL, bFL, tFR,   // 0..3 slope (-X,+Y)
                        tFR, bFR, bBR, tBR,   // 4..7 back (+X)
                        tBR, bBR, bBL,        // 8..10 south (-Z)
                        tFR, bFL, bFR,        // 11..13 north (+Z)
                        bBL, bBR, bFR, bFL    // 14..17 bottom (-Y)
                    };
                    faces = new[]
                    {
                        new Face(new[] { 0, 1, 2, 0, 2, 3 }),
                        new Face(new[] { 4, 5, 6, 4, 6, 7 }),
                        new Face(new[] { 8, 9, 10 }),
                        new Face(new[] { 11, 12, 13 }),
                        new Face(new[] { 14, 15, 16, 14, 16, 17 })
                    };
                    break;
                }
                case WedgeHighEdge.PosZ:
                {
                    Vector3 tFL = new Vector3(-hx, hy, hz);
                    Vector3 tFR = new Vector3(hx, hy, hz);
                    verts = new[]
                    {
                        tFL, tFR, bBR, bBL,   // 0..3 slope (-Z,+Y)
                        tFR, tFL, bFL, bFR,   // 4..7 back (+Z)
                        tFL, bBL, bFL,        // 8..10 west (-X)
                        tFR, bFR, bBR,        // 11..13 east (+X)
                        bBL, bBR, bFR, bFL    // 14..17 bottom (-Y)
                    };
                    faces = new[]
                    {
                        new Face(new[] { 0, 1, 2, 0, 2, 3 }),
                        new Face(new[] { 4, 5, 6, 4, 6, 7 }),
                        new Face(new[] { 8, 9, 10 }),
                        new Face(new[] { 11, 12, 13 }),
                        new Face(new[] { 14, 15, 16, 14, 16, 17 })
                    };
                    break;
                }
                default: // NegZ
                {
                    Vector3 tBL = new Vector3(-hx, hy, -hz);
                    Vector3 tBR = new Vector3(hx, hy, -hz);
                    verts = new[]
                    {
                        tBR, tBL, bFL, bFR,   // 0..3 slope (+Z,+Y)
                        tBL, tBR, bBR, bBL,   // 4..7 back (-Z)
                        tBL, bBL, bFL,        // 8..10 west (-X)
                        tBR, bFR, bBR,        // 11..13 east (+X)
                        bBL, bBR, bFR, bFL    // 14..17 bottom (-Y)
                    };
                    faces = new[]
                    {
                        new Face(new[] { 0, 1, 2, 0, 2, 3 }),
                        new Face(new[] { 4, 5, 6, 4, 6, 7 }),
                        new Face(new[] { 8, 9, 10 }),
                        new Face(new[] { 11, 12, 13 }),
                        new Face(new[] { 14, 15, 16, 14, 16, 17 })
                    };
                    break;
                }
            }

            ProBuilderMesh pb = ProBuilderMesh.Create(verts, faces);
            GameObject go = pb.gameObject;
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;

            ApplyProBuilderMaterial(pb, material);

            // Keep static, non-convex MeshCollider on the 4 ramp wedges per spec section 12.6.
            var existingCol = go.GetComponent<Collider>();
            if (existingCol != null && !(existingCol is MeshCollider))
            {
                UnityEngine.Object.DestroyImmediate(existingCol);
            }
            var meshCol = go.GetComponent<MeshCollider>();
            if (meshCol == null)
            {
                meshCol = go.AddComponent<MeshCollider>();
            }
            meshCol.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            meshCol.convex = false;

            GameObjectUtility.SetStaticEditorFlags(go, MapStaticFlags);
        }

        private static void CreateLadder(LadderSpec spec, bool isEastMirror, Transform parent, Material woodMat, int ladderLayer)
        {
            string suffix = isEastMirror ? "_E" : "_W";
            Vector3 meshCenter = isEastMirror
                ? new Vector3(-spec.BlueMeshCenter.x, spec.BlueMeshCenter.y, spec.BlueMeshCenter.z)
                : spec.BlueMeshCenter;
            Vector3 trigCenter = isEastMirror
                ? new Vector3(-spec.BlueTriggerCenter.x, spec.BlueTriggerCenter.y, spec.BlueTriggerCenter.z)
                : spec.BlueTriggerCenter;
            Vector3 climbDir = isEastMirror
                ? new Vector3(-spec.BlueClimbDir.x, 0f, spec.BlueClimbDir.z)
                : spec.BlueClimbDir;

            // Ladder mesh
            ProBuilderMesh pb = ShapeGenerator.GenerateCube(PivotLocation.Center, spec.MeshSize);
            GameObject meshGo = pb.gameObject;
            meshGo.name = $"{spec.BaseName}{suffix}";
            meshGo.transform.SetParent(parent, false);
            meshGo.transform.position = meshCenter;
            meshGo.layer = ladderLayer;
            ApplyProBuilderMaterial(pb, woodMat);
            ReplaceWithColliderMode(meshGo, ColliderMode.Box, spec.MeshSize);
            GameObjectUtility.SetStaticEditorFlags(meshGo, MapStaticFlags);

            // Ladder trigger
            GameObject trigGo = new GameObject($"{spec.BaseName}{suffix}_Trigger");
            trigGo.transform.SetParent(meshGo.transform, false);
            trigGo.transform.position = trigCenter;
            trigGo.layer = ladderLayer;
            trigGo.tag = "Ladder";

            BoxCollider box = trigGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = spec.TriggerSize;

            LadderZone zone = trigGo.AddComponent<LadderZone>();
            zone.Configure(climbDir, spec.TopY, spec.TopStepDistance);

            GameObjectUtility.SetStaticEditorFlags(trigGo, MapStaticFlags);
        }

        private static void CreateDoorMarker(string name, Vector3 center, Transform parent, Material woodMat)
        {
            Vector3 panelSize = new Vector3(0.15f, 2.6f, 2.4f);

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;

            // Root holds collider, NavMeshObstacle, and DoorSpawnPoint (NOT static).
            var panelCol = go.AddComponent<BoxCollider>();
            panelCol.center = Vector3.zero;
            panelCol.size = panelSize;
            panelCol.enabled = false;

            var obstacle = go.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = Vector3.zero;
            obstacle.size = panelSize;
            obstacle.carving = true;
            obstacle.carveOnlyStationary = true;
            obstacle.enabled = false;

            // Animated visual slab starts retracted up into the top of the doorway so Open looks clearly passable.
            ProBuilderMesh pb = ShapeGenerator.GenerateCube(PivotLocation.Center, panelSize);
            GameObject visualGo = pb.gameObject;
            visualGo.name = $"{name}_PanelVisual";
            visualGo.transform.SetParent(go.transform, false);
            visualGo.transform.localPosition = new Vector3(0f, (1f - 0.15f) * 2.6f * 0.5f, 0f);
            visualGo.transform.localScale = new Vector3(1f, 0.15f, 1f);
            ApplyProBuilderMaterial(pb, woodMat);
            ReplaceWithColliderMode(visualGo, ColliderMode.None, panelSize);
            var panelRenderer = visualGo.GetComponent<Renderer>();

            var spawnPoint = go.AddComponent<DoorSpawnPoint>();
            spawnPoint.Configure(name, panelCol, obstacle, visualGo.transform, panelRenderer);

            GameObject trigGo = new GameObject($"{name}_InteractTrigger");
            trigGo.transform.SetParent(go.transform, false);
            trigGo.transform.localPosition = Vector3.zero;
            var trigCol = trigGo.AddComponent<BoxCollider>();
            trigCol.isTrigger = true;
            trigCol.size = new Vector3(3f, 2.6f, 3.6f);
        }

        private static void CreatePickupMarker(string name, Vector3 center, PickupType pickupType, Transform parent, Material interactMat)
        {
            Vector3 padSize = new Vector3(1.2f, 0.1f, 1.2f);
            ProBuilderMesh pb = ShapeGenerator.GenerateCube(PivotLocation.Center, padSize);
            GameObject go = pb.gameObject;
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            ApplyProBuilderMaterial(pb, interactMat);
            ReplaceWithColliderMode(go, ColliderMode.None, padSize);

            var spawnPoint = go.AddComponent<PickupSpawnPoint>();
            spawnPoint.Configure(pickupType);

            GameObject trigGo = new GameObject($"{name}_Trigger");
            trigGo.transform.SetParent(go.transform, false);
            trigGo.transform.localPosition = new Vector3(0f, 1f, 0f);
            var sphere = trigGo.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 1.0f;
        }

        private static Transform CreateTeamBase(string name, Team team, Vector3 worldPos, Transform parent)
        {
            GameObject baseObj = new GameObject(name);
            baseObj.transform.SetParent(parent, false);
            baseObj.transform.position = worldPos;
            var zone = baseObj.AddComponent<TeamBaseZone>();

            GameObject pedestalAnchor = new GameObject("FlagPedestal");
            pedestalAnchor.transform.SetParent(baseObj.transform, false);
            pedestalAnchor.transform.position = new Vector3(worldPos.x, 1.0f, worldPos.z);

            float[] spawnZOffsets = { 0f, 2.5f, -2.5f, 5f, -5f };
            float spawnX = team == Team.TeamA ? -38.5f : 38.5f;
            float yaw = team == Team.TeamA ? 90f : -90f;
            string prefix = team == Team.TeamA ? "SpawnPoint_A_" : "SpawnPoint_B_";

            Transform[] spawns = new Transform[spawnZOffsets.Length];
            for (int i = 0; i < spawnZOffsets.Length; i++)
            {
                GameObject sp = new GameObject($"{prefix}{i}");
                sp.transform.SetParent(baseObj.transform, false);
                sp.transform.position = new Vector3(spawnX, 1.1f, spawnZOffsets[i]);
                sp.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                spawns[i] = sp.transform;
            }

            var so = new SerializedObject(zone);
            so.FindProperty("team").intValue = (int)team;
            so.FindProperty("flagPedestal").objectReferenceValue = pedestalAnchor.transform;
            var spawnsProp = so.FindProperty("spawnPoints");
            spawnsProp.arraySize = spawns.Length;
            for (int i = 0; i < spawns.Length; i++)
            {
                spawnsProp.GetArrayElementAtIndex(i).objectReferenceValue = spawns[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            return spawns[0];
        }

        private static void CreateNavLink(NavLinkSpec spec, bool isEastMirror, Transform parent, int ladderNavArea)
        {
            string suffix = isEastMirror ? "_E" : "_W";
            Vector3 start = isEastMirror ? new Vector3(-spec.BlueStart.x, spec.BlueStart.y, spec.BlueStart.z) : spec.BlueStart;
            Vector3 end = isEastMirror ? new Vector3(-spec.BlueEnd.x, spec.BlueEnd.y, spec.BlueEnd.z) : spec.BlueEnd;

            start = SnapToBakedNavMesh(start);
            end = SnapToBakedNavMesh(end);

            GameObject go = new GameObject($"{spec.BaseName}{suffix}");
            go.transform.SetParent(parent, false);
            go.transform.position = (start + end) * 0.5f;

            var link = go.AddComponent<NavMeshLink>();
            link.agentTypeID = 0;
            link.startPoint = go.transform.InverseTransformPoint(start);
            link.endPoint = go.transform.InverseTransformPoint(end);
            link.width = spec.Width;
            link.bidirectional = spec.Bidirectional;
            link.area = spec.UseLadderArea ? ladderNavArea : 0;
            link.UpdateLink();
        }

        private static Vector3 SnapToBakedNavMesh(Vector3 rawPos)
        {
            if (!NavMesh.SamplePosition(rawPos, out NavMeshHit hit, 1.5f, NavMesh.AllAreas))
            {
                return rawPos;
            }

            Vector3 flatDelta = new Vector3(hit.position.x - rawPos.x, 0f, hit.position.z - rawPos.z);
            if (flatDelta.sqrMagnitude < 0.0001f)
            {
                return new Vector3(rawPos.x, hit.position.y, rawPos.z);
            }

            // Nudge slightly past the sampled polygon border so the endpoint sits inside the NavMesh triangle.
            Vector3 inward = flatDelta.normalized * 0.25f;
            Vector3 nudged = hit.position + inward;
            if (NavMesh.SamplePosition(nudged, out NavMeshHit insideHit, 0.5f, NavMesh.AllAreas))
            {
                return insideHit.position;
            }

            return hit.position;
        }

        private static void SetupSceneNetworkingAndCamera(Transform spawnA0, Transform spawnB0)
        {
            // NetworkBootstrap + CtfDebugHud
            var existingBootstrap = UnityEngine.Object.FindAnyObjectByType<NetworkBootstrap>();
            GameObject bootstrapObj = existingBootstrap != null ? existingBootstrap.gameObject : new GameObject("NetworkBootstrap");
            var bootstrap = bootstrapObj.GetComponent<NetworkBootstrap>() ?? bootstrapObj.AddComponent<NetworkBootstrap>();
            if (bootstrapObj.GetComponent<CtfDebugHud>() == null)
            {
                bootstrapObj.AddComponent<CtfDebugHud>();
            }

            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            GameObject matchManagerGo = AssetDatabase.LoadAssetAtPath<GameObject>(MatchManagerPrefabPath);
            GameObject flagBlueGo = AssetDatabase.LoadAssetAtPath<GameObject>(FlagBluePrefabPath);
            GameObject flagRedGo = AssetDatabase.LoadAssetAtPath<GameObject>(FlagRedPrefabPath);
            GameObject pickupGo = AssetDatabase.LoadAssetAtPath<GameObject>(PickupPrefabPath);
            GameObject doorGo = AssetDatabase.LoadAssetAtPath<GameObject>(DoorPrefabPath);
            if (doorGo == null)
            {
                WeaponSetup.SetupDoors();
                doorGo = AssetDatabase.LoadAssetAtPath<GameObject>(DoorPrefabPath);
            }
            GameObject mortarGo = AssetDatabase.LoadAssetAtPath<GameObject>(MortarPrefabPath);
            if (mortarGo == null)
            {
                MortarSetup.SetupMortarAssetsOnly();
                mortarGo = AssetDatabase.LoadAssetAtPath<GameObject>(MortarPrefabPath);
            }

            var so = new SerializedObject(bootstrap);
            if (playerPrefab != null) so.FindProperty("playerPrefab").objectReferenceValue = playerPrefab.GetComponent<NetworkObject>();
            if (matchManagerGo != null) so.FindProperty("matchManagerPrefab").objectReferenceValue = matchManagerGo.GetComponent<NetworkObject>();
            if (flagBlueGo != null) so.FindProperty("flagBluePrefab").objectReferenceValue = flagBlueGo.GetComponent<NetworkObject>();
            if (flagRedGo != null) so.FindProperty("flagRedPrefab").objectReferenceValue = flagRedGo.GetComponent<NetworkObject>();
            if (pickupGo != null) so.FindProperty("pickupPrefab").objectReferenceValue = pickupGo.GetComponent<NetworkObject>();
            if (doorGo != null) so.FindProperty("doorPrefab").objectReferenceValue = doorGo.GetComponent<NetworkObject>();
            if (mortarGo != null) so.FindProperty("mortarPrefab").objectReferenceValue = mortarGo.GetComponent<NetworkObject>();

            var spawnsProp = so.FindProperty("spawnPoints");
            if (spawnsProp != null)
            {
                spawnsProp.arraySize = 2;
                spawnsProp.GetArrayElementAtIndex(0).objectReferenceValue = spawnA0;
                spawnsProp.GetArrayElementAtIndex(1).objectReferenceValue = spawnB0;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            BotSetup.WireBootstrap(bootstrap);

            // CrosshairUI
            if (UnityEngine.Object.FindAnyObjectByType<CrosshairUI>() == null)
            {
                new GameObject("CrosshairUI").AddComponent<CrosshairUI>();
            }

            // In-Game HUD
            GameHudSetup.EnsureGameHudInCurrentScene();

            // ThirdPersonCamera on Main Camera
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                var tpc = mainCam.GetComponent<ThirdPersonCamera>() ?? mainCam.gameObject.AddComponent<ThirdPersonCamera>();
                var playerSettings = AssetDatabase.LoadAssetAtPath<FlagBandits.Player.PlayerSettings>(PlayerSettingsPath);
                if (playerSettings != null)
                {
                    tpc.Settings = playerSettings;
                }
            }

            // Single directional light
            var light = UnityEngine.Object.FindAnyObjectByType<Light>();
            if (light == null)
            {
                GameObject lightObj = new GameObject("Directional Light");
                light = lightObj.AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = new Color(1f, 0.96f, 0.84f);
                light.intensity = 1.5f;
                lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }
        }

        private static Dictionary<MatId, Material> CreateOrLoadMaterials()
        {
            return new Dictionary<MatId, Material>
            {
                { MatId.Ground, CreateOrLoadMaterial("M_Ground", new Color(0.24f, 0.25f, 0.27f)) },
                { MatId.Wall, CreateOrLoadMaterial("M_Wall", new Color(0.48f, 0.50f, 0.53f)) },
                { MatId.Roof, CreateOrLoadMaterial("M_Roof", new Color(0.68f, 0.70f, 0.73f)) },
                { MatId.Cover, CreateOrLoadMaterial("M_Cover", new Color(0.46f, 0.33f, 0.22f)) },
                { MatId.Wood, CreateOrLoadMaterial("M_Wood", new Color(0.70f, 0.53f, 0.34f)) },
                { MatId.TeamBlue, CreateOrLoadMaterial("M_TeamBlue", new Color(0.20f, 0.50f, 1.00f)) },
                { MatId.TeamRed, CreateOrLoadMaterial("M_TeamRed", new Color(0.95f, 0.25f, 0.25f)) },
                { MatId.Interact, CreateOrLoadMaterial("M_Interact", new Color(0.95f, 0.80f, 0.15f)) },
            };
        }

        private static Material CreateOrLoadMaterial(string matName, Color color)
        {
            string path = $"{MaterialsDir}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ApplyProBuilderMaterial(ProBuilderMesh pb, Material mat)
        {
            pb.SetMaterial(pb.faces, mat);
            pb.ToMesh();
            pb.Refresh();

            var rend = pb.GetComponent<MeshRenderer>();
            if (rend != null)
            {
                rend.sharedMaterial = mat;
            }
        }

        private static void ReplaceWithColliderMode(GameObject go, ColliderMode mode, Vector3 boxSize)
        {
            var existing = go.GetComponents<Collider>();
            for (int i = 0; i < existing.Length; i++)
            {
                UnityEngine.Object.DestroyImmediate(existing[i]);
            }

            if (mode == ColliderMode.Box)
            {
                var box = go.AddComponent<BoxCollider>();
                box.center = Vector3.zero;
                box.size = boxSize;
            }
        }

        private static string MirrorName(string westName)
        {
            if (westName.Contains("_W_")) return westName.Replace("_W_", "_E_");
            if (westName.StartsWith("P_W")) return "P_E" + westName.Substring(3);
            if (westName.EndsWith("_W")) return westName.Substring(0, westName.Length - 2) + "_E";
            return westName + "_E";
        }

        private static void EnsureFolder(string parent, string child)
        {
            string full = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static int EnsureTagAndLayer(string tagName, string layerName)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) return 0;

            SerializedObject tagManager = new SerializedObject(assets[0]);

            // Ensure tag
            SerializedProperty tagsProp = tagManager.FindProperty("tags");
            bool tagExists = false;
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue == tagName)
                {
                    tagExists = true;
                    break;
                }
            }
            if (!tagExists)
            {
                int idx = tagsProp.arraySize;
                tagsProp.InsertArrayElementAtIndex(idx);
                tagsProp.GetArrayElementAtIndex(idx).stringValue = tagName;
            }

            // Ensure layer
            SerializedProperty layersProp = tagManager.FindProperty("layers");
            int layerIndex = LayerMask.NameToLayer(layerName);
            if (layerIndex < 0)
            {
                for (int i = 8; i < layersProp.arraySize; i++)
                {
                    SerializedProperty sp = layersProp.GetArrayElementAtIndex(i);
                    if (string.IsNullOrEmpty(sp.stringValue))
                    {
                        sp.stringValue = layerName;
                        layerIndex = i;
                        break;
                    }
                }
            }

            tagManager.ApplyModifiedPropertiesWithoutUndo();
            return layerIndex >= 0 ? layerIndex : 0;
        }

        private static int EnsureNavMeshConfiguration()
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset");
            if (assets == null || assets.Length == 0) return 0;

            SerializedObject navAreas = new SerializedObject(assets[0]);

            // Configure "Ladder" area (cost 3)
            SerializedProperty areasProp = navAreas.FindProperty("areas");
            int ladderArea = -1;
            int firstEmpty = -1;
            for (int i = 0; i < areasProp.arraySize; i++)
            {
                SerializedProperty areaElem = areasProp.GetArrayElementAtIndex(i);
                string areaName = areaElem.FindPropertyRelative("name").stringValue;
                if (areaName == "Ladder")
                {
                    ladderArea = i;
                    areaElem.FindPropertyRelative("cost").floatValue = 3f;
                    break;
                }
                if (firstEmpty < 0 && string.IsNullOrEmpty(areaName))
                {
                    firstEmpty = i;
                }
            }

            if (ladderArea < 0 && firstEmpty >= 0)
            {
                SerializedProperty areaElem = areasProp.GetArrayElementAtIndex(firstEmpty);
                areaElem.FindPropertyRelative("name").stringValue = "Ladder";
                areaElem.FindPropertyRelative("cost").floatValue = 3f;
                ladderArea = firstEmpty;
            }

            // Match Humanoid NavMesh agent to CharacterController (r=0.5, h=2.0, step=0.3, slope=45)
            SerializedProperty settingsProp = navAreas.FindProperty("m_Settings");
            if (settingsProp != null && settingsProp.arraySize > 0)
            {
                SerializedProperty humanoid = settingsProp.GetArrayElementAtIndex(0);
                humanoid.FindPropertyRelative("agentRadius").floatValue = 0.5f;
                humanoid.FindPropertyRelative("agentHeight").floatValue = 2.0f;
                humanoid.FindPropertyRelative("agentSlope").floatValue = 45.0f;
                humanoid.FindPropertyRelative("agentClimb").floatValue = 0.3f;
            }

            navAreas.ApplyModifiedPropertiesWithoutUndo();
            return ladderArea >= 0 ? ladderArea : 0;
        }

        private static void EnsurePlayerSettingsLadderSpeed()
        {
            var ps = AssetDatabase.LoadAssetAtPath<FlagBandits.Player.PlayerSettings>(PlayerSettingsPath);
            if (ps != null && Mathf.Abs(ps.ladderClimbSpeed - 3.5f) > 0.001f)
            {
                ps.ladderClimbSpeed = 3.5f;
                EditorUtility.SetDirty(ps);
                AssetDatabase.SaveAssets();
            }
        }
    }
}
#endif
