#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEditor;
using FlagBandits.Economy;
using FlagBandits.UI;
using Object = UnityEngine.Object;

namespace FlagBandits.Editor
{
    /// <summary>
    /// Creates the test items of build step 3 and prepares the player, bot and player card prefabs for them.
    /// Safe to run again: it only adds what is missing and never overwrites art or values.
    /// </summary>
    public static class CosmeticsSetup
    {
        private const string SettingsFolder = "Assets/_Project/Settings";
        private const string ItemFolder = SettingsFolder + "/Cosmetics";
        private const string MaterialFolder = "Assets/_Project/Materials/Cosmetics";
        private const string PrefabFolder = "Assets/_Project/Prefabs/Cosmetics";
        private const string IconFolder = "Assets/_Project/Sprites/UI/Cosmetics";
        private const string CatalogPath = SettingsFolder + "/CosmeticCatalog.asset";
        private const string LocatorPath = "Assets/_Project/Resources/EconomyLocator.asset";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        private const string BotPrefabPath = "Assets/_Project/Prefabs/Bot.prefab";
        private const string CardPrefabPath = "Assets/_Project/Prefabs/UI/PlayerCard.prefab";

        private const string HatMountName = "HatMount";
        private const float CardBadgeSize = 44f;

        private const int PaletteColumns = 4;
        private const int SwatchPixels = 16;

        // Steel, dark steel, straw, dark straw, wood. HatShapes refers to them by position.
        private static readonly Color32[] Palette =
        {
            new Color32(0x8F, 0x97, 0x9C, 0xFF),
            new Color32(0x5A, 0x61, 0x66, 0xFF),
            new Color32(0xE8, 0xC4, 0x5A, 0xFF),
            new Color32(0xC2, 0x9A, 0x3A, 0xFF),
            new Color32(0x7A, 0x56, 0x2E, 0xFF)
        };

        [MenuItem("Flag Bandits/Setup Cosmetics")]
        public static void SetupCosmetics()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[CosmeticsSetup] Stop Play mode first.");
                return;
            }

            foreach (string folder in new[] { ItemFolder, MaterialFolder, PrefabFolder, IconFolder }) Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();

            CosmeticCatalog catalog = EnsureAsset<CosmeticCatalog>(CatalogPath, null);
            CreateTestItems(catalog);
            LinkCatalog(catalog);

            PatchCharacter(PlayerPrefabPath);
            PatchCharacter(BotPrefabPath);
            PatchPlayerCard();

            AssetDatabase.SaveAssets();
            Debug.Log("[CosmeticsSetup] Test items, catalog, Player, Bot and PlayerCard are ready.");
            CosmeticsChecker.CheckCosmetics();
        }

        // ------------------------------------------------------------------
        // Items. The numbers follow the order of the lists in SHOP_ECONOMY.md section 4.3:
        // 1-12 coin items, 13-17 money items, 18-20 Supporter Pack, 21 Rookie badge.
        // ------------------------------------------------------------------

        private static void CreateTestItems(CosmeticCatalog catalog)
        {
            Material hatMaterial = EnsureMaterial("M_Hats", "Universal Render Pipeline/Simple Lit",
                EnsureTexture(MaterialFolder + "/T_HatPalette.png", PaletteColumns * SwatchPixels, PaintPalette, FilterMode.Point));
            Material sandstorm = EnsureMaterial("M_Wrap_Sandstorm", "Universal Render Pipeline/Simple Lit",
                EnsureTexture(MaterialFolder + "/T_Wrap_Sandstorm.png", 64, PaintSandstorm, FilterMode.Bilinear));

            AddItem(catalog, "hat_pot", 1, CosmeticSlot.Hat, "Cooking Pot", CosmeticRarity.Common,
                item => item.prefab = EnsureHat("Hat_Pot", HatShapes.CookingPot, hatMaterial));
            AddItem(catalog, "hat_straw", 2, CosmeticSlot.Hat, "Straw Hat", CosmeticRarity.Common,
                item => item.prefab = EnsureHat("Hat_Straw", HatShapes.StrawHat, hatMaterial));
            AddItem(catalog, "wrap_sandstorm", 4, CosmeticSlot.Wrap, "Sandstorm", CosmeticRarity.Common,
                item => item.material = sandstorm);
            AddItem(catalog, "badge_paw", 5, CosmeticSlot.Badge, "Raccoon Paw", CosmeticRarity.Common,
                item => item.icon = EnsureIcon("Badge_Paw", PaintPaw));
            AddItem(catalog, "fx_coins", 9, CosmeticSlot.CaptureEffect, "Coin Shower", CosmeticRarity.Rare,
                item => item.prefab = EnsureCoinShower(catalog));
            EditorUtility.SetDirty(catalog);
        }

        private static void AddItem(CosmeticCatalog catalog, string id, int networkId, CosmeticSlot slot, string displayName, CosmeticRarity rarity, Action<CosmeticItem> addLook)
        {
            CosmeticItem item = EnsureAsset<CosmeticItem>($"{ItemFolder}/{id}.asset", created =>
            {
                created.id = id;
                created.networkId = networkId;
                created.slot = slot;
                created.displayName = displayName;
                created.rarity = rarity;
                created.priceType = CosmeticPriceType.Coins;
            });

            // Only fills in a missing look, so real art is never replaced.
            if (item.prefab == null && item.material == null && item.icon == null)
            {
                addLook(item);
                EditorUtility.SetDirty(item);
            }
            if (!catalog.items.Contains(item)) catalog.items = catalog.items.Append(item).ToArray();
        }

        private static void LinkCatalog(CosmeticCatalog catalog)
        {
            var locator = AssetDatabase.LoadAssetAtPath<EconomyLocator>(LocatorPath);
            if (locator == null) Debug.LogError($"[CosmeticsSetup] {LocatorPath} is missing.");
            else UISetup.WireFields(locator, ("catalog", catalog));
        }

        // ------------------------------------------------------------------
        // Prefabs
        // ------------------------------------------------------------------

        private static void PatchCharacter(string path)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Transform mount = root.transform.Find(HatMountName);
                if (mount == null)
                {
                    var body = root.GetComponent<CharacterController>();
                    mount = new GameObject(HatMountName).transform;
                    mount.SetParent(root.transform, false);
                    mount.localPosition = body.center + Vector3.up * (body.height * 0.5f);
                    mount.gameObject.layer = root.layer;
                }

                if (!root.TryGetComponent(out PlayerCosmetics cosmetics)) cosmetics = root.AddComponent<PlayerCosmetics>();
                UISetup.WireFields(cosmetics, ("hatMount", mount));
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void PatchPlayerCard()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(CardPrefabPath);
            try
            {
                if (root.transform.Find("Badge") != null) return;

                // UIPlayerCard moves it behind the name.
                var left = new Vector2(0f, 0.5f);
                RectTransform rect = UISetup.CreateRect("Badge", root.transform, left, left, Vector2.zero, Vector2.one * CardBadgeSize);
                var image = rect.gameObject.AddComponent<Image>();
                image.raycastTarget = false;
                image.preserveAspect = true;
                rect.gameObject.SetActive(false);
                UISetup.WireFields(root.GetComponent<UIPlayerCard>(), ("badgeIcon", image));
                PrefabUtility.SaveAsPrefabAsset(root, CardPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static GameObject EnsureHat(string name, HatShapes.Piece[] outline, Material material)
        {
            string path = $"{PrefabFolder}/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            string meshPath = $"{PrefabFolder}/{name}_Mesh.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                HatShapes.Build(outline, PaletteColumns, out Vector3[] vertices, out Vector3[] normals, out Vector2[] uvs, out int[] triangles);
                mesh = new Mesh { name = name, vertices = vertices, normals = normals, uv = uvs, triangles = triangles };
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, meshPath);
            }

            return SaveNewPrefab(name, path, go =>
            {
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            });
        }

        private static GameObject EnsureCoinShower(CosmeticCatalog catalog)
        {
            string path = $"{PrefabFolder}/Fx_CoinShower.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            Material material = EnsureMaterial("M_Fx_Coin", "Universal Render Pipeline/Particles/Unlit",
                EnsureTexture(MaterialFolder + "/T_Fx_Coin.png", 64, PaintCoin, FilterMode.Bilinear));
            // Cut out instead of see-through: cheaper on phones, and coins have hard edges.
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", 0.5f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(material);

            return SaveNewPrefab("Fx_CoinShower", path, go =>
            {
                var particles = go.AddComponent<ParticleSystem>();
                ParticleSystem.MainModule main = particles.main;
                main.playOnAwake = false;
                main.loop = false;
                main.duration = 0.1f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, catalog.maxEffectSeconds - 0.1f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 7f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.3f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, 2f * Mathf.PI);
                main.gravityModifier = 1.1f;
                main.maxParticles = catalog.maxEffectPieces;
                main.simulationSpace = ParticleSystemSimulationSpace.World;

                ParticleSystem.EmissionModule emission = particles.emission;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)catalog.maxEffectPieces) });

                ParticleSystem.ShapeModule shape = particles.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 28f;
                shape.radius = 0.25f;
                go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f); // the cone points up

                var renderer = go.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            });
        }

        private static GameObject SaveNewPrefab(string name, string path, Action<GameObject> build)
        {
            var go = new GameObject(name);
            try
            {
                build(go);
                return PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        // ------------------------------------------------------------------
        // Materials and textures
        // ------------------------------------------------------------------

        private static T EnsureAsset<T>(string path, Action<T> fill) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            fill?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static Material EnsureMaterial(string name, string shaderName, Texture2D texture)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException($"Shader not found: {shaderName}");
            material = new Material(shader);
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Texture2D EnsureTexture(string path, int size, Func<int, int, int, Color32> paint, FilterMode filter)
        {
            if (!File.Exists(path))
            {
                WritePng(path, size, paint);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.filterMode = filter;
                importer.mipmapEnabled = filter != FilterMode.Point; // smaller versions would mix the palette colours
                importer.textureCompression = filter == FilterMode.Point
                    ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Sprite EnsureIcon(string name, Func<int, int, int, Color32> paint)
        {
            string path = $"{IconFolder}/{name}.png";
            if (!File.Exists(path))
            {
                WritePng(path, 128, paint);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void WritePng(string path, int size, Func<int, int, int, Color32> paint)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++) texture.SetPixel(x, y, paint(x, y, size));
            }
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        private static Color32 PaintPalette(int x, int y, int size)
        {
            int index = x / SwatchPixels + y / SwatchPixels * PaletteColumns;
            return index < Palette.Length ? Palette[index] : new Color32(0xFF, 0xFF, 0xFF, 0xFF);
        }

        // Wavy dunes. The waves fit the texture size, so the pattern repeats without a seam.
        private static Color32 PaintSandstorm(int x, int y, int size)
        {
            float turn = 2f * Mathf.PI / size;
            float wave = Mathf.Sin((y * 4f + Mathf.Sin(x * turn) * 10f) * turn);
            return wave > 0.35f ? new Color32(0xB8, 0x86, 0x3E, 0xFF) : new Color32(0xE2, 0xB8, 0x6C, 0xFF);
        }

        private static Color32 PaintCoin(int x, int y, int size)
        {
            float distance = Distance(x, y, size * 0.5f, size * 0.5f) / (size * 0.5f);
            byte alpha = (byte)(distance < 0.94f ? 255 : 0);
            bool rim = distance > 0.72f;
            return rim ? new Color32(0xC9, 0x8A, 0x12, alpha) : new Color32(0xFF, 0xC9, 0x3C, alpha);
        }

        // One big pad and four toes.
        private static Color32 PaintPaw(int x, int y, int size)
        {
            float u = x / (float)size;
            float v = y / (float)size;
            float edge = Mathf.Max(
                0.27f - Distance(u, v * 1.15f, 0.5f, 0.38f),
                Mathf.Max(
                    Mathf.Max(0.105f - Distance(u, v, 0.17f, 0.56f), 0.115f - Distance(u, v, 0.38f, 0.78f)),
                    Mathf.Max(0.115f - Distance(u, v, 0.62f, 0.78f), 0.105f - Distance(u, v, 0.83f, 0.56f))));
            byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(edge * size + 0.5f) * 255f);
            return new Color32(0xFF, 0xC9, 0x3C, alpha);
        }

        private static float Distance(float x, float y, float centerX, float centerY)
        {
            return new Vector2(x - centerX, y - centerY).magnitude;
        }
    }
}
#endif
