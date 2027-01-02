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
using FlagBandits.Vehicles;

namespace FlagBandits.Editor
{
    /// <summary>
    /// Builds Assets/_Project/Scenes/Map_DesertRally.unity from docs/design/MAP_DESERT_RALLY.md (spec v1.1), build steps 1 to 7:
    /// greybox, bases, foot pickups, NavMesh, bot links, the train, buggy bays, boost pads, the mortar, the worm and the gadget pads.
    /// Re-runnable: replaces the Map_DesertRally root and saves the scene and its baked NavMesh.
    /// </summary>
    public static class DesertRallyBlockoutBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Map_DesertRally.unity";
        private const string RootName = "Map_DesertRally";
        private const string DevSessionName = "dev-desert"; // Own room, so it never meets a Ruined Town dev session.
        private const string MaterialsDir = "Assets/_Project/Materials/Blockout";
        private const string PrefabsDir = "Assets/_Project/Prefabs";
        private const string MeshesDir = "Assets/_Project/Meshes/DesertRally";
        private const float LaneZ = 15f; // merged meshes are cut here, so the lanes you can't see are skipped
        private const string PlayerSettingsPath = "Assets/_Project/Settings/PlayerSettings.asset";
        private const string RoomSettingsPath = "Assets/_Project/Settings/RoomSettings.asset";
        private const string TrainSettingsPath = "Assets/_Project/Settings/TrainSettings.asset";
        private const string MortarSettingsPath = "Assets/_Project/Settings/MortarSettings.asset";
        private const string WormSettingsPath = "Assets/_Project/Settings/WormSettings.asset";
        private const string MapMortarSettingsPath = "Assets/_Project/Settings/MortarSettings_DesertRally.asset";
        private const string LadderName = "Ladder";
        private const int WalkableArea = 0;
        private const int NotWalkableArea = 1;

        private enum GroupId { Walkable, Blockers, Cover, Ladders, Pickups, Bases, Mortar, NavLinks, Hazards, VehicleBlockers, VehicleBays, BoostPads, GadgetPads }

        private enum MatId { Sand, Ground, Wall, Roof, Cover, Wood, TeamBlue, TeamRed, Interact, Signal }

        private enum Shape { Box, Visual, WedgeNegX, WedgePosX, WedgePosZ }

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

        private readonly struct LadderSpec
        {
            public readonly string Name;
            public readonly Vector3 MeshCenter;
            public readonly Vector3 MeshSize;
            public readonly Vector3 TriggerCenter;
            public readonly Vector3 TriggerSize;
            public readonly Vector3 ClimbDirection;
            public readonly float TopY;
            public readonly float TopStepDistance;

            public LadderSpec(string name, Vector3 meshCenter, Vector3 meshSize, Vector3 triggerCenter, Vector3 triggerSize, Vector3 climbDirection, float topY, float topStepDistance)
            {
                Name = name;
                MeshCenter = meshCenter;
                MeshSize = meshSize;
                TriggerCenter = triggerCenter;
                TriggerSize = triggerSize;
                ClimbDirection = climbDirection;
                TopY = topY;
                TopStepDistance = topStepDistance;
            }
        }

        private readonly struct LinkSpec
        {
            public readonly string Name;
            public readonly Vector3 Start;
            public readonly Vector3 End;
            public readonly float Width;
            public readonly bool Bidirectional;
            public readonly bool IsLadder;
            public readonly bool Mirrored;

            public LinkSpec(string name, Vector3 start, Vector3 end, float width, bool bidirectional, bool isLadder, bool mirrored)
            {
                Name = name;
                Start = start;
                End = end;
                Width = width;
                Bidirectional = bidirectional;
                IsLadder = isLadder;
                Mirrored = mirrored;
            }
        }

        private static readonly StaticEditorFlags MapStaticFlags =
            StaticEditorFlags.BatchingStatic |
            StaticEditorFlags.OccluderStatic |
            StaticEditorFlags.OccludeeStatic;

        private static readonly Piece[] Pieces =
        {
            // ---- Section 4: Global geometry ----
            new Piece("ENV_Ground", 0f, -0.25f, 0f, 182f, 0.5f, 102f, GroupId.Walkable, MatId.Sand),
            new Piece("ENV_W_Wall_N", -46.5f, 6f, 50.25f, 87f, 12f, 0.5f, GroupId.Blockers, MatId.Wall),
            new Piece("ENV_W_Wall_S", -46.5f, 6f, -50.25f, 87f, 12f, 0.5f, GroupId.Blockers, MatId.Wall),
            new Piece("ENV_PortalTop_N", 0f, 8.75f, 50.25f, 6f, 6.5f, 0.5f, GroupId.Blockers, MatId.Wall),
            new Piece("ENV_PortalTop_S", 0f, 8.75f, -50.25f, 6f, 6.5f, 0.5f, GroupId.Blockers, MatId.Wall),
            new Piece("ENV_W_Wall_End", -90.25f, 6f, 0f, 0.5f, 12f, 101f, GroupId.Blockers, MatId.Wall),
            new Piece("ENV_W_Cliff_N", -46.5f, 6f, 44f, 87f, 12f, 12f, GroupId.Blockers, MatId.Wall),
            new Piece("ENV_PortalBlock_N", 0f, 2.75f, 50.25f, 6f, 5.5f, 0.5f, GroupId.Blockers, MatId.Wall),
            new Piece("ENV_PortalBlock_S", 0f, 2.75f, -50.25f, 6f, 5.5f, 0.5f, GroupId.Blockers, MatId.Wall),
            // Section 3 legend: the track, painted on the ground so players see where the train will run.
            new Piece("ENV_Track", 0f, 0.01f, 0f, 4f, 0.02f, 100f, GroupId.Blockers, MatId.Ground, Shape.Visual),

            // ---- Section 5: Bases ----
            new Piece("B_W_WallE_N", -60.25f, 1.5f, 10.25f, 0.5f, 3f, 11.5f, GroupId.Blockers, MatId.Wall),
            new Piece("B_W_WallE_S", -60.25f, 1.5f, -10.25f, 0.5f, 3f, 11.5f, GroupId.Blockers, MatId.Wall),
            new Piece("B_W_WallN_1", -80f, 1.5f, 16.25f, 20f, 3f, 0.5f, GroupId.Blockers, MatId.Wall),
            new Piece("B_W_WallN_2", -62f, 1.5f, 16.25f, 4f, 3f, 0.5f, GroupId.Blockers, MatId.Wall),
            new Piece("B_W_WallS_1", -80f, 1.5f, -16.25f, 20f, 3f, 0.5f, GroupId.Blockers, MatId.Wall),
            new Piece("B_W_WallS_2", -62f, 1.5f, -16.25f, 4f, 3f, 0.5f, GroupId.Blockers, MatId.Wall),
            new Piece("B_W_Pedestal", -76f, 0.5f, 0f, 5f, 1f, 5f, GroupId.Walkable, MatId.TeamBlue),
            new Piece("B_W_RampE", -72.25f, 0.5f, 0f, 2.5f, 1f, 2.5f, GroupId.Walkable, MatId.Roof, Shape.WedgeNegX),
            new Piece("B_W_RampS", -76f, 0.5f, -3.75f, 2.5f, 1f, 2.5f, GroupId.Walkable, MatId.Roof, Shape.WedgePosZ),
            new Piece("B_W_ShedRoof", -85f, 4.65f, 0f, 10f, 0.3f, 21f, GroupId.Blockers, MatId.TeamBlue),
            new Piece("B_W_ShedScreen", -81.25f, 1.2f, 0f, 0.5f, 2.4f, 13f, GroupId.Blockers, MatId.Wall),
            new Piece("B_W_ShedN", -85f, 2.25f, 10.25f, 10f, 4.5f, 0.5f, GroupId.Blockers, MatId.Wall),
            new Piece("B_W_ShedS", -85f, 2.25f, -10.25f, 10f, 4.5f, 0.5f, GroupId.Blockers, MatId.Wall),
            new Piece("B_W_ShedLip", -80.25f, 3.45f, 0f, 0.5f, 2.1f, 13f, GroupId.Blockers, MatId.Wall),
            new Piece("B_W_Cover_N", -69.3f, 0.6f, 4f, 0.6f, 1.2f, 3f, GroupId.Cover, MatId.Cover),
            new Piece("B_W_Cover_S", -69.3f, 0.6f, -4f, 0.6f, 1.2f, 3f, GroupId.Cover, MatId.Cover),

            // ---- Section 6.1: Highway (north) ----
            new Piece("HW_W_OnRamp", -48f, 2.5f, 30f, 20f, 5f, 8f, GroupId.Walkable, MatId.Roof, Shape.WedgePosX),
            new Piece("HW_W_Deck", -25f, 4.7f, 30f, 26f, 0.6f, 8f, GroupId.Walkable, MatId.Roof),
            new Piece("HW_W_Kicker", -8.875f, 6.015f, 30f, 6.25f, 2.03f, 7.4f, GroupId.Walkable, MatId.Interact, Shape.WedgePosX),
            new Piece("HW_W_KickerBase", -8.875f, 4.7f, 30f, 6.25f, 0.6f, 8f, GroupId.Walkable, MatId.Roof),
            new Piece("HW_W_PierA", -36.5f, 2.2f, 30f, 1f, 4.4f, 2f, GroupId.Blockers, MatId.Wall),
            new Piece("HW_W_PierB", -22.5f, 2.2f, 30f, 1f, 4.4f, 2f, GroupId.Blockers, MatId.Wall),
            new Piece("HW_W_PierC", -7.5f, 2.2f, 30f, 1f, 4.4f, 6f, GroupId.Blockers, MatId.Wall),
            new Piece("HW_W_RailN", -25f, 5.4f, 33.85f, 26f, 0.8f, 0.3f, GroupId.Cover, MatId.Cover),
            new Piece("HW_W_RailS", -25f, 5.4f, 26.15f, 26f, 0.8f, 0.3f, GroupId.Cover, MatId.Cover),
            new Piece("HW_W_KickerWallN", -8.875f, 6.4f, 33.85f, 6.25f, 2.8f, 0.3f, GroupId.Blockers, MatId.Wall),
            new Piece("HW_W_KickerWallS", -8.875f, 6.4f, 26.15f, 6.25f, 2.8f, 0.3f, GroupId.Blockers, MatId.Wall),

            // ---- Section 6.2: Ribcage (foot only) ----
            new Piece("RB_W_WallS_1", -45.4f, 2f, 17.5f, 17.2f, 4f, 1f, GroupId.Blockers, MatId.Wall),
            new Piece("RB_W_WallS_2", -27f, 2f, 17.5f, 16.4f, 4f, 1f, GroupId.Blockers, MatId.Wall),
            new Piece("RB_W_WallS_3", -12.6f, 2f, 17.5f, 9.2f, 4f, 1f, GroupId.Blockers, MatId.Wall),
            new Piece("RB_W_WallN_1", -40.9f, 2f, 25.5f, 26.2f, 4f, 1f, GroupId.Blockers, MatId.Wall),
            new Piece("RB_W_WallN_2", -17.1f, 2f, 25.5f, 18.2f, 4f, 1f, GroupId.Blockers, MatId.Wall),
            new Piece("RB_W_CapW_S", -54.25f, 2f, 18.85f, 0.5f, 4f, 3.7f, GroupId.Blockers, MatId.Wall),
            new Piece("RB_W_CapW_N", -54.25f, 2f, 24.15f, 0.5f, 4f, 3.7f, GroupId.Blockers, MatId.Wall),
            new Piece("RB_W_CapE_S", -7.75f, 2f, 18.85f, 0.5f, 4f, 3.7f, GroupId.Blockers, MatId.Wall),
            new Piece("RB_W_CapE_N", -7.75f, 2f, 24.15f, 0.5f, 4f, 3.7f, GroupId.Blockers, MatId.Wall),
            new Piece("RB_W_Roof", -31f, 4.2f, 21.5f, 46f, 0.4f, 9f, GroupId.Blockers, MatId.Wood),
            new Piece("RB_W_Rib_1", -48f, 2f, 19.25f, 1f, 4f, 2.5f, GroupId.Blockers, MatId.Wood),
            new Piece("RB_W_Rib_2", -42f, 2f, 23.75f, 1f, 4f, 2.5f, GroupId.Blockers, MatId.Wood),
            new Piece("RB_W_Rib_3", -32f, 2f, 19.25f, 1f, 4f, 2.5f, GroupId.Blockers, MatId.Wood),
            new Piece("RB_W_Rib_4", -22f, 2f, 23.75f, 1f, 4f, 2.5f, GroupId.Blockers, MatId.Wood),
            new Piece("RB_W_Rib_5", -13f, 2f, 19.25f, 1f, 4f, 2.5f, GroupId.Blockers, MatId.Wood),

            // ---- Section 6.3: Scrap Road (center) ----
            new Piece("SC_W_PileN", -40f, 1.5f, 11f, 10f, 3f, 8f, GroupId.Blockers, MatId.Cover),
            new Piece("SC_W_CranePlatform", -40f, 1.5f, -10f, 4f, 3f, 4f, GroupId.Walkable, MatId.Roof),
            new Piece("SC_W_CraneMast", -40f, 7f, -11.5f, 1f, 8f, 1f, GroupId.Blockers, MatId.Interact),
            // No collider: it would catch the mortar shells aimed at the magnet zone below, and nobody gets up there.
            new Piece("SC_W_CraneBoom", -40f, 11.3f, -5.5f, 0.8f, 0.6f, 13f, GroupId.Blockers, MatId.Interact, Shape.Visual),
            new Piece("SC_W_PileS", -43.5f, 1.5f, -9.5f, 3f, 3f, 5f, GroupId.Blockers, MatId.Cover),
            new Piece("SC_W_Wreck_1", -52f, 0.75f, -5.5f, 4f, 1.5f, 2f, GroupId.Cover, MatId.Cover),
            new Piece("SC_W_Wreck_2", -28f, 0.75f, 4.5f, 4f, 1.5f, 2f, GroupId.Cover, MatId.Cover),
            new Piece("SC_W_Wreck_3", -26f, 0.75f, -7f, 4f, 1.5f, 2f, GroupId.Cover, MatId.Cover),

            // ---- Section 6.4: Ridge and Dune Sea (south) ----
            new Piece("RG_W_1", -46f, 2.5f, -19.5f, 16f, 5f, 3f, GroupId.Blockers, MatId.Wall),
            new Piece("RG_W_2", -19f, 2.5f, -19.5f, 22f, 5f, 3f, GroupId.Blockers, MatId.Wall),
            new Piece("DN_W_Up", -36f, 0.75f, -36f, 6f, 1.5f, 16f, GroupId.Walkable, MatId.Sand, Shape.WedgePosX),
            new Piece("DN_W_Down", -30f, 0.75f, -36f, 6f, 1.5f, 16f, GroupId.Walkable, MatId.Sand, Shape.WedgeNegX),
            new Piece("DN_W_Bone_1", -52.5f, 0.6f, -30f, 3f, 1.2f, 0.8f, GroupId.Cover, MatId.Wood),
            new Piece("DN_W_Bone_2", -14.5f, 0.6f, -28f, 3f, 1.2f, 0.8f, GroupId.Cover, MatId.Wood),
            new Piece("DN_W_Bone_3", -10.5f, 0.6f, -42f, 3f, 1.2f, 0.8f, GroupId.Cover, MatId.Wood),

            // ---- Section 7.1: The Skull ----
            new Piece("SK_W_Main", -7.5f, 5f, 0f, 5f, 10f, 20f, GroupId.Walkable, MatId.Wood),
            new Piece("SK_W_InnerN", -4f, 5f, 5.75f, 2f, 10f, 8.5f, GroupId.Walkable, MatId.Wood),
            new Piece("SK_W_InnerS", -4f, 5f, -5.75f, 2f, 10f, 8.5f, GroupId.Walkable, MatId.Wood),
            new Piece("SK_W_NicheLintel", -4f, 6.3f, 0f, 2f, 7.4f, 3f, GroupId.Walkable, MatId.Wood),
            new Piece("SK_C_TunnelRoof", 0f, 7.75f, 0f, 6f, 4.5f, 20f, GroupId.Walkable, MatId.Wood),
            new Piece("SK_W_HornN", -7.5f, 10.6f, 6.5f, 1f, 1.2f, 3f, GroupId.Cover, MatId.Cover),
            new Piece("SK_W_HornS", -7.5f, 10.6f, -6.5f, 1f, 1.2f, 3f, GroupId.Cover, MatId.Cover),
            new Piece("SK_C_Plinth", 0f, 11f, 0f, 5f, 2f, 5f, GroupId.Walkable, MatId.Roof),
            new Piece("SK_W_PlinthRamp", -5f, 11f, 0f, 5f, 2f, 2.5f, GroupId.Walkable, MatId.Roof, Shape.WedgePosX),
            // The block the mortar stands on. CreateMortarSpawn puts the marker on it.
            new Piece("SK_C_MortarMount", 0f, 12.6f, 0f, 1.2f, 1.2f, 1.2f, GroupId.Mortar, MatId.Interact),
        };

        // Materials this map adds to Ruined Town's set. Signal is not M_TeamRed, which changes with the viewer's team.
        private static readonly Dictionary<MatId, Color> NewMaterialColors = new Dictionary<MatId, Color>
        {
            { MatId.Sand, new Color(0.80f, 0.66f, 0.44f) },
            { MatId.Signal, new Color(1f, 0.12f, 0.08f) },
        };

        // Section 4: invisible, they only stop players from walking out through the train portal.
        private static readonly HashSet<string> InvisiblePieces = new HashSet<string> { "ENV_PortalBlock_N", "ENV_PortalBlock_S" };

        // ---- Section 6.5: Ladders (Blue side) ----
        private static readonly LadderSpec[] Ladders =
        {
            new LadderSpec("L1", new Vector3(-41.2f, 1.5f, -12.1f), new Vector3(1f, 3f, 0.2f), new Vector3(-41.2f, 2f, -12.5f), new Vector3(1.2f, 4f, 0.8f), Vector3.forward, 3f, 1.2f),
            new LadderSpec("L2", new Vector3(-10.1f, 5f, -3f), new Vector3(0.2f, 10f, 1f), new Vector3(-10.5f, 5.5f, -3f), new Vector3(0.8f, 11f, 1.2f), Vector3.right, 10f, 1.5f),
        };

        // ---- Section 10: Links. Bots cross the track only through CROSS_*, where they wait for the train. ----
        private static readonly LinkSpec[] Links =
        {
            new LinkSpec("LINK_L1", new Vector3(-41.2f, 0f, -12.8f), new Vector3(-41.2f, 3f, -11.3f), 0.8f, true, true, true),
            new LinkSpec("LINK_L2", new Vector3(-10.8f, 0f, -3f), new Vector3(-9f, 10f, -3f), 0.8f, true, true, true),
            new LinkSpec("DROP_1", new Vector3(-9.3f, 10f, 3.5f), new Vector3(-11.6f, 0f, 3.5f), 1f, false, false, true),
            new LinkSpec("DROP_2", new Vector3(-38.7f, 3f, -9f), new Vector3(-36.8f, 0f, -9f), 1f, false, false, true),
            new LinkSpec("CROSS_N", new Vector3(-4.5f, 0f, 13.5f), new Vector3(4.5f, 0f, 13.5f), 2f, true, false, false),
            new LinkSpec("CROSS_RIB", new Vector3(-4.5f, 0f, 21.5f), new Vector3(4.5f, 0f, 21.5f), 1f, true, false, false),
            new LinkSpec("CROSS_S", new Vector3(-4.5f, 0f, -14f), new Vector3(4.5f, 0f, -14f), 2f, true, false, false),
            new LinkSpec("CROSS_DUNE", new Vector3(-4.5f, 0f, -34f), new Vector3(4.5f, 0f, -34f), 2f, true, false, false),
        };

        private static readonly Vector3 TrackVolumeCenter = new Vector3(0f, 3f, 0f);
        private static readonly Vector3 TrackVolumeSize = new Vector3(7f, 6f, 100f);

        // Section 8.1: the train and its warning signals. One wagon is a quarter of the train, with a gap behind it.
        private const float HalfTrack = 50f;
        private const int WagonCount = 4;
        private const float WagonGap = 0.4f;
        private const float WheelHeight = 0.5f;
        private const float SignalPostX = 3.3f;
        private const float SignalHeight = 2.6f;
        private static readonly float[] SignalZ = { 30f, 22.6f, 15.1f, -12.4f, -32.4f };

        // Section 8.2: Blue positions of the worm's holes, in the order it visits them.
        private static readonly Vector3[] WormHoles = { new Vector3(-44f, 0f, -34f), new Vector3(-22f, 0f, -38f), new Vector3(-18f, 0f, 0f) };
        private const float HoleMarkHeight = 0.02f;
        private const int WormSegments = 5;
        private const int BurstPieces = 60;

        // Section 5: Blue positions. The spawn order is the spec's index order.
        private static readonly Vector3 BasePosition = new Vector3(-76f, 0f, 0f);
        private const float PedestalTopY = 1f;
        private const float SpawnX = -84f;
        private const float SpawnY = 1.1f;
        private static readonly float[] SpawnZ = { 0f, 2.2f, -2.2f, 4.4f, -4.4f };

        // Section 5: walls only for buggies. No drive-by flag grabs and no driving into the spawn shed.
        private static readonly Vector3 PedestalBlockerCenter = new Vector3(-76f, 1.5f, 0f);
        private static readonly Vector3 PedestalBlockerSize = new Vector3(10.5f, 3f, 10.5f);
        private static readonly Vector3 ShedBlockerCenter = new Vector3(-85f, 1.5f, 0f);
        private static readonly Vector3 ShedBlockerSize = new Vector3(10f, 3f, 21f);

        // Section 6.1: speeds buggies up before the highway jump.
        private static readonly Vector3 BoostPadCenter = new Vector3(-20f, 5.05f, 30f);
        private static readonly Vector3 BoostPadSize = new Vector3(4f, 0.1f, 7f);

        // Section 9.4: Blue positions of the drive-through pads.
        private static readonly Vector3 RocketPad = new Vector3(-14f, 0.05f, -14f);
        private static readonly Vector3 MinePad = new Vector3(-52f, 0.05f, 2f);
        private static readonly Vector3 OilPad = new Vector3(-33f, 1.55f, -36f);

        // Section 9.4: Blue positions of the foot pads.
        private static readonly Vector3 RiflePad = new Vector3(-27f, 0.05f, 21.5f);
        private static readonly Vector3 ShotgunPad = new Vector3(-4f, 0.05f, 0f);

        [MenuItem("Flag Bandits/Build Desert Rally Blockout")]
        public static void BuildFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        /// <summary>Builds without asking to save open scenes first. Unsaved changes in them are lost.</summary>
        public static void Build()
        {
            int ladderLayer = LayerMask.NameToLayer(LadderName);
            int ladderArea = NavMesh.GetAreaFromName(LadderName);
            if (ladderLayer < 0 || ladderArea < 0)
            {
                Debug.LogError("[DesertRallyBlockoutBuilder] The Ladder layer or NavMesh area is missing. Build Ruined Town once first.");
                return;
            }

            Dictionary<MatId, Material> materials = LoadMaterials();

            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            GameObject oldMap = GameObject.Find(RootName);
            if (oldMap != null) UnityEngine.Object.DestroyImmediate(oldMap);

            var root = new GameObject(RootName);
            var surface = root.AddComponent<NavMeshSurface>();
            surface.agentTypeID = 0;
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

            Dictionary<GroupId, Transform> groups = CreateGroups(root.transform);

            foreach (Piece piece in Pieces)
            {
                CreatePiece(piece, false, groups[piece.Group], materials);
                if (piece.Name.Contains("_W_")) CreatePiece(piece, true, groups[piece.Group], materials);
            }

            foreach (LadderSpec ladder in Ladders)
            {
                CreateLadder(ladder, false, groups[GroupId.Ladders], materials[MatId.Wood], ladderLayer);
                CreateLadder(ladder, true, groups[GroupId.Ladders], materials[MatId.Wood], ladderLayer);
            }

            CreateMortarSpawn(groups[GroupId.Mortar]);
            CreatePickupPair("PK_Rifle", RiflePad, PickupType.Rifle, groups[GroupId.Pickups], materials[MatId.Interact]);
            CreatePickupPair("PK_Shotgun", ShotgunPad, PickupType.Shotgun, groups[GroupId.Pickups], materials[MatId.Interact]);

            Transform spawnA = CreateTeamBase("Base_TeamA", Team.TeamA, groups[GroupId.Bases]);
            Transform spawnB = CreateTeamBase("Base_TeamB", Team.TeamB, groups[GroupId.Bases]);
            SetupNetworkingAndCamera(spawnA, spawnB);

            TrainSettings trainSettings = LoadTrainSettings();
            CreateTrain(trainSettings, groups[GroupId.Hazards], materials);
            foreach (float z in SignalZ) CreateSignal(z, groups[GroupId.Hazards], materials);

            CreateWorm(LoadWormSettings(), groups[GroupId.Hazards], materials);

            CreateTrackVolume(groups[GroupId.NavLinks]);
            surface.BuildNavMesh();
            BotSetup.SaveNavMeshAsAsset(surface, ScenePath);

            CreateBlockerPair("VB_Pedestal", PedestalBlockerCenter, PedestalBlockerSize, groups[GroupId.VehicleBlockers]);
            CreateBlockerPair("VB_Shed", ShedBlockerCenter, ShedBlockerSize, groups[GroupId.VehicleBlockers]);
            CreateBayPair("BAY_1", new Vector3(-67f, 0f, 10f), 0f, false, groups[GroupId.VehicleBays]);
            CreateBayPair("BAY_2", new Vector3(-67f, 0f, -10f), 180f, false, groups[GroupId.VehicleBays]);
            CreateBayPair("BAY_3", new Vector3(-65f, 0f, -2.8f), 90f, true, groups[GroupId.VehicleBays]);

            CreateBoostPadPair("BP_Boost", BoostPadCenter, BoostPadSize, groups[GroupId.BoostPads], materials[MatId.Interact]);
            CreateGadgetPadPair("GP_Rockets", RocketPad, GadgetKind.Rockets, groups[GroupId.GadgetPads], materials);
            CreateGadgetPadPair("GP_Mines", MinePad, GadgetKind.Mines, groups[GroupId.GadgetPads], materials);
            CreateGadgetPadPair("GP_Oil", OilPad, GadgetKind.Oil, groups[GroupId.GadgetPads], materials);
            MergeVisuals(root.transform);

            // Links come after the bake, so their ends can snap onto the finished NavMesh.
            foreach (LinkSpec link in Links)
            {
                CreateLink(link, false, groups[GroupId.NavLinks], ladderArea);
                if (link.Mirrored) CreateLink(link, true, groups[GroupId.NavLinks], ladderArea);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[DesertRallyBlockoutBuilder] Built {ScenePath} and baked its NavMesh.");
        }

        private static Dictionary<GroupId, Transform> CreateGroups(Transform root)
        {
            var groups = new Dictionary<GroupId, Transform>();
            foreach (GroupId id in Enum.GetValues(typeof(GroupId)))
            {
                var group = new GameObject(id.ToString());
                group.transform.SetParent(root, false);
                groups[id] = group.transform;

                if (id != GroupId.Blockers && id != GroupId.Cover && id != GroupId.Mortar) continue;
                var modifier = group.AddComponent<NavMeshModifier>();
                modifier.overrideArea = true;
                modifier.area = NotWalkableArea;
                modifier.applyToChildren = true;
            }
            return groups;
        }

        private static void CreatePiece(Piece piece, bool east, Transform parent, Dictionary<MatId, Material> materials)
        {
            MatId material = east && piece.Material == MatId.TeamBlue ? MatId.TeamRed : piece.Material;
            bool isWedge = piece.Shape != Shape.Box && piece.Shape != Shape.Visual;

            ProBuilderMesh mesh = isWedge
                ? CreateWedgeMesh(piece.Size, GetHighDirection(piece.Shape, east))
                : ShapeGenerator.GenerateCube(PivotLocation.Center, piece.Size);

            GameObject go = mesh.gameObject;
            go.name = east ? piece.Name.Replace("_W_", "_E_") : piece.Name;
            go.transform.SetParent(parent, false);
            go.transform.position = Mirror(piece.Center, east);
            ApplyMaterial(mesh, materials[material]);
            RemoveColliders(go);

            if (isWedge)
            {
                go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            }
            else if (piece.Shape == Shape.Box)
            {
                go.AddComponent<BoxCollider>().size = piece.Size;
            }

            if (InvisiblePieces.Contains(piece.Name)) go.GetComponent<MeshRenderer>().enabled = false;
            GameObjectUtility.SetStaticEditorFlags(go, MapStaticFlags);
        }

        /// <summary>
        /// Draws the map with a few big meshes instead of one draw call per block. The blocks stay for their
        /// colliders, only their own look is switched off.
        /// </summary>
        private static void MergeVisuals(Transform root)
        {
            var meshes = new Dictionary<string, PaletteMesh>();
            var ownMaterials = new Dictionary<string, Material>();
            foreach (ProBuilderMesh block in root.GetComponentsInChildren<ProBuilderMesh>())
            {
                var renderer = block.GetComponent<MeshRenderer>();
                if (!renderer.enabled) continue;
                renderer.enabled = false;
                GameObjectUtility.SetStaticEditorFlags(block.gameObject, 0);

                Material material = renderer.sharedMaterial;
                bool hasPaletteColor = PaletteMesh.HasColor(material);
                string part = hasPaletteColor ? GetMapPart(block.transform.position, renderer.bounds.size) : material.name;
                if (!meshes.TryGetValue(part, out PaletteMesh mesh)) meshes[part] = mesh = new PaletteMesh();

                Mesh shape = block.GetComponent<MeshFilter>().sharedMesh;
                if (hasPaletteColor)
                {
                    mesh.Add(shape, block.transform.localToWorldMatrix, material);
                }
                else
                {
                    mesh.AddUncolored(shape, block.transform.localToWorldMatrix);
                    ownMaterials[part] = material;
                }
            }

            var visuals = new GameObject("Visuals");
            visuals.transform.SetParent(root, false);
            Material palette = PaletteMesh.LoadMaterial();
            foreach (KeyValuePair<string, PaletteMesh> entry in meshes)
            {
                Material material = ownMaterials.TryGetValue(entry.Key, out Material own) ? own : palette;
                Renderer renderer = CreateMeshObject(entry.Key, entry.Value, visuals.transform, material);
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            }
        }

        private static string GetMapPart(Vector3 center, Vector3 size)
        {
            bool spansMap = size.x > HalfTrack && size.z > HalfTrack || size.z > 2f * HalfTrack - 1f;
            if (spansMap) return "WholeMap";
            string lane = center.z > LaneZ ? "North" : center.z < -LaneZ ? "South" : "Center";
            return lane + (center.x <= 0f ? "West" : "East");
        }

        private static Renderer CreateMeshObject(string name, PaletteMesh mesh, Transform parent, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh.Save($"{MeshesDir}/{name}.asset");
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        private static Vector3 GetHighDirection(Shape shape, bool east)
        {
            switch (shape)
            {
                case Shape.WedgePosX: return east ? Vector3.left : Vector3.right;
                case Shape.WedgeNegX: return east ? Vector3.right : Vector3.left;
                default: return Vector3.forward;
            }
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

        private static void CreateLadder(LadderSpec spec, bool east, Transform parent, Material material, int ladderLayer)
        {
            string name = spec.Name + (east ? "_E" : "_W");
            ProBuilderMesh mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, spec.MeshSize);
            GameObject ladder = mesh.gameObject;
            ladder.name = name;
            ladder.transform.SetParent(parent, false);
            ladder.transform.position = Mirror(spec.MeshCenter, east);
            ladder.layer = ladderLayer;
            ApplyMaterial(mesh, material);
            RemoveColliders(ladder);
            ladder.AddComponent<BoxCollider>().size = spec.MeshSize;
            GameObjectUtility.SetStaticEditorFlags(ladder, MapStaticFlags);

            var trigger = new GameObject($"{name}_Trigger") { layer = ladderLayer, tag = LadderName };
            trigger.transform.SetParent(ladder.transform, false);
            trigger.transform.position = Mirror(spec.TriggerCenter, east);
            var box = trigger.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = spec.TriggerSize;
            trigger.AddComponent<LadderZone>().Configure(Mirror(spec.ClimbDirection, east), spec.TopY, spec.TopStepDistance);
            GameObjectUtility.SetStaticEditorFlags(trigger, MapStaticFlags);
        }

        private static void CreatePickupPair(string name, Vector3 bluePosition, PickupType type, Transform parent, Material material)
        {
            for (int side = 0; side < 2; side++)
            {
                bool east = side == 1;
                ProBuilderMesh mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(1.2f, 0.1f, 1.2f));
                GameObject pad = mesh.gameObject;
                pad.name = name + (east ? "_E" : "_W");
                pad.transform.SetParent(parent, false);
                pad.transform.position = Mirror(bluePosition, east);
                ApplyMaterial(mesh, material);
                RemoveColliders(pad);
                pad.AddComponent<PickupSpawnPoint>().Configure(type);

                var trigger = new GameObject($"{pad.name}_Trigger");
                trigger.transform.SetParent(pad.transform, false);
                trigger.transform.localPosition = Vector3.up;
                var sphere = trigger.AddComponent<SphereCollider>();
                sphere.isTrigger = true;
                sphere.radius = 1f;
            }
        }

        private static void CreateBlockerPair(string name, Vector3 blueCenter, Vector3 size, Transform parent)
        {
            for (int side = 0; side < 2; side++)
            {
                bool east = side == 1;
                var blocker = new GameObject(name + (east ? "_E" : "_W"));
                blocker.transform.SetParent(parent, false);
                blocker.transform.position = Mirror(blueCenter, east);
                var box = blocker.AddComponent<BoxCollider>();
                box.size = size;
                box.isTrigger = true;
                blocker.AddComponent<VehicleBlocker>();
            }
        }

        private static void CreateBayPair(string name, Vector3 bluePosition, float blueYaw, bool onlyForBigTeams, Transform parent)
        {
            for (int side = 0; side < 2; side++)
            {
                bool east = side == 1;
                var bay = new GameObject(name + (east ? "_E" : "_W"));
                bay.transform.SetParent(parent, false);
                bay.transform.position = Mirror(bluePosition, east);
                bay.transform.rotation = Quaternion.Euler(0f, east ? -blueYaw : blueYaw, 0f);
                bay.AddComponent<VehicleBay>().Configure(onlyForBigTeams);
            }
        }

        /// <summary>Flat plates without a collider, so nothing trips over them.</summary>
        private static void CreateBoostPadPair(string name, Vector3 blueCenter, Vector3 size, Transform parent, Material material)
        {
            for (int side = 0; side < 2; side++)
            {
                bool east = side == 1;
                ProBuilderMesh mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
                GameObject pad = mesh.gameObject;
                pad.name = name + (east ? "_E" : "_W");
                pad.transform.SetParent(parent, false);
                pad.transform.position = Mirror(blueCenter, east);
                ApplyMaterial(mesh, material);
                RemoveColliders(pad);
                pad.AddComponent<BoostPad>().Configure(new Vector2(size.x, size.z));
                GameObjectUtility.SetStaticEditorFlags(pad, MapStaticFlags);
            }
        }

        /// <summary>Flat round plates to drive over, with the gadget floating above.</summary>
        private static void CreateGadgetPadPair(string name, Vector3 bluePosition, GadgetKind kind, Transform parent, Dictionary<MatId, Material> materials)
        {
            float radius = GadgetSetup.LoadSettings().padRadius;
            PaletteMesh item = GadgetSetup.CreateItemMesh(kind);
            for (int side = 0; side < 2; side++)
            {
                bool east = side == 1;
                ProBuilderMesh plate = ShapeGenerator.GenerateCylinder(PivotLocation.Center, 20, radius, 0.1f, 0);
                GameObject pad = plate.gameObject;
                pad.name = name + (east ? "_E" : "_W");
                pad.transform.SetParent(parent, false);
                pad.transform.position = Mirror(bluePosition, east);
                ApplyMaterial(plate, materials[MatId.Interact]);
                RemoveColliders(pad);

                Renderer floating = CreateMeshObject($"Item_{kind}", item, pad.transform, PaletteMesh.LoadMaterial());
                floating.transform.localPosition = Vector3.up * 1.6f;
                pad.AddComponent<GadgetPad>().Configure(kind, floating.gameObject);
            }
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

        private static void CreateTrackVolume(Transform parent)
        {
            var go = new GameObject("TrackNotWalkable");
            go.transform.SetParent(parent, false);
            var volume = go.AddComponent<NavMeshModifierVolume>();
            volume.center = TrackVolumeCenter;
            volume.size = TrackVolumeSize;
            volume.area = NotWalkableArea;
        }

        private static void CreateLink(LinkSpec spec, bool east, Transform parent, int ladderArea)
        {
            Vector3 start = SnapToNavMesh(Mirror(spec.Start, east));
            Vector3 end = SnapToNavMesh(Mirror(spec.End, east));

            var go = new GameObject(spec.Mirrored ? spec.Name + (east ? "_E" : "_W") : spec.Name);
            go.transform.SetParent(parent, false);
            go.transform.position = (start + end) * 0.5f;

            var link = go.AddComponent<NavMeshLink>();
            link.agentTypeID = 0;
            link.startPoint = go.transform.InverseTransformPoint(start);
            link.endPoint = go.transform.InverseTransformPoint(end);
            link.width = spec.Width;
            link.bidirectional = spec.Bidirectional;
            link.area = spec.IsLadder ? ladderArea : WalkableArea;
            link.UpdateLink();

            // The unmirrored links are the track crossings.
            if (!spec.Mirrored) go.AddComponent<TrainCrossingLink>();
        }

        private static void CreateMortarSpawn(Transform parent)
        {
            Transform mount = parent.Find("SK_C_MortarMount");
            float halfHeight = mount.GetComponent<BoxCollider>().size.y * 0.5f;
            mount.gameObject.AddComponent<MortarSpawnPoint>().Configure(halfHeight, LoadMortarSettings());
        }

        // Section 7.2: a copy of the Ruined Town mortar with more range and a wider, slower shell.
        private static MortarSettings LoadMortarSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<MortarSettings>(MapMortarSettingsPath);
            if (settings != null) return settings;
            settings = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<MortarSettings>(MortarSettingsPath));
            settings.reloadSeconds = 3.5f;
            settings.minRange = 16f;
            settings.maxRange = 46f;
            settings.splashRadius = 4.5f;
            settings.flightDuration = 2f;
            settings.overheadCameraHeight = 44f;
            AssetDatabase.CreateAsset(settings, MapMortarSettingsPath);
            return settings;
        }

        private static TrainSettings LoadTrainSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<TrainSettings>(TrainSettingsPath);
            if (settings != null) return settings;
            settings = ScriptableObject.CreateInstance<TrainSettings>();
            AssetDatabase.CreateAsset(settings, TrainSettingsPath);
            return settings;
        }

        private static void CreateTrain(TrainSettings settings, Transform parent, Dictionary<MatId, Material> materials)
        {
            var train = new GameObject("Train");
            train.transform.SetParent(parent, false);
            var body = new GameObject("Body");
            body.transform.SetParent(train.transform, false);

            // The front of the train is at the body's origin and the wagons follow behind it.
            float spacing = settings.length / WagonCount;
            float boxHeight = settings.height - WheelHeight;
            var mesh = new PaletteMesh();
            for (int i = 0; i < WagonCount; i++)
            {
                var center = new Vector3(0f, WheelHeight + boxHeight * 0.5f, -spacing * (i + 0.5f));
                mesh.AddBox(center, new Vector3(settings.width, boxHeight, spacing - WagonGap), materials[i == 0 ? MatId.Interact : MatId.Cover]);
            }
            mesh.AddBox(new Vector3(0f, WheelHeight * 0.5f, -settings.length * 0.5f),
                new Vector3(settings.width * 0.7f, WheelHeight, settings.length - WagonGap), materials[MatId.Ground]);
            CreateMeshObject("Wagons", mesh, body.transform, PaletteMesh.LoadMaterial());

            AudioSource rumble = CreateSound("Rumble", body.transform, new Vector3(0f, 2f, -spacing), true, 8f, 60f);
            AudioSource horn = CreateSound("Horn", train.transform, new Vector3(0f, 2f, 0f), false, 40f, 160f);
            train.AddComponent<MapTrain>().Configure(settings, body.transform, HalfTrack, rumble, horn);
            train.AddComponent<TrainHazard>();
        }

        private static void CreateSignal(float z, Transform parent, Dictionary<MatId, Material> materials)
        {
            var signal = new GameObject($"Signal_Z{z:0}");
            signal.transform.SetParent(parent, false);
            signal.transform.position = new Vector3(0f, 0f, z);

            var lamps = new PaletteMesh();
            foreach (float x in new[] { -SignalPostX, SignalPostX })
            {
                CreateSignalPost(new Vector3(x, SignalHeight * 0.5f, z), signal.transform, materials[MatId.Wall]);
                lamps.AddBox(new Vector3(x, SignalHeight, 0f), new Vector3(0.6f, 0.6f, 0.6f), materials[MatId.Signal]);
            }
            Renderer lampRenderer = CreateMeshObject("Lamps", lamps, signal.transform, PaletteMesh.LoadMaterial());
            AudioSource bell = CreateSound("Bell", signal.transform, Vector3.up * SignalHeight, true, 6f, 45f);
            signal.AddComponent<TrainSignal>().Configure(new[] { lampRenderer }, bell);
        }

        private static WormSettings LoadWormSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<WormSettings>(WormSettingsPath);
            if (settings != null) return settings;
            settings = ScriptableObject.CreateInstance<WormSettings>();
            AssetDatabase.CreateAsset(settings, WormSettingsPath);
            return settings;
        }

        private static void CreateWorm(WormSettings settings, Transform parent, Dictionary<MatId, Material> materials)
        {
            var worm = new GameObject("Worm");
            worm.transform.SetParent(parent, false);
            Material palette = PaletteMesh.LoadMaterial();

            var bulgeMesh = new PaletteMesh();
            bulgeMesh.Add(Resources.GetBuiltinResource<Mesh>("Sphere.fbx"), Matrix4x4.Scale(new Vector3(5f, 1.8f, 5f)), materials[MatId.Sand]);

            // Thinner towards the top, with an open ring of teeth. The origin is the lower end.
            var bodyMesh = new PaletteMesh();
            for (int i = 0; i < WormSegments; i++)
            {
                float width = Mathf.Lerp(3.4f, 2.2f, i / (float)(WormSegments - 1));
                bodyMesh.AddCylinder(new Vector3(0f, 0.7f + i * 1.3f, 0f), Quaternion.identity, new Vector3(width, 0.6f, width), materials[i % 2 == 0 ? MatId.Cover : MatId.Wood]);
            }
            for (int i = 0; i < 6; i++)
            {
                Vector3 side = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward;
                bodyMesh.AddBox(new Vector3(0f, 6.9f, 0f) + side * 0.9f, new Vector3(0.25f, 0.9f, 0.25f), materials[MatId.Roof]);
            }

            var sides = new MapWorm.Side[2];
            for (int i = 0; i < sides.Length; i++)
            {
                bool east = i == 1;
                string suffix = east ? "_E" : "_W";
                var holes = new Transform[WormHoles.Length];
                for (int h = 0; h < holes.Length; h++) holes[h] = CreateWormHole($"WORM_{h + 1}{suffix}", Mirror(WormHoles[h], east), settings.radius, worm.transform, materials);

                Renderer bulge = CreateMeshObject("WormBulge", bulgeMesh, worm.transform, palette);
                Renderer body = CreateMeshObject("WormBody", bodyMesh, worm.transform, palette);
                bulge.name += suffix;
                body.name += suffix;
                sides[i] = new MapWorm.Side
                {
                    holes = holes,
                    bulge = bulge.transform,
                    body = body.transform,
                    burst = CreateSandBurst("WormBurst" + suffix, worm.transform, materials[MatId.Sand]),
                    rumble = CreateSound("WormRumble" + suffix, bulge.transform, Vector3.zero, true, 8f, 50f)
                };
                sides[i].rumble.transform.SetParent(worm.transform, false);
                sides[i].rumble.transform.position = Mirror(WormHoles[1], east);
            }
            worm.AddComponent<MapWorm>().Configure(settings, sides);
            worm.AddComponent<WormHazard>();
        }

        // A dark patch as big as the breach, so players learn where the worm comes out.
        private static Transform CreateWormHole(string name, Vector3 position, float radius, Transform parent, Dictionary<MatId, Material> materials)
        {
            ProBuilderMesh mark = ShapeGenerator.GenerateCylinder(PivotLocation.Center, 24, radius, HoleMarkHeight, 0);
            mark.name = name;
            mark.transform.SetParent(parent, false);
            mark.transform.position = position;
            ApplyMaterial(mark, materials[MatId.Cover]);
            RemoveColliders(mark.gameObject);
            return mark.transform;
        }

        private static ParticleSystem CreateSandBurst(string name, Transform parent, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f); // the cone points up
            var particles = go.AddComponent<ParticleSystem>();
            particles.Stop();

            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(8f, 16f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.8f);
            main.gravityModifier = 2f;
            main.maxParticles = BurstPieces;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)BurstPieces) });

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 30f;
            shape.radius = 2f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return particles;
        }

        private static void CreateSignalPost(Vector3 center, Transform parent, Material material)
        {
            ProBuilderMesh mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(0.2f, SignalHeight, 0.2f));
            mesh.name = "Post";
            mesh.transform.SetParent(parent, false);
            mesh.transform.position = center;
            ApplyMaterial(mesh, material);
            RemoveColliders(mesh.gameObject);
        }

        private static AudioSource CreateSound(string name, Transform parent, Vector3 localPosition, bool loop, float fullVolumeDistance, float silentDistance)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = fullVolumeDistance;
            source.maxDistance = silentDistance;
            return source;
        }

        // The NavMesh stops 0.5 m before edges, so spec points near an edge move just inside it.
        private static Vector3 SnapToNavMesh(Vector3 point)
        {
            if (!NavMesh.SamplePosition(point, out NavMeshHit hit, 1.5f, NavMesh.AllAreas))
            {
                Debug.LogWarning($"[DesertRallyBlockoutBuilder] No NavMesh near link point {point}.");
                return point;
            }

            var offset = new Vector3(hit.position.x - point.x, 0f, hit.position.z - point.z);
            if (offset.sqrMagnitude < 0.0001f) return new Vector3(point.x, hit.position.y, point.z);

            Vector3 inside = hit.position + offset.normalized * 0.25f;
            return NavMesh.SamplePosition(inside, out NavMeshHit insideHit, 0.5f, NavMesh.AllAreas) ? insideHit.position : hit.position;
        }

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
            SetPrefab(so, "doorPrefab", "LockableDoor");
            SetPrefab(so, "mortarPrefab", "CenterMortar");
            SetPrefab(so, "buggyPrefab", "Buggy");
            SetPrefab(so, "gadgetsPrefab", "MapGadgets");
            so.FindProperty("sessionName").stringValue = DevSessionName;
            var roomSettings = AssetDatabase.LoadAssetAtPath<RoomSettings>(RoomSettingsPath);
            if (roomSettings != null) so.FindProperty("fixedRegion").stringValue = roomSettings.fixedRegion;

            SerializedProperty spawns = so.FindProperty("spawnPoints");
            spawns.arraySize = 2;
            spawns.GetArrayElementAtIndex(0).objectReferenceValue = spawnA;
            spawns.GetArrayElementAtIndex(1).objectReferenceValue = spawnB;
            so.ApplyModifiedPropertiesWithoutUndo();
            BotSetup.WireBootstrap(bootstrap);

            if (UnityEngine.Object.FindAnyObjectByType<CrosshairUI>() == null)
            {
                new GameObject("CrosshairUI").AddComponent<CrosshairUI>();
            }
            GameHudSetup.EnsureGameHudInCurrentScene();

            Camera camera = Camera.main;
            if (camera == null) return;
            if (!camera.TryGetComponent(out ThirdPersonCamera follow)) follow = camera.gameObject.AddComponent<ThirdPersonCamera>();
            follow.Settings = AssetDatabase.LoadAssetAtPath<FlagBandits.Player.PlayerSettings>(PlayerSettingsPath);
        }

        private static void SetPrefab(SerializedObject bootstrap, string property, string prefabName)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/{prefabName}.prefab");
            if (prefab == null) Debug.LogError($"[DesertRallyBlockoutBuilder] Prefab {prefabName} not found.");
            else bootstrap.FindProperty(property).objectReferenceValue = prefab.GetComponent<NetworkObject>();
        }

        // Shares Ruined Town's blockout materials. TeamMaterialSwapper finds M_TeamBlue and M_TeamRed by name.
        private static Dictionary<MatId, Material> LoadMaterials()
        {
            var materials = new Dictionary<MatId, Material>();
            foreach (MatId id in Enum.GetValues(typeof(MatId)))
            {
                string path = $"{MaterialsDir}/M_{id}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null && NewMaterialColors.TryGetValue(id, out Color color))
                {
                    material = new Material(AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/M_Ground.mat"));
                    material.SetColor("_BaseColor", color);
                    AssetDatabase.CreateAsset(material, path);
                }
                if (material == null) Debug.LogError($"[DesertRallyBlockoutBuilder] Material {path} not found.");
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
