#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Fusion;
using FlagBandits.Combat;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.Editor
{
    public static class WeaponSetup
    {
        private const string SettingsDir = "Assets/_Project/Settings";
        private const string MaterialsDir = "Assets/_Project/Materials";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        private const string GrenadePrefabPath = "Assets/_Project/Prefabs/Grenade.prefab";
        private const string PickupPrefabPath = "Assets/_Project/Prefabs/WeaponPickup.prefab";
        private const string DoorPrefabPath = "Assets/_Project/Prefabs/LockableDoor.prefab";
        private const string TargetDummyPrefabPath = "Assets/_Project/Prefabs/TargetDummy.prefab";
        private const string RuinedTownScenePath = "Assets/_Project/Scenes/Map_RuinedTown.unity";

        [MenuItem("Flag Bandits/Setup Weapons (Phase 5)")]
        public static void SetupWeapons()
        {
            var pistol = EnsureWeaponAsset(
                $"{SettingsDir}/WeaponSettings_Pistol.asset",
                WeaponType.Pistol,
                "Basic Pistol",
                isAutomatic: true,
                damage: 20f,
                fireRate: 5f,
                maxRange: 60f,
                pellets: 1,
                spread: 0.5f,
                meleeRadius: 0.5f,
                impactForce: 150f,
                infiniteAmmo: true,
                startingAmmo: 0,
                maxAmmo: 0,
                tracerDuration: 0.05f,
                tracerColor: new Color(1f, 0.95f, 0.3f, 1f),
                tracerWidth: 0.12f
            );

            var rifle = EnsureWeaponAsset(
                $"{SettingsDir}/WeaponSettings_Rifle.asset",
                WeaponType.Rifle,
                "Assault Rifle",
                isAutomatic: true,
                damage: 16f,
                fireRate: 9f,
                maxRange: 75f,
                pellets: 1,
                spread: 1.5f,
                meleeRadius: 0.5f,
                impactForce: 180f,
                infiniteAmmo: false,
                startingAmmo: 30,
                maxAmmo: 60,
                tracerDuration: 0.05f,
                tracerColor: new Color(1f, 0.72f, 0.2f, 1f),
                tracerWidth: 0.10f
            );

            var shotgun = EnsureWeaponAsset(
                $"{SettingsDir}/WeaponSettings_Shotgun.asset",
                WeaponType.Shotgun,
                "Combat Shotgun",
                isAutomatic: false,
                damage: 12f,
                fireRate: 1.25f,
                maxRange: 22f,
                pellets: 8,
                spread: 7.5f,
                meleeRadius: 0.5f,
                impactForce: 300f,
                infiniteAmmo: false,
                startingAmmo: 8,
                maxAmmo: 16,
                tracerDuration: 0.06f,
                tracerColor: new Color(1f, 0.45f, 0.15f, 1f),
                tracerWidth: 0.08f
            );

            var melee = EnsureWeaponAsset(
                $"{SettingsDir}/WeaponSettings_Melee.asset",
                WeaponType.Melee,
                "Combat Knife",
                isAutomatic: false,
                damage: 50f,
                fireRate: 1.8f,
                maxRange: 2.8f,
                pellets: 1,
                spread: 0f,
                meleeRadius: 0.65f,
                impactForce: 250f,
                infiniteAmmo: true,
                startingAmmo: 0,
                maxAmmo: 0,
                tracerDuration: 0.05f,
                tracerColor: Color.white,
                tracerWidth: 0.1f
            );

            var grenadeSettings = EnsureGrenadeSettingsAsset($"{SettingsDir}/GrenadeSettings.asset");
            GameObject grenadePrefab = CreateOrUpdateGrenadePrefab(grenadeSettings);
            var pickupSettings = EnsurePickupSettingsAsset($"{SettingsDir}/PickupSettings.asset");
            CreateOrUpdatePickupPrefab(pickupSettings, rifle, shotgun, grenadeSettings);

            var doorSettings = EnsureDoorSettingsAsset($"{SettingsDir}/DoorSettings.asset");
            CreateOrUpdateDoorPrefab(doorSettings);

            ConfigurePlayerPrefab(pistol, rifle, shotgun, melee, grenadeSettings, grenadePrefab);

            Fusion.Editor.NetworkProjectConfigImporter.RebuildPrefabHash();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[WeaponSetup] Configured Pistol, Rifle, Shotgun, Melee, Grenade, Pickup, and LockableDoor assets/prefabs and updated Player.prefab.");
        }

        [MenuItem("Flag Bandits/Setup Doors (Phase 5.4)")]
        public static void SetupDoors()
        {
            var doorSettings = EnsureDoorSettingsAsset($"{SettingsDir}/DoorSettings.asset");
            CreateOrUpdateDoorPrefab(doorSettings);
            Fusion.Editor.NetworkProjectConfigImporter.RebuildPrefabHash();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[WeaponSetup] Configured DoorSettings.asset and LockableDoor.prefab.");
        }

        [MenuItem("Flag Bandits/Place Test Dummies (Dev)")]
        public static void PlaceTestDummiesInCurrentOrRuinedTownScene()
        {
            GameObject dummyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TargetDummyPrefabPath);
            if (dummyPrefab == null)
            {
                Debug.LogError($"[WeaponSetup] TargetDummy prefab not found at {TargetDummyPrefabPath}");
                return;
            }

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != RuinedTownScenePath && AssetDatabase.LoadAssetAtPath<SceneAsset>(RuinedTownScenePath) != null)
            {
                scene = EditorSceneManager.OpenScene(RuinedTownScenePath, OpenSceneMode.Single);
            }

            GameObject existingGroup = GameObject.Find("DevTestDummies");
            if (existingGroup != null)
            {
                Object.DestroyImmediate(existingGroup);
            }

            GameObject group = new GameObject("DevTestDummies");
            SpawnDummy(dummyPrefab, group.transform, "TargetDummy_Courtyard", new Vector3(-31.5f, 1.0f, 4.5f));
            SpawnDummy(dummyPrefab, group.transform, "TargetDummy_Street", new Vector3(-24.0f, 1.0f, 0.0f));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[WeaponSetup] Placed 2 dev TargetDummies in {scene.path} under 'DevTestDummies'.");
        }

        private static void SpawnDummy(GameObject prefab, Transform parent, string name, Vector3 pos)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = name;
            instance.transform.SetParent(parent, false);
            instance.transform.position = pos;
        }

        private static PickupSettings EnsurePickupSettingsAsset(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<PickupSettings>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<PickupSettings>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.respawnSeconds = 20f;
            asset.pickupRadius = 1.35f;
            asset.maxInteractionHeightDiff = 2.2f;
            asset.serverRangeTolerance = 1.8f;
            asset.hoverHeight = 1.0f;
            asset.bobAmplitude = 0.14f;
            asset.bobSpeed = 2.6f;
            asset.rotateSpeed = 75f;
            asset.rifleColor = new Color(0.20f, 0.72f, 1.00f);
            asset.shotgunColor = new Color(1.00f, 0.55f, 0.15f);
            asset.grenadesColor = new Color(0.45f, 0.85f, 0.30f);
            asset.cooldownColor = new Color(0.32f, 0.34f, 0.38f);

            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static GameObject CreateOrUpdatePickupPrefab(
            PickupSettings pickupSettings,
            WeaponSettings rifle,
            WeaponSettings shotgun,
            GrenadeSettings grenadeSettings)
        {
            GameObject root = new GameObject("WeaponPickup");
            try
            {
                var netObj = root.AddComponent<NetworkObject>();
                var flags = netObj.Flags | NetworkObjectFlags.MasterClientObject;
                flags &= ~NetworkObjectFlags.AllowStateAuthorityOverride;
                flags &= ~NetworkObjectFlags.DestroyWhenStateAuthorityLeaves;
                netObj.Flags = flags;

                var pickup = root.AddComponent<NetworkPickup>();
                pickup.SetSettings(pickupSettings, rifle, shotgun, grenadeSettings);

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PickupPrefabPath);
                AssetDatabase.SetLabels(saved, new[] { Fusion.Editor.NetworkProjectConfigImporter.FusionPrefabTag });
                EditorUtility.SetDirty(saved);
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static DoorSettings EnsureDoorSettingsAsset(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<DoorSettings>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<DoorSettings>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.lockDurationSeconds = 5f;
            asset.cooldownSeconds = 10f;
            asset.interactHalfExtents = new Vector3(1.5f, 1.8f, 1.8f);
            asset.serverRangeTolerance = 0.75f;
            asset.panelHeight = 2.6f;
            asset.openShutterScaleY = 0.15f;
            asset.slideSpeed = 10f;
            asset.openColor = new Color(0.25f, 0.75f, 0.85f, 1f);
            asset.lockedColor = new Color(0.92f, 0.24f, 0.20f, 1f);
            asset.cooldownColor = new Color(0.45f, 0.48f, 0.52f, 1f);

            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static GameObject CreateOrUpdateDoorPrefab(DoorSettings doorSettings)
        {
            GameObject root = new GameObject("LockableDoor");
            try
            {
                var netObj = root.AddComponent<NetworkObject>();
                var flags = netObj.Flags | NetworkObjectFlags.MasterClientObject;
                flags &= ~NetworkObjectFlags.AllowStateAuthorityOverride;
                flags &= ~NetworkObjectFlags.DestroyWhenStateAuthorityLeaves;
                netObj.Flags = flags;

                var door = root.AddComponent<NetworkDoor>();
                door.SetSettings(doorSettings);

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, DoorPrefabPath);
                AssetDatabase.SetLabels(saved, new[] { Fusion.Editor.NetworkProjectConfigImporter.FusionPrefabTag });
                EditorUtility.SetDirty(saved);
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GrenadeSettings EnsureGrenadeSettingsAsset(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GrenadeSettings>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<GrenadeSettings>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.startingGrenades = 0;
            asset.pickupGrantCount = 2;
            asset.maxGrenades = 4;
            asset.throwSpeed = 18f;
            asset.upwardThrowBoost = 4.5f;
            asset.fuseSeconds = 2.2f;
            asset.throwCooldown = 0.8f;
            asset.bounciness = 0.45f;
            asset.explosionRadius = 4.5f;
            asset.maxDamage = 85f;
            asset.minDamage = 20f;
            asset.selfDamageMultiplier = 0.5f;
            asset.explosionImpulse = 450f;
            asset.damageLayers = ~0;

            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static GameObject CreateOrUpdateGrenadePrefab(GrenadeSettings grenadeSettings)
        {
            string matPath = $"{MaterialsDir}/GrenadeMat.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit")
                    ?? Shader.Find("Universal Render Pipeline/Lit")
                    ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            Color olive = new Color(0.22f, 0.42f, 0.18f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", olive);
            else mat.color = olive;
            EditorUtility.SetDirty(mat);

            string physMatPath = $"{SettingsDir}/GrenadeBounce.physicMaterial";
            PhysicsMaterial physMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(physMatPath);
            if (physMat == null)
            {
                physMat = new PhysicsMaterial("GrenadeBounce");
                AssetDatabase.CreateAsset(physMat, physMatPath);
            }
            physMat.bounciness = grenadeSettings.bounciness;
            physMat.dynamicFriction = 0.4f;
            physMat.staticFriction = 0.4f;
            physMat.bounceCombine = PhysicsMaterialCombine.Maximum;
            EditorUtility.SetDirty(physMat);

            GameObject root = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            root.name = "Grenade";
            try
            {
                root.transform.localScale = Vector3.one * 0.28f;
                var rend = root.GetComponent<Renderer>();
                if (rend != null) rend.sharedMaterial = mat;

                var sphere = root.GetComponent<SphereCollider>();
                sphere.sharedMaterial = physMat;
                sphere.radius = 0.55f;

                var rb = root.AddComponent<Rigidbody>();
                rb.mass = 0.5f;
                rb.linearDamping = 0.3f;
                rb.angularDamping = 0.4f;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

                var netObj = root.AddComponent<NetworkObject>();
                var flags = netObj.Flags;
                flags &= ~NetworkObjectFlags.AllowStateAuthorityOverride;
                flags |= NetworkObjectFlags.DestroyWhenStateAuthorityLeaves;
                netObj.Flags = flags;

                root.AddComponent<NetworkTransform>();
                var ng = root.AddComponent<NetworkGrenade>();
                ng.SetSettings(grenadeSettings);

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, GrenadePrefabPath);
                AssetDatabase.SetLabels(saved, new[] { Fusion.Editor.NetworkProjectConfigImporter.FusionPrefabTag });
                EditorUtility.SetDirty(saved);
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static WeaponSettings EnsureWeaponAsset(
            string path,
            WeaponType weaponType,
            string weaponName,
            bool isAutomatic,
            float damage,
            float fireRate,
            float maxRange,
            int pellets,
            float spread,
            float meleeRadius,
            float impactForce,
            bool infiniteAmmo,
            int startingAmmo,
            int maxAmmo,
            float tracerDuration,
            Color tracerColor,
            float tracerWidth)
        {
            var asset = AssetDatabase.LoadAssetAtPath<WeaponSettings>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<WeaponSettings>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.weaponType = weaponType;
            asset.weaponName = weaponName;
            asset.isAutomatic = isAutomatic;
            asset.damage = damage;
            asset.fireRate = fireRate;
            asset.maxRange = maxRange;
            asset.pelletsPerShot = pellets;
            asset.spreadAngleDegrees = spread;
            asset.meleeSweepRadius = meleeRadius;
            asset.impactForce = impactForce;
            asset.infiniteAmmo = infiniteAmmo;
            asset.startingAmmo = startingAmmo;
            asset.maxAmmo = maxAmmo;
            asset.tracerDuration = tracerDuration;
            asset.tracerColor = tracerColor;
            asset.tracerWidth = tracerWidth;
            asset.hitLayers = ~0;

            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void ConfigurePlayerPrefab(
            WeaponSettings pistol,
            WeaponSettings rifle,
            WeaponSettings shotgun,
            WeaponSettings melee,
            GrenadeSettings grenadeSettings,
            GameObject grenadePrefab)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[WeaponSetup] Player prefab not found at {PlayerPrefabPath}");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                if (root.GetComponent<WeaponVisuals>() == null)
                {
                    root.AddComponent<WeaponVisuals>();
                }

                var loadout = root.GetComponent<WeaponLoadout>() ?? root.AddComponent<WeaponLoadout>();
                loadout.SetWeaponReferences(pistol, rifle, shotgun, melee, grenadeSettings, grenadePrefab);

                var loadoutSo = new SerializedObject(loadout);
                loadoutSo.FindProperty("pistolSettings").objectReferenceValue = pistol;
                loadoutSo.FindProperty("rifleSettings").objectReferenceValue = rifle;
                loadoutSo.FindProperty("shotgunSettings").objectReferenceValue = shotgun;
                loadoutSo.FindProperty("meleeSettings").objectReferenceValue = melee;
                loadoutSo.FindProperty("grenadeSettings").objectReferenceValue = grenadeSettings;
                loadoutSo.FindProperty("grenadePrefab").objectReferenceValue = grenadePrefab;
                loadoutSo.ApplyModifiedPropertiesWithoutUndo();

                var netShooter = root.GetComponent<NetworkShooter>();
                if (netShooter != null)
                {
                    var nsSo = new SerializedObject(netShooter);
                    nsSo.FindProperty("pistolSettings").objectReferenceValue = pistol;
                    nsSo.FindProperty("rifleSettings").objectReferenceValue = rifle;
                    nsSo.FindProperty("shotgunSettings").objectReferenceValue = shotgun;
                    nsSo.ApplyModifiedPropertiesWithoutUndo();
                }

                var playerShooter = root.GetComponent<PlayerShooter>();
                if (playerShooter != null && playerShooter.CurrentWeapon == null)
                {
                    playerShooter.SetWeaponSettings(pistol);
                    EditorUtility.SetDirty(playerShooter);
                }

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
#endif
