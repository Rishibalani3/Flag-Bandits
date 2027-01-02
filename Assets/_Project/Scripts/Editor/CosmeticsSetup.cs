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
    /// Creates every item of SHOP_ECONOMY.md section 4.3 with PLACEHOLDER art and prepares the player, bot
    /// and player card prefabs for them. Safe to run again: it only adds what is missing and never overwrites
    /// art or values.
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

        private const int IconPixels = 256;

        // HatShapes refers to these by position. Never move one: saved hat meshes point at them.
        // None of the coloured ones is near a team colour (blue or red).
        private static readonly Color32[] Palette =
        {
            new Color32(0x8F, 0x97, 0x9C, 0xFF), // 0 steel
            new Color32(0x5A, 0x61, 0x66, 0xFF), // 1 dark steel
            new Color32(0xE8, 0xC4, 0x5A, 0xFF), // 2 straw
            new Color32(0xC2, 0x9A, 0x3A, 0xFF), // 3 dark straw
            new Color32(0x7A, 0x56, 0x2E, 0xFF), // 4 wood
            new Color32(0xE8, 0xE4, 0xD8, 0xFF), // 5 white
            new Color32(0x3A, 0x3A, 0x40, 0xFF), // 6 charcoal
            new Color32(0xF5, 0xC0, 0x30, 0xFF), // 7 gold
            new Color32(0xC0, 0x8A, 0x18, 0xFF), // 8 dark gold
            new Color32(0x8E, 0x4F, 0xBF, 0xFF), // 9 purple
            new Color32(0x4C, 0x9A, 0x4C, 0xFF), // 10 green
            new Color32(0x8A, 0x5A, 0x2B, 0xFF), // 11 leather
            new Color32(0xF2, 0x99, 0x2E, 0xFF), // 12 orange
            new Color32(0x2F, 0x6B, 0x3A, 0xFF), // 13 dark green
            new Color32(0xFF, 0xD2, 0x3F, 0xFF)  // 14 yellow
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
            CreateItems(catalog);
            LinkCatalog(catalog);

            PatchCharacter(PlayerPrefabPath);
            PatchCharacter(BotPrefabPath);
            PatchPlayerCard();

            AssetDatabase.SaveAssets();
            Debug.Log($"[CosmeticsSetup] {catalog.items.Length} items, catalog, Player, Bot and PlayerCard are ready.");
            CosmeticsChecker.CheckCosmetics();
        }

        // ------------------------------------------------------------------
        // Items. The numbers follow the order of the lists in SHOP_ECONOMY.md section 4.3 and never change:
        // 1-12 coin items, 13-17 money items, 18-20 Supporter Pack, 21 Rookie badge. 22 is kept for sign-in.
        // ------------------------------------------------------------------

        private static void CreateItems(CosmeticCatalog catalog)
        {
            var items = new ItemBuilder(catalog,
                EnsureMaterial("M_Hats", "Universal Render Pipeline/Simple Lit", EnsurePalette()));
            const CosmeticRarity common = CosmeticRarity.Common, rare = CosmeticRarity.Rare, epic = CosmeticRarity.Epic;
            const CosmeticPriceType coins = CosmeticPriceType.Coins, money = CosmeticPriceType.Money, free = CosmeticPriceType.Free;

            items.Hat("hat_pot", 1, "Cooking Pot", common, coins, "Dinner is on your head.", "Hat_Pot", HatShapes.CookingPot);
            items.Hat("hat_straw", 2, "Straw Hat", common, coins, "For long, sunny escapes.", "Hat_Straw", HatShapes.StrawHat);
            items.Hat("hat_paper_crown", 3, "Paper Crown", common, coins, "Royalty on a budget.", "Hat_PaperCrown", HatShapes.PaperCrown);
            items.Wrap("wrap_sandstorm", 4, "Sandstorm", common, coins, "Dusty, but it still shoots.", "Sandstorm", CosmeticArt.Sandstorm);
            items.Badge("badge_paw", 5, "Raccoon Paw", common, coins, "Small paws, big plans.", "Badge_Paw", CosmeticArt.Paw);
            items.Hat("hat_raccoon", 6, "Raccoon Mask", rare, coins, "Nobody saw your face. Probably.", "Hat_Raccoon", HatShapes.RaccoonMask);
            items.Hat("hat_miner", 7, "Miner Helmet", rare, coins, "Lights the way out.", "Hat_Miner", HatShapes.MinerHelmet);
            items.Wrap("wrap_candy", 8, "Candy Stripes", rare, coins, "Sweet, until you pull the trigger.", "Candy", CosmeticArt.CandyStripes);
            items.Effect("fx_coins", 9, "Coin Shower", rare, coins, "Make it rain.", () => EnsureCoinShower(catalog), CosmeticArt.CoinShowerIcon);
            items.Hat("hat_fox_gold", 10, "Golden Fox Mask", epic, coins, "Finders keepers.", "Hat_FoxGold", HatShapes.GoldenFoxMask);
            items.Wrap("wrap_lava", 11, "Lava Crack", epic, coins, "Handle with care.", "Lava", CosmeticArt.LavaCrack);
            items.Effect("fx_firework", 12, "Firework", epic, coins, "Let everyone know.", () => EnsureFirework(catalog), CosmeticArt.FireworkIcon);

            items.Hat("hat_outlaw", 13, "Outlaw Hat", common, money, "This town has room for one.", "Hat_Outlaw", HatShapes.OutlawHat);
            items.Hat("hat_tricorn", 14, "Pirate Tricorn", common, money, "Their flag is your treasure.", "Hat_Tricorn", HatShapes.PirateTricorn);
            items.Hat("hat_dragon", 15, "Dragon Horns", common, money, "Hot head, cool moves.", "Hat_Dragon", HatShapes.DragonHorns);
            items.Wrap("wrap_neon", 16, "Neon Grid", common, money, "Straight out of the arcade.", "Neon", CosmeticArt.NeonGrid);
            items.Wrap("wrap_royal", 17, "Royal Gold", common, money, "Fit for a bandit king.", "Royal", CosmeticArt.RoyalGold);

            items.Hat("hat_king", 18, "Bandit King Crown", common, money, "Long live the Bandit King.", "Hat_King", HatShapes.BanditKingCrown);
            items.Effect("fx_crown", 19, "Crown Burst", common, money, "A coronation every capture.", () => EnsureCrownBurst(catalog), CosmeticArt.CrownBurstIcon);
            items.Badge("badge_supporter", 20, "Supporter", common, money, "Thank you for backing the game.", "Badge_Supporter", CosmeticArt.Supporter);

            items.Badge("badge_rookie", 21, "Rookie Bandit", common, free, "Everyone starts somewhere.", "Badge_Rookie", CosmeticArt.Rookie);

            catalog.items = catalog.items.Where(item => item != null).OrderBy(item => item.networkId).ToArray();
            EditorUtility.SetDirty(catalog);
        }

        /// <summary>Adds one item per call. A look or a text that is already there is left alone.</summary>
        private class ItemBuilder
        {
            private readonly CosmeticCatalog catalog;
            private readonly Material hatMaterial;

            public ItemBuilder(CosmeticCatalog catalog, Material hatMaterial)
            {
                this.catalog = catalog;
                this.hatMaterial = hatMaterial;
            }

            public void Hat(string id, int number, string name, CosmeticRarity rarity, CosmeticPriceType price, string description,
                string prefabName, Action<HatShapes.Shape> shape)
            {
                CosmeticItem item = Add(id, number, CosmeticSlot.Hat, name, rarity, price, description,
                    i => i.prefab != null, i => i.prefab = EnsureHat(prefabName, shape, hatMaterial));
                if (item.icon != null) return;

                Texture2D palette = ReadPng(PalettePath);
                Mesh mesh = item.prefab.GetComponentInChildren<MeshFilter>(true).sharedMesh;
                item.icon = EnsureIcon("Icon_" + id, IconPixels, CosmeticArt.Mesh(mesh, palette, IconPixels));
                Object.DestroyImmediate(palette);
                EditorUtility.SetDirty(item);
            }

            public void Wrap(string id, int number, string name, CosmeticRarity rarity, CosmeticPriceType price, string description,
                string textureName, CosmeticArt.Painter pattern)
            {
                CosmeticItem item = Add(id, number, CosmeticSlot.Wrap, name, rarity, price, description,
                    i => i.material != null, i => i.material = EnsureMaterial("M_Wrap_" + textureName, "Universal Render Pipeline/Simple Lit",
                        EnsureTexture($"{MaterialFolder}/T_Wrap_{textureName}.png", 64, pattern, FilterMode.Bilinear)));
                SetIcon(item, CosmeticArt.Gun(pattern));
            }

            public void Effect(string id, int number, string name, CosmeticRarity rarity, CosmeticPriceType price, string description,
                Func<GameObject> prefab, CosmeticArt.Painter icon)
            {
                CosmeticItem item = Add(id, number, CosmeticSlot.CaptureEffect, name, rarity, price, description,
                    i => i.prefab != null, i => i.prefab = prefab());
                SetIcon(item, icon);
            }

            public void Badge(string id, int number, string name, CosmeticRarity rarity, CosmeticPriceType price, string description,
                string iconName, CosmeticArt.Painter icon)
            {
                Add(id, number, CosmeticSlot.Badge, name, rarity, price, description,
                    i => i.icon != null, i => i.icon = EnsureIcon(iconName, 128, icon));
            }

            private static void SetIcon(CosmeticItem item, CosmeticArt.Painter icon)
            {
                if (item.icon != null) return;
                item.icon = EnsureIcon("Icon_" + item.id, IconPixels, icon);
                EditorUtility.SetDirty(item);
            }

            private CosmeticItem Add(string id, int number, CosmeticSlot slot, string displayName, CosmeticRarity rarity,
                CosmeticPriceType price, string description, Func<CosmeticItem, bool> hasLook, Action<CosmeticItem> addLook)
            {
                CosmeticItem item = EnsureAsset<CosmeticItem>($"{ItemFolder}/{id}.asset", created =>
                {
                    created.id = id;
                    created.networkId = number;
                    created.slot = slot;
                    created.displayName = displayName;
                    created.rarity = rarity;
                    created.priceType = price;
                    // The Supporter Pack (numbers 18 to 20) is one store product.
                    if (price == CosmeticPriceType.Money) created.playProductId = number >= 18 ? "pack_supporter" : id;
                });

                if (!hasLook(item))
                {
                    addLook(item);
                    item.placeholderArt = true;
                    EditorUtility.SetDirty(item);
                }
                // The test items of build step 3 had generated art and no text yet.
                if (string.IsNullOrEmpty(item.description))
                {
                    item.description = description;
                    item.placeholderArt = true;
                    EditorUtility.SetDirty(item);
                }
                if (!catalog.items.Contains(item)) catalog.items = catalog.items.Append(item).ToArray();
                return item;
            }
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
                bool changed = false;
                Transform mount = root.transform.Find(HatMountName);
                if (mount == null)
                {
                    var body = root.GetComponent<CharacterController>();
                    mount = new GameObject(HatMountName).transform;
                    mount.SetParent(root.transform, false);
                    mount.localPosition = body.center + Vector3.up * (body.height * 0.5f);
                    mount.gameObject.layer = root.layer;
                    changed = true;
                }

                if (!root.TryGetComponent(out PlayerCosmetics cosmetics))
                {
                    cosmetics = root.AddComponent<PlayerCosmetics>();
                    changed = true;
                }
                if (new SerializedObject(cosmetics).FindProperty("hatMount").objectReferenceValue != mount)
                {
                    UISetup.WireFields(cosmetics, ("hatMount", mount));
                    changed = true;
                }
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, path); // untouched prefabs stay as they are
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

        private static GameObject EnsureHat(string name, Action<HatShapes.Shape> addShape, Material material)
        {
            string path = $"{PrefabFolder}/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            string meshPath = $"{PrefabFolder}/{name}_Mesh.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                var shape = new HatShapes.Shape(PaletteColumns);
                addShape(shape);
                mesh = shape.ToMesh(name);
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
            return EnsureBurst("Fx_CoinShower", "M_Fx_Coin", "T_Fx_Coin", CosmeticArt.Coin, catalog, particles =>
            {
                ParticleSystem.MainModule main = particles.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, catalog.maxEffectSeconds - 0.1f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 7f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.3f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, 2f * Mathf.PI);
                main.gravityModifier = 1.1f;
                ShapeUpward(particles, 28f);
            });
        }

        private static GameObject EnsureFirework(CosmeticCatalog catalog)
        {
            return EnsureBurst("Fx_Firework", "M_Fx_Spark", "T_Fx_Spark", CosmeticArt.Spark, catalog, particles =>
            {
                ParticleSystem.MainModule main = particles.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, catalog.maxEffectSeconds - 0.2f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.34f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color32(0x9B, 0x4F, 0xD0, 0xFF), new Color32(0x5F, 0xD1, 0x6A, 0xFF));
                main.gravityModifier = 0.35f;

                ParticleSystem.ShapeModule shape = particles.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.2f;
            });
        }

        private static GameObject EnsureCrownBurst(CosmeticCatalog catalog)
        {
            return EnsureBurst("Fx_CrownBurst", "M_Fx_Crown", "T_Fx_Crown", CosmeticArt.Crown, catalog, particles =>
            {
                ParticleSystem.MainModule main = particles.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, catalog.maxEffectSeconds - 0.1f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 5f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.45f);
                main.gravityModifier = 0.7f;
                ShapeUpward(particles, 40f);
            });
        }

        private static void ShapeUpward(ParticleSystem particles, float spread)
        {
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = spread;
            shape.radius = 0.25f;
            particles.transform.rotation = Quaternion.Euler(-90f, 0f, 0f); // the cone points up
        }

        // One burst of cut-out pictures that never loops.
        private static GameObject EnsureBurst(string name, string materialName, string textureName, CosmeticArt.Painter picture,
            CosmeticCatalog catalog, Action<ParticleSystem> style)
        {
            string path = $"{PrefabFolder}/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            Material material = EnsureMaterial(materialName, "Universal Render Pipeline/Particles/Unlit",
                EnsureTexture($"{MaterialFolder}/{textureName}.png", 64, picture, FilterMode.Bilinear));
            // Cut out instead of see-through: cheaper on phones, and the shapes have hard edges.
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", 0.5f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(material);

            return SaveNewPrefab(name, path, go =>
            {
                var particles = go.AddComponent<ParticleSystem>();
                ParticleSystem.MainModule main = particles.main;
                main.playOnAwake = false;
                main.loop = false;
                main.duration = 0.1f;
                main.maxParticles = catalog.maxEffectPieces;
                main.simulationSpace = ParticleSystemSimulationSpace.World;

                ParticleSystem.EmissionModule emission = particles.emission;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)catalog.maxEffectPieces) });

                style(particles);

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

        private static string PalettePath => MaterialFolder + "/T_HatPalette.png";

        // New colours are painted into the free (white) squares of the existing texture.
        private static Texture2D EnsurePalette()
        {
            if (File.Exists(PalettePath))
            {
                Texture2D current = ReadPng(PalettePath);
                bool missing = false;
                for (int i = 0; i < Palette.Length; i++)
                {
                    Color32 color = current.GetPixel(i % PaletteColumns * SwatchPixels, i / PaletteColumns * SwatchPixels);
                    missing |= color.r == 0xFF && color.g == 0xFF && color.b == 0xFF;
                }
                Object.DestroyImmediate(current);
                if (missing)
                {
                    WritePng(PalettePath, PaletteColumns * SwatchPixels, PaintPalette);
                    AssetDatabase.ImportAsset(PalettePath, ImportAssetOptions.ForceSynchronousImport);
                }
            }
            return EnsureTexture(PalettePath, PaletteColumns * SwatchPixels, PaintPalette, FilterMode.Point);
        }

        private static Texture2D ReadPng(string path)
        {
            var texture = new Texture2D(2, 2);
            texture.LoadImage(File.ReadAllBytes(path));
            return texture;
        }

        private static Texture2D EnsureTexture(string path, int size, CosmeticArt.Painter paint, FilterMode filter)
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

        private static Sprite EnsureIcon(string name, int size, CosmeticArt.Painter paint)
        {
            string path = $"{IconFolder}/{name}.png";
            if (!File.Exists(path))
            {
                WritePng(path, size, paint);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void WritePng(string path, int size, CosmeticArt.Painter paint)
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
    }
}
#endif
