#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using FlagBandits.Combat;
using FlagBandits.Gameplay;
using FlagBandits.Network;
using FlagBandits.Player;
using FlagBandits.UI;
using PlayerSettings = FlagBandits.Player.PlayerSettings;

namespace FlagBandits.Editor
{
    /// <summary>
    /// Builds Assets/_Project/Scenes/Test_Jetpack.unity: the test lanes of docs/design/MAP_SKY_ISLANDS.md, section 14, step 1.
    /// Re-runnable: replaces the whole scene. Keeps the values in JetpackSettings.asset.
    /// The scene must stay out of the Build Settings list.
    /// </summary>
    public static class JetpackTestSceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Test_Jetpack.unity";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        private const string PlayerSettingsPath = "Assets/_Project/Settings/PlayerSettings.asset";
        private const string JetpackSettingsPath = "Assets/_Project/Settings/JetpackSettings.asset";
        private const string MapRulesPath = "Assets/_Project/Settings/MapRules_JetpackTest.asset";
        private const string HudPrefabPath = "Assets/_Project/Prefabs/UI/GameHUD.prefab";
        private const string ThemePath = "Assets/_Project/Settings/UITheme.asset";
        private const string MaterialsDir = "Assets/_Project/Materials/Blockout";

        private const float LaneSpacing = 14f;
        private const float StartTop = 20f;
        private const float CeilingUnderside = 24f;
        private const int AirFeatureLanes = 3;
        private const float UpdraftRadius = 2.5f;
        private const float SpawnX = -6f;
        private const float SpawnLift = 1.1f;
        private const float StartYaw = 90f;
        private static readonly Vector3 PadSize = new Vector3(8f, 1f, 8f);

        private readonly struct LaneSpec
        {
            public readonly string Name;
            public readonly float Gap;
            public readonly float LandingTop;
            public readonly Vector3 LandingSize;
            public readonly string Carrier;
            public readonly string Normal;

            public LaneSpec(string name, float gap, float landingTop, Vector3 landingSize, string carrier, string normal)
            {
                Name = name;
                Gap = gap;
                LandingTop = landingTop;
                LandingSize = landingSize;
                Carrier = carrier;
                Normal = normal;
            }
        }

        private static readonly LaneSpec[] Lanes =
        {
            new LaneSpec("Home to Orchard", 7f, 22f, PadSize, "lands", "lands"),
            new LaneSpec("Orchard to Donut", 7f, 24f, PadSize, "lands", "lands"),
            new LaneSpec("K1 to K2 to K3", 8f, 22f, PadSize, "lands", "lands"),
            new LaneSpec("Home to Pier", 8f, 20f, PadSize, "lands", "lands"),
            new LaneSpec("Root to Cellar, and back", 8.5f, 19f, PadSize, "lands both ways", "lands"),
            new LaneSpec("Porch to Root, and back", 8.1f, 18f, PadSize, "lands both ways", "lands"),
            new LaneSpec("Too far for a carrier", 12f, 20f, PadSize, "MUST FALL", "lands"),
            new LaneSpec("6 m climb (go straight up first)", 0f, 26f, PadSize, "lands", "lands"),
            new LaneSpec("12 m climb (go straight up first)", 0f, 32f, PadSize, "MUST FALL SHORT", "lands"),
            new LaneSpec("Trust Fall: walk off, no jump", 2.5f, 8f, new Vector3(7f, 1f, 16f), "lands about 4.9 m out", "sprinting overshoots"),
        };

        [MenuItem("Flag Bandits/Build Jetpack Test Scene")]
        public static void BuildFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        /// <summary>Builds without asking to save open scenes first. Unsaved changes in them are lost.</summary>
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            // Fusion gives the player an id when the scene is saved, and that fails in a scene that has no file yet.
            EditorSceneManager.SaveScene(scene, ScenePath);

            // Loaded after the new scene, because opening one unloads assets that nothing uses yet.
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            var playerSettings = AssetDatabase.LoadAssetAtPath<PlayerSettings>(PlayerSettingsPath);
            var hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath);
            var theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            if (playerPrefab == null || playerSettings == null || hudPrefab == null || theme == null)
            {
                Debug.LogError("[JetpackTestSceneBuilder] Player prefab, PlayerSettings, GameHUD prefab or UITheme not found.");
                return;
            }

            MapRules rules = LoadOrCreate<MapRules>(MapRulesPath);
            rules.jetpackEnabled = true;
            rules.fallKills = false; // a miss puts you back at the start of the lane
            EditorUtility.SetDirty(rules);
            playerSettings.jetpack = LoadOrCreate<JetpackSettings>(JetpackSettingsPath);
            EditorUtility.SetDirty(playerSettings);
            AssetDatabase.SaveAssets();

            var pads = new GameObject("Lanes").transform;
            var hudLanes = new JetpackTestHud.Lane[Lanes.Length + 1 + AirFeatureLanes];
            for (int i = 0; i < Lanes.Length; i++)
            {
                LaneSpec lane = Lanes[i];
                float z = i * LaneSpacing;
                CreateStartPad(i, z, pads);
                CreateBox($"Lane{i + 1}_Landing", new Vector3(lane.Gap + lane.LandingSize.x * 0.5f, lane.LandingTop - lane.LandingSize.y * 0.5f, z), lane.LandingSize, "M_Interact", pads);
                hudLanes[i] = CreateHudLane(lane.Name, z, lane.Carrier, lane.Normal);
            }

            int ceilingLane = Lanes.Length;
            float ceilingZ = ceilingLane * LaneSpacing;
            CreateStartPad(ceilingLane, ceilingZ, pads);
            CreateBox($"Lane{ceilingLane + 1}_Ceiling", new Vector3(-PadSize.x * 0.5f, CeilingUnderside + PadSize.y * 0.5f, ceilingZ), PadSize, "M_Wall", pads);
            hudLanes[ceilingLane] = CreateHudLane("Ceiling", ceilingZ, "drops at once, never sticks", "drops at once, never sticks");

            CreateAirFeatureLanes(hudLanes, ceilingLane + 1, pads);

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.SetPositionAndRotation(hudLanes[0].spawn, Quaternion.Euler(0f, StartYaw, 0f));
            SetupOfflinePlayer(player);

            SetupCamera(player.transform, playerSettings);
            new GameObject("CrosshairUI").AddComponent<CrosshairUI>(); // the fuel arc sits beside it
            RectTransform uiRoot = CreateCanvas(theme);
            CreateTouchControls(hudPrefab, uiRoot);
            CreateSceneLogic(rules, player.GetComponent<PlayerMovement>(), hudLanes, uiRoot, theme);

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[JetpackTestSceneBuilder] Built {ScenePath}.");
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>The geyser, the updraft under the Donut and the Ring Run, with the distances of the map (sections 7.1 and 7.2).</summary>
        private static void CreateAirFeatureLanes(JetpackTestHud.Lane[] hudLanes, int firstLane, Transform parent)
        {
            // Home (20) to K1 (12 m higher). The column touches the edge, K1 starts 4 m from its middle.
            float z = firstLane * LaneSpacing;
            CreateStartPad(firstLane, z, parent);
            AirFeatureBuilder.CreateUpdraft($"Lane{firstLane + 1}_Geyser", new Vector3(UpdraftRadius, StartTop - 6f, z), UpdraftRadius, 18f, parent);
            CreateBox($"Lane{firstLane + 1}_Landing", new Vector3(10.5f, StartTop + 11.5f, z), PadSize, "M_Interact", parent);
            hudLanes[firstLane] = CreateHudLane("Geyser: step off, ride up, steer forward", z, "lands 12 m higher", "lands 12 m higher");

            // Cellar (20) to Donut (15 m higher) through its hole. You start outside the column.
            int donut = firstLane + 1;
            z = donut * LaneSpacing;
            CreateStartPad(donut, z, parent);
            AirFeatureBuilder.CreateUpdraft($"Lane{donut + 1}_Updraft", new Vector3(-PadSize.x * 0.5f, StartTop, z), UpdraftRadius, 17f, parent);
            CreateBox($"Lane{donut + 1}_Landing", new Vector3(3f, StartTop + 14f, z), new Vector3(8f, 2f, 8f), "M_Interact", parent);
            hudLanes[donut] = CreateHudLane("Donut updraft: walk in, steer forward at the top", z, "lands 15 m higher", "lands 15 m higher");
            hudLanes[donut].spawn.x = -7.4f;

            // Pier to pier: 64 m with five rings.
            int ringRun = firstLane + 2;
            z = ringRun * LaneSpacing;
            CreateStartPad(ringRun, z, parent);
            for (int i = 0; i < 5; i++)
            {
                AirFeatureBuilder.CreateRing($"Lane{ringRun + 1}_Ring{i + 1}", new Vector3(8f + 12f * i, StartTop + 5.5f, z), Vector3.right, parent);
            }
            CreateBox($"Lane{ringRun + 1}_Landing", new Vector3(70f, StartTop - 0.5f, z), new Vector3(12f, 1f, 9f), "M_Interact", parent);
            hudLanes[ringRun] = CreateHudLane("Ring Run", z, "about 7 s, missing one ring = FALLS", "about 5 s, can skip one ring");
        }

        private static JetpackTestHud.Lane CreateHudLane(string name, float z, string carrier, string normal)
        {
            return new JetpackTestHud.Lane
            {
                name = name,
                spawn = new Vector3(SpawnX, StartTop + SpawnLift, z),
                carrierResult = carrier,
                normalResult = normal
            };
        }

        private static void CreateStartPad(int laneIndex, float z, Transform parent)
        {
            CreateBox($"Lane{laneIndex + 1}_Start", new Vector3(-PadSize.x * 0.5f, StartTop - PadSize.y * 0.5f, z), PadSize, "M_Cover", parent);
        }

        private static void CreateBox(string name, Vector3 center, Vector3 size, string materialName, Transform parent)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.position = center;
            box.transform.localScale = size;
            box.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/{materialName}.mat");
        }

        private static void SetupOfflinePlayer(GameObject player)
        {
            // Both read networked values, which throws errors in a scene without Photon.
            player.GetComponent<NetworkPlayer>().enabled = false;
            player.GetComponent<WeaponLoadout>().enabled = false;

            // Off in the prefab. NetworkPlayer normally turns them on.
            player.GetComponent<PlayerInput>().enabled = true;
            player.GetComponent<PlayerMovement>().enabled = true;
            player.GetComponent<PlayerShooter>().enabled = true;
        }

        private static void SetupCamera(Transform player, PlayerSettings playerSettings)
        {
            var so = new SerializedObject(Camera.main.gameObject.AddComponent<ThirdPersonCamera>());
            so.FindProperty("target").objectReferenceValue = player;
            so.FindProperty("settings").objectReferenceValue = playerSettings;
            so.FindProperty("yaw").floatValue = StartYaw;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RectTransform CreateCanvas(UITheme theme)
        {
            var canvasObject = new GameObject("TestCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            theme.ApplyCanvasScaler(canvasObject.GetComponent<CanvasScaler>());

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            RectTransform safeArea = MobileUiFactory.CreateStretched("SafeArea", canvasObject.transform);
            safeArea.gameObject.AddComponent<SafeAreaFitter>().Configure(theme, true);
            return safeArea;
        }

        /// <summary>Takes the real touch controls out of GameHUD.prefab. The rest of the HUD needs Photon.</summary>
        private static void CreateTouchControls(GameObject hudPrefab, RectTransform parent)
        {
            var hud = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);
            PrefabUtility.UnpackPrefabInstance(hud, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var controls = hud.GetComponentInChildren<MobileControlsUI>(true);
            controls.transform.SetParent(parent, false);
            Object.DestroyImmediate(hud);

            // Its Update hides the controls without an online player. JetpackTestTouch shows them instead.
            controls.enabled = false;
            var source = new SerializedObject(controls);
            foreach (string unused in new[] { "reloadButton", "grenadeButton", "contextButton" })
            {
                ((Component)source.FindProperty(unused).objectReferenceValue).gameObject.SetActive(false);
            }

            var touch = new SerializedObject(controls.gameObject.AddComponent<JetpackTestTouch>());
            touch.FindProperty("controlsRoot").objectReferenceValue = source.FindProperty("controlsRoot").objectReferenceValue;
            touch.FindProperty("jumpButton").objectReferenceValue = source.FindProperty("jumpButton").objectReferenceValue;
            touch.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateSceneLogic(MapRules rules, PlayerMovement player, JetpackTestHud.Lane[] lanes, RectTransform uiRoot, UITheme theme)
        {
            var source = new SerializedObject(new GameObject("MapRules").AddComponent<MapRulesSource>());
            source.FindProperty("rules").objectReferenceValue = rules;
            source.ApplyModifiedPropertiesWithoutUndo();

            var hud = new SerializedObject(new GameObject("JetpackTestHud").AddComponent<JetpackTestHud>());
            hud.FindProperty("player").objectReferenceValue = player;
            hud.FindProperty("uiRoot").objectReferenceValue = uiRoot;
            hud.FindProperty("theme").objectReferenceValue = theme;
            SerializedProperty list = hud.FindProperty("lanes");
            list.arraySize = lanes.Length;
            for (int i = 0; i < lanes.Length; i++)
            {
                SerializedProperty lane = list.GetArrayElementAtIndex(i);
                lane.FindPropertyRelative("name").stringValue = lanes[i].name;
                lane.FindPropertyRelative("spawn").vector3Value = lanes[i].spawn;
                lane.FindPropertyRelative("carrierResult").stringValue = lanes[i].carrierResult;
                lane.FindPropertyRelative("normalResult").stringValue = lanes[i].normalResult;
            }
            hud.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
