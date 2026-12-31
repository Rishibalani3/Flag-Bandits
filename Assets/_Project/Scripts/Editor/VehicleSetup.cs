#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using Fusion;
using FlagBandits.Combat;
using FlagBandits.Vehicles;

namespace FlagBandits.Editor
{
    /// <summary>Creates VehicleSettings, WeaponSettings_VehicleMG, Buggy.prefab and its greybox look, and lets Player.prefab ride. Re-runnable.</summary>
    public static class VehicleSetup
    {
        public const string BuggyPrefabPath = "Assets/_Project/Prefabs/Buggy.prefab";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        private const string SettingsPath = "Assets/_Project/Settings/VehicleSettings.asset";
        private const string GunSettingsPath = "Assets/_Project/Settings/WeaponSettings_VehicleMG.asset";
        private const string MaterialsDir = "Assets/_Project/Materials/Blockout";
        private const float GunHeightAboveSeat = 0.75f;
        private const float GunSideOffset = 0.5f; // beside the gunner, so they can see it from behind
        private static readonly Color BodyColor = new Color(0.93f, 0.45f, 0.13f);

        [MenuItem("Flag Bandits/Setup Buggy")]
        public static void SetupBuggy()
        {
            var settings = AssetDatabase.LoadAssetAtPath<VehicleSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<VehicleSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }

            CreateBuggyPrefab(settings, LoadGunSettings());
            AddRiderToPlayer();
            Fusion.Editor.NetworkProjectConfigImporter.RebuildPrefabHash();
            AssetDatabase.Refresh();
            Fusion.Editor.NetworkProjectConfigUtilities.ImportGlobalConfig();
            Debug.Log("[VehicleSetup] Buggy.prefab, VehicleSettings.asset and Player.prefab are ready.");
        }

        private static void CreateBuggyPrefab(VehicleSettings settings, WeaponSettings gunSettings)
        {
            var root = new GameObject("Buggy");
            try
            {
                // The collider starts at step height, so ramps and small edges pass under it.
                var box = root.AddComponent<BoxCollider>();
                float boxHeight = settings.height - settings.maxStep;
                box.center = new Vector3(0f, settings.maxStep + boxHeight * 0.5f, 0f);
                box.size = new Vector3(settings.width, boxHeight, settings.length);

                var rigidbody = root.AddComponent<Rigidbody>();
                rigidbody.isKinematic = true;
                rigidbody.useGravity = false;

                // Bots walk around parked buggies.
                var obstacle = root.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.center = new Vector3(0f, settings.height * 0.5f, 0f);
                obstacle.size = new Vector3(settings.width, settings.height, settings.length);
                obstacle.carving = true;
                obstacle.carveOnlyStationary = true;

                var networkObject = root.AddComponent<NetworkObject>();
                root.AddComponent<NetworkTransform>();
                GameObject visual = CreateVisual(root.transform);
                root.AddComponent<NetworkBuggy>().Configure(settings, visual, CreateBoostFlame(visual.transform));
                AddMountedGun(root, visual.transform, settings, gunSettings);
                root.AddComponent<Roadkill>();

                // The driver takes it over, and it stays when the driver leaves the game.
                NetworkObjectFlags flags = networkObject.Flags | NetworkObjectFlags.AllowStateAuthorityOverride;
                flags &= ~NetworkObjectFlags.MasterClientObject;
                flags &= ~NetworkObjectFlags.DestroyWhenStateAuthorityLeaves;
                networkObject.Flags = flags;

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, BuggyPrefabPath);
                AssetDatabase.SetLabels(saved, new[] { Fusion.Editor.NetworkProjectConfigImporter.FusionPrefabTag });
                // Fusion only lists prefabs whose label is already saved.
                EditorUtility.SetDirty(saved);
                AssetDatabase.SaveAssetIfDirty(saved);
                AssetDatabase.ImportAsset(BuggyPrefabPath, ImportAssetOptions.ForceUpdate);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject CreateVisual(Transform root)
        {
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root, false);
            Material body = LoadBodyMaterial();
            Material dark = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/M_Ground.mat");

            AddPart(PrimitiveType.Cube, "Chassis", new Vector3(0f, 0.6f, 0f), new Vector3(1.7f, 0.4f, 3.4f), body, visual.transform);
            AddPart(PrimitiveType.Cube, "Hood", new Vector3(0f, 0.9f, 1.25f), new Vector3(1.5f, 0.3f, 0.9f), body, visual.transform);
            AddPart(PrimitiveType.Cube, "GunnerRail", new Vector3(0f, 1.05f, -1.55f), new Vector3(1.6f, 0.5f, 0.15f), body, visual.transform);
            foreach (float x in new[] { -0.75f, 0.75f })
            {
                AddPart(PrimitiveType.Cube, "CagePost", new Vector3(x, 1.15f, 0.9f), new Vector3(0.12f, 0.7f, 0.12f), dark, visual.transform);
                AddPart(PrimitiveType.Cube, "CageBar", new Vector3(x, 1.45f, 0.35f), new Vector3(0.12f, 0.1f, 1.2f), dark, visual.transform);
                foreach (float z in new[] { -1.2f, 1.2f })
                {
                    Transform wheel = AddPart(PrimitiveType.Cylinder, "Wheel", new Vector3(x * 1.27f, 0.45f, z), new Vector3(0.9f, 0.15f, 0.9f), dark, visual.transform);
                    wheel.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }
            }
            return visual;
        }

        private static GameObject CreateBoostFlame(Transform visual)
        {
            var flame = new GameObject("BoostFlame");
            flame.transform.SetParent(visual, false);
            Material material = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/M_Interact.mat");
            foreach (float x in new[] { -0.45f, 0.45f })
            {
                AddPart(PrimitiveType.Cube, "Flame", new Vector3(x, 0.6f, -2.1f), new Vector3(0.25f, 0.25f, 0.8f), material, flame.transform);
            }
            flame.SetActive(false);
            return flame;
        }

        // The gun circles around the gunner, high enough to look over the driver's head.
        private static void AddMountedGun(GameObject root, Transform visual, VehicleSettings settings, WeaponSettings gunSettings)
        {
            Material dark = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/M_Ground.mat");
            var pivot = new GameObject("GunPivot").transform;
            pivot.SetParent(visual, false);
            pivot.localPosition = settings.gunnerSeat + Vector3.up * GunHeightAboveSeat;

            AddPart(PrimitiveType.Cube, "Receiver", new Vector3(GunSideOffset, 0f, 0.8f), new Vector3(0.22f, 0.24f, 0.6f), dark, pivot);
            AddPart(PrimitiveType.Cube, "AmmoBox", new Vector3(GunSideOffset + 0.22f, -0.04f, 0.75f), new Vector3(0.2f, 0.26f, 0.32f), LoadBodyMaterial(), pivot);
            Transform barrel = AddPart(PrimitiveType.Cube, "Barrel", new Vector3(GunSideOffset, 0.03f, 1.4f), new Vector3(0.1f, 0.1f, 0.7f), dark, pivot);
            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(pivot, false);
            muzzle.localPosition = new Vector3(GunSideOffset, 0.03f, 1.8f);
            root.AddComponent<MountedGun>().Configure(gunSettings, pivot, barrel, muzzle);
        }

        // MAP_DESERT_RALLY.md section 12.
        private static WeaponSettings LoadGunSettings()
        {
            var gun = AssetDatabase.LoadAssetAtPath<WeaponSettings>(GunSettingsPath);
            if (gun != null) return gun;
            gun = ScriptableObject.CreateInstance<WeaponSettings>();
            gun.weaponType = WeaponType.VehicleMG;
            gun.weaponName = "Mounted MG";
            gun.damage = 10f;
            gun.fireRate = 12f;
            gun.maxRange = 60f;
            gun.enableDamageFalloff = false;
            gun.spreadAngleDegrees = 1.5f;
            gun.overheatSeconds = 4f;
            gun.cooldownSeconds = 2.5f;
            gun.tracerColor = new Color(1f, 0.6f, 0.15f, 1f);
            AssetDatabase.CreateAsset(gun, GunSettingsPath);
            return gun;
        }

        private static Transform AddPart(PrimitiveType shape, string name, Vector3 center, Vector3 scale, Material material, Transform parent)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = center;
            part.transform.localScale = scale;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part.transform;
        }

        private static Material LoadBodyMaterial()
        {
            string path = $"{MaterialsDir}/M_Buggy.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/M_Ground.mat"));
            material.SetColor("_BaseColor", BodyColor);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void AddRiderToPlayer()
        {
            GameObject player = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                if (player.GetComponent<VehicleRider>() != null) return;
                player.AddComponent<VehicleRider>();
                PrefabUtility.SaveAsPrefabAsset(player, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(player);
            }
        }
    }
}
#endif
