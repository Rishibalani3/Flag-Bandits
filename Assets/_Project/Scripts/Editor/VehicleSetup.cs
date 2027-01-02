#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using Fusion;
using FlagBandits.Bots;
using FlagBandits.Combat;
using FlagBandits.Vehicles;

namespace FlagBandits.Editor
{
    /// <summary>Creates VehicleSettings, WeaponSettings_VehicleMG, Buggy.prefab and its greybox look, and lets Player.prefab and Bot.prefab ride. Re-runnable.</summary>
    public static class VehicleSetup
    {
        public const string BuggyPrefabPath = "Assets/_Project/Prefabs/Buggy.prefab";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        private const string BotPrefabPath = "Assets/_Project/Prefabs/Bot.prefab";
        private const string SettingsPath = "Assets/_Project/Settings/VehicleSettings.asset";
        private const string GunSettingsPath = "Assets/_Project/Settings/WeaponSettings_VehicleMG.asset";
        private const string MaterialsDir = "Assets/_Project/Materials/Blockout";
        private const string MeshesDir = "Assets/_Project/Meshes/Buggy";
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
            AddMissing(PlayerPrefabPath, typeof(VehicleRider));
            AddMissing(BotPrefabPath, typeof(VehicleRider), typeof(BotPassenger), typeof(BotGunner));
            Fusion.Editor.NetworkProjectConfigImporter.RebuildPrefabHash();
            AssetDatabase.Refresh();
            Fusion.Editor.NetworkProjectConfigUtilities.ImportGlobalConfig();
            Debug.Log("[VehicleSetup] Buggy.prefab, VehicleSettings.asset, Player.prefab and Bot.prefab are ready.");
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
                root.AddComponent<BuggyGadgets>().Configure(GadgetSetup.LoadSettings(), GadgetSetup.CreateRocketModel(visual.transform));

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

        // One mesh for everything that never moves, so a parked buggy costs three draw calls: body, gun and barrel.
        private static GameObject CreateVisual(Transform root)
        {
            Material body = LoadBodyMaterial();
            Material dark = LoadDarkMaterial();

            var mesh = new PaletteMesh();
            mesh.AddBox(new Vector3(0f, 0.6f, 0f), new Vector3(1.7f, 0.4f, 3.4f), body);          // chassis
            mesh.AddBox(new Vector3(0f, 0.9f, 1.25f), new Vector3(1.5f, 0.3f, 0.9f), body);       // hood
            mesh.AddBox(new Vector3(0f, 1.05f, -1.55f), new Vector3(1.6f, 0.5f, 0.15f), body);    // gunner's rail
            foreach (float x in new[] { -0.75f, 0.75f })
            {
                mesh.AddBox(new Vector3(x, 1.15f, 0.9f), new Vector3(0.12f, 0.7f, 0.12f), dark);  // cage post
                mesh.AddBox(new Vector3(x, 1.45f, 0.35f), new Vector3(0.12f, 0.1f, 1.2f), dark);  // cage bar
                foreach (float z in new[] { -1.2f, 1.2f })
                {
                    mesh.AddCylinder(new Vector3(x * 1.27f, 0.45f, z), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.9f, 0.15f, 0.9f), dark);
                }
            }
            return CreateMeshPart("Visual", mesh, root).gameObject;
        }

        private static GameObject CreateBoostFlame(Transform visual)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/M_Interact.mat");
            var mesh = new PaletteMesh();
            foreach (float x in new[] { -0.45f, 0.45f })
            {
                mesh.AddBox(new Vector3(x, 0.6f, -2.1f), new Vector3(0.25f, 0.25f, 0.8f), material);
            }
            GameObject flame = CreateMeshPart("BoostFlame", mesh, visual).gameObject;
            flame.SetActive(false);
            return flame;
        }

        // The gun circles around the gunner, high enough to look over the driver's head.
        private static void AddMountedGun(GameObject root, Transform visual, VehicleSettings settings, WeaponSettings gunSettings)
        {
            Material dark = LoadDarkMaterial();
            var mesh = new PaletteMesh();
            mesh.AddBox(new Vector3(GunSideOffset, 0f, 0.8f), new Vector3(0.22f, 0.24f, 0.6f), dark);                            // receiver
            mesh.AddBox(new Vector3(GunSideOffset + 0.22f, -0.04f, 0.75f), new Vector3(0.2f, 0.26f, 0.32f), LoadBodyMaterial()); // ammo box
            Transform pivot = CreateMeshPart("GunPivot", mesh, visual);
            pivot.localPosition = settings.gunnerSeat + Vector3.up * GunHeightAboveSeat;

            // Kicks back and glows by itself, so it can't be part of the gun's mesh.
            Transform barrel = AddCube("Barrel", new Vector3(GunSideOffset, 0.03f, 1.4f), new Vector3(0.1f, 0.1f, 0.7f), dark, pivot);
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

        private static Transform CreateMeshPart(string name, PaletteMesh mesh, Transform parent)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh.Save($"{MeshesDir}/Buggy_{name}.asset");
            part.GetComponent<MeshRenderer>().sharedMaterial = PaletteMesh.LoadMaterial();
            return part.transform;
        }

        private static Transform AddCube(string name, Vector3 center, Vector3 scale, Material material, Transform parent)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = center;
            part.transform.localScale = scale;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part.transform;
        }

        private static Material LoadDarkMaterial() => AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/M_Ground.mat");

        private static Material LoadBodyMaterial()
        {
            string path = $"{MaterialsDir}/M_Buggy.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(LoadDarkMaterial());
            material.SetColor("_BaseColor", BodyColor);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void AddMissing(string prefabPath, params System.Type[] components)
        {
            GameObject prefab = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                foreach (System.Type component in components)
                {
                    if (prefab.GetComponent(component) == null) prefab.AddComponent(component);
                }
                // Always save: Unity adds components that another script requires while loading, but not to the file.
                PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }
    }
}
#endif
