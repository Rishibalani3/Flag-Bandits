#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using TMPro;
using UnityEngine.TextCore.LowLevel;

namespace FlagBandits.Editor
{
    /// <summary>
    /// Generates crisp 9-sliced cartoony UI PNG sprites (28px corner radius, team shapes, icons)
    /// and TMP SDF Font Assets + 0.2 outlined in-game material presets from downloaded OFL TTFs.
    /// </summary>
    public static class UIArtGenerator
    {
        public const string SpriteFolder = "Assets/_Project/Sprites/UI";
        public const string FontFolder = "Assets/_Project/Fonts";

        public static void GenerateAllSprites(FlagBandits.UI.UITheme theme)
        {
            Directory.CreateDirectory(SpriteFolder);

            float radius = theme != null ? theme.cornerRadius : 28f;
            Vector4 roundBorder = new Vector4(radius + 6f, radius + 6f, radius + 6f, radius + 6f);

            theme.roundedPanelSprite = CreateSprite("RoundedRect28", 128, 128, roundBorder,
                (x, y, w, h) => AlphaRoundedBox(x - w * 0.5f, y - h * 0.5f, w * 0.5f - 2f, h * 0.5f - 2f, radius));

            theme.roundedOutlineSprite = CreateSprite("RoundedOutline28", 128, 128, roundBorder,
                (x, y, w, h) => AlphaRoundedOutline(x - w * 0.5f, y - h * 0.5f, w * 0.5f - 2f, h * 0.5f - 2f, radius, 6f));

            const float pillRadius = 14f;
            Vector4 pillBorder = new Vector4(16f, 16f, 16f, 16f);
            theme.pillSprite = CreateSprite("PillRect14", 64, 64, pillBorder,
                (x, y, w, h) => AlphaRoundedBox(x - w * 0.5f, y - h * 0.5f, w * 0.5f - 1f, h * 0.5f - 1f, pillRadius));

            theme.pillOutlineSprite = CreateSprite("PillOutline14", 64, 64, pillBorder,
                (x, y, w, h) => AlphaRoundedOutline(x - w * 0.5f, y - h * 0.5f, w * 0.5f - 1f, h * 0.5f - 1f, pillRadius, 3f));

            theme.circleSprite = CreateSprite("Circle", 128, 128, Vector4.zero,
                (x, y, w, h) => AlphaAA(60f - new Vector2(x - w * 0.5f, y - h * 0.5f).magnitude));

            theme.ringSprite = CreateSprite("Ring", 128, 128, Vector4.zero,
                (x, y, w, h) =>
                {
                    float r = new Vector2(x - w * 0.5f, y - h * 0.5f).magnitude;
                    return Mathf.Min(AlphaAA(60f - r), AlphaAA(r - 44f));
                });

            GenerateJetpackSprites(theme);

            theme.diamondSprite = CreateSprite("Diamond", 128, 128, Vector4.zero,
                (x, y, w, h) =>
                {
                    Vector2 p = new Vector2(Mathf.Abs(x - w * 0.5f), Mathf.Abs(y - h * 0.5f));
                    float dist = (p.x + p.y) / 1.4142135f - 38f;
                    return AlphaAA(-dist);
                });

            theme.triangleSprite = CreateSprite("Triangle", 128, 128, Vector4.zero,
                (x, y, w, h) => AlphaTriangle(new Vector2(x - w * 0.5f, y - h * 0.5f + 6f), 46f));

            theme.arrowSprite = CreateSprite("ArrowUp", 128, 128, Vector4.zero,
                (x, y, w, h) =>
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    float head = AlphaTriangle(p - new Vector2(0f, 12f), 34f);
                    float stem = AlphaRoundedBox(p.x, p.y + 22f, 11f, 24f, 4f);
                    return Mathf.Max(head, stem);
                });

            theme.dropdownArrowSprite = CreateSprite("DropdownArrow", 64, 64, Vector4.zero,
                (x, y, w, h) => AlphaTriangle(new Vector2(x - w * 0.5f, -(y - h * 0.5f) - 2f), 18f));

            theme.checkSprite = CreateSprite("Check", 128, 128, Vector4.zero,
                (x, y, w, h) =>
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    float s1 = AlphaCapsule(p, new Vector2(-34f, 0f), new Vector2(-8f, -26f), 8f);
                    float s2 = AlphaCapsule(p, new Vector2(-8f, -26f), new Vector2(36f, 26f), 8f);
                    return Mathf.Max(s1, s2);
                });

            theme.crossSprite = CreateSprite("Cross", 128, 128, Vector4.zero,
                (x, y, w, h) =>
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    float s1 = AlphaCapsule(p, new Vector2(-28f, -28f), new Vector2(28f, 28f), 8f);
                    float s2 = AlphaCapsule(p, new Vector2(-28f, 28f), new Vector2(28f, -28f), 8f);
                    return Mathf.Max(s1, s2);
                });

            theme.flagSprite = CreateSprite("FlagIcon", 128, 128, Vector4.zero,
                (x, y, w, h) =>
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    float pole = AlphaCapsule(p, new Vector2(-30f, -44f), new Vector2(-30f, 44f), 6f);
                    float cloth = AlphaRoundedBox(p.x - 4f, p.y - 20f, 32f, 22f, 6f);
                    return Mathf.Max(pole, cloth);
                });

            theme.crownSprite = CreateSprite("Crown", 128, 128, Vector4.zero,
                (x, y, w, h) =>
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    float band = AlphaRoundedBox(p.x, p.y + 24f, 38f, 12f, 5f);
                    float p1 = AlphaTriangle(new Vector2(p.x + 24f, p.y + 2f), 16f);
                    float p2 = AlphaTriangle(new Vector2(p.x, p.y - 6f), 20f);
                    float p3 = AlphaTriangle(new Vector2(p.x - 24f, p.y + 2f), 16f);
                    return Mathf.Max(Mathf.Max(band, p2), Mathf.Max(p1, p3));
                });

            theme.lockSprite = CreateSprite("Lock", 128, 128, Vector4.zero,
                (x, y, w, h) =>
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    float body = AlphaRoundedBox(p.x, p.y + 14f, 30f, 24f, 8f);
                    Vector2 sp = p - new Vector2(0f, 14f);
                    float ring = Mathf.Min(AlphaAA(24f - sp.magnitude), AlphaAA(sp.magnitude - 13f));
                    float arch = sp.y >= 0f ? ring : 0f;
                    return Mathf.Max(body, arch);
                });

            theme.copySprite = CreateSprite("Copy", 128, 128, Vector4.zero,
                (x, y, w, h) =>
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    float front = AlphaRoundedBox(p.x - 10f, p.y + 10f, 22f, 26f, 6f);
                    float back = AlphaRoundedOutline(p.x + 12f, p.y - 12f, 22f, 26f, 6f, 6f);
                    return Mathf.Max(front, back);
                });

            theme.gearSprite = CreateSprite("Gear", 128, 128, Vector4.zero,
                (x, y, w, h) =>
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    float r = p.magnitude;
                    float angle = Mathf.Atan2(p.y, p.x);
                    float tooth = Mathf.Cos(angle * 8f) * 6f;
                    float outer = AlphaAA(38f + tooth - r);
                    float hole = AlphaAA(r - 14f);
                    return Mathf.Min(outer, hole);
                });

            theme.vignetteSprite = CreateSprite("Vignette", 256, 256, new Vector4(64f, 64f, 64f, 64f),
                (x, y, w, h) =>
                {
                    float nx = (x / w) * 2f - 1f;
                    float ny = (y / h) * 2f - 1f;
                    float edge = Mathf.Sqrt(nx * nx * 0.72f + ny * ny * 0.85f);
                    return Mathf.Pow(Mathf.InverseLerp(0.62f, 1.08f, edge), 1.8f);
                });

            theme.damageArcSprite = CreateSprite("DamageArc", 128, 128, Vector4.zero,
                (x, y, w, h) =>
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    float r = p.magnitude;
                    float ring = Mathf.Min(AlphaAA(60f - r), AlphaAA(r - 36f));
                    float angle = Mathf.Abs(Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg);
                    float cone = AlphaAA(34f - angle) / 4f;
                    return Mathf.Min(ring, cone);
                });

            theme.confettiSprite = CreateSprite("Confetti", 32, 32, Vector4.zero,
                (x, y, w, h) => AlphaRoundedBox(x - w * 0.5f, y - h * 0.5f, 12f, 7f, 2f));

            theme.heartSprite = CreateSprite("Heart", 128, 128, Vector4.zero,
                (x, y, w, h) =>
                {
                    // Stylized symmetric cartoony heart SDF
                    float px = Mathf.Abs((x - w * 0.5f) / 42f);
                    float py = (y - h * 0.5f + 16f) / 42f;
                    float sdf;
                    if (py + px > 1f)
                    {
                        float d = new Vector2(px - 0.25f, py - 0.75f).magnitude - 0.35355f;
                        sdf = d;
                    }
                    else
                    {
                        float d1 = new Vector2(px, py - 1f).sqrMagnitude;
                        float t = 0.5f * Mathf.Max(px + py, 0f);
                        float d2 = new Vector2(px - t, py - t).sqrMagnitude;
                        sdf = Mathf.Sqrt(Mathf.Min(d1, d2)) * Mathf.Sign(px - py);
                    }
                    return AlphaAA(-sdf * 42f);
                });

            theme.pauseSprite = CreateSprite("PauseBars", 128, 128, Vector4.zero,
                (x, y, w, h) =>
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    float left = AlphaRoundedBox(p.x + 18f, p.y, 10f, 34f, 5f);
                    float right = AlphaRoundedBox(p.x - 18f, p.y, 10f, 34f, 5f);
                    return Mathf.Max(left, right);
                });

            theme.glossStripSprite = CreateSprite("GlossStrip", 64, 64, new Vector4(16f, 16f, 16f, 16f),
                (x, y, w, h) =>
                {
                    float shape = AlphaRoundedBox(x - w * 0.5f, y - h * 0.5f, w * 0.5f - 2f, h * 0.5f - 2f, 14f);
                    float grad = Mathf.InverseLerp(0.15f, 1f, y / h);
                    return shape * grad;
                });

            GenerateSprintSprite(theme);
            ImportWeaponIcons(theme);
            GenerateShopSprites(theme);
        }

        /// <summary>The shop's icons (SHOP_ECONOMY.md section 7). Setup Shop calls this without the rest.</summary>
        public static void GenerateShopSprites(FlagBandits.UI.UITheme theme)
        {
            Directory.CreateDirectory(SpriteFolder);

            // A coin: a disc with a ring pressed into it.
            theme.coinSprite = CreateSprite("Coin", 128, 128, Vector4.zero,
                (x, y, w, h) =>
                {
                    float r = new Vector2(x - w * 0.5f, y - h * 0.5f).magnitude;
                    return Mathf.Min(AlphaAA(58f - r), Mathf.Max(AlphaAA(r - 44f), AlphaAA(36f - r)));
                });

            theme.starSprite = CreateSprite("Star", 128, 128, Vector4.zero,
                (x, y, w, h) =>
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f + 4f);
                    // Folds the point into one of the five arms, then measures to that arm's edge.
                    float angle = Mathf.Repeat(Mathf.Atan2(p.x, p.y), 2f * Mathf.PI / 5f);
                    if (angle > Mathf.PI / 5f) angle = 2f * Mathf.PI / 5f - angle;
                    var folded = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * p.magnitude;
                    var tip = new Vector2(0f, 60f);
                    var notch = new Vector2(Mathf.Sin(Mathf.PI / 5f), Mathf.Cos(Mathf.PI / 5f)) * 27f;
                    Vector2 edge = notch - tip;
                    Vector2 normal = new Vector2(-edge.y, edge.x).normalized;
                    if (Vector2.Dot(-tip, normal) > 0f) normal = -normal; // points away from the middle
                    return AlphaAA(-Vector2.Dot(folded - tip, normal));
                });

            theme.chestSprite = CreateSprite("Chest", 128, 128, Vector4.zero,
                (x, y, w, h) =>
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    float lid = AlphaRoundedBox(p.x, p.y - 22f, 50f, 20f, 16f);
                    float body = AlphaRoundedBox(p.x, p.y + 22f, 50f, 20f, 6f);
                    float catchPlate = AlphaRoundedBox(p.x, p.y + 2f, 9f, 14f, 4f);
                    float slot = AlphaRoundedBox(p.x, p.y + 1f, 15f, 20f, 5f); // gap around the catch
                    return Mathf.Max(Mathf.Min(Mathf.Max(lid, body), 1f - slot), catchPlate);
                });

            theme.giftSprite = CreateSprite("Gift", 128, 128, Vector4.zero,
                (x, y, w, h) =>
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    float box = Mathf.Max(AlphaRoundedBox(p.x, p.y + 20f, 44f, 34f, 6f), AlphaRoundedBox(p.x, p.y - 22f, 52f, 11f, 5f));
                    float ribbon = AlphaRoundedBox(p.x, p.y + 10f, 5f, 48f, 1f);
                    float bow = Mathf.Max(AlphaCapsule(p, new Vector2(-4f, 36f), new Vector2(-24f, 50f), 9f),
                        AlphaCapsule(p, new Vector2(4f, 36f), new Vector2(24f, 50f), 9f));
                    return Mathf.Max(Mathf.Min(box, 1f - ribbon), bow);
                });

            theme.shopBagSprite = CreateSprite("ShopBag", 128, 128, Vector4.zero,
                (x, y, w, h) =>
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    float bag = AlphaRoundedBox(p.x, p.y + 18f, 42f, 38f, 9f);
                    Vector2 handle = p - new Vector2(0f, 18f);
                    float r = handle.magnitude;
                    float loop = handle.y >= 0f ? Mathf.Min(AlphaAA(26f - r), AlphaAA(r - 16f)) : 0f;
                    return Mathf.Max(bag, loop);
                });

            theme.playVideoSprite = CreateSprite("PlayVideo", 128, 128, Vector4.zero,
                (x, y, w, h) =>
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    float frame = AlphaRoundedOutline(p.x, p.y, 54f, 42f, 14f, 9f);
                    // A triangle pointing right.
                    float arrow = AlphaTriangle(new Vector2(-p.y, p.x - 4f), 18f);
                    return Mathf.Max(frame, arrow);
                });
        }

        /// <summary>Running man for the touch sprint button.</summary>
        public static void GenerateSprintSprite(FlagBandits.UI.UITheme theme)
        {
            theme.sprintSprite = CreateSprite("Sprint", 128, 128, Vector4.zero,
                (x, y, w, h) =>
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    float head = AlphaCapsule(p, new Vector2(16f, 41f), new Vector2(16f, 41f), 11.5f);
                    float body = AlphaCapsule(p, new Vector2(7f, 20f), new Vector2(-7f, -6f), 9.5f);
                    float frontArm = Mathf.Max(
                        AlphaCapsule(p, new Vector2(8f, 22f), new Vector2(24f, 6f), 5.5f),
                        AlphaCapsule(p, new Vector2(24f, 6f), new Vector2(40f, 16f), 5.5f));
                    float backArm = Mathf.Max(
                        AlphaCapsule(p, new Vector2(6f, 22f), new Vector2(-16f, 20f), 5.5f),
                        AlphaCapsule(p, new Vector2(-16f, 20f), new Vector2(-28f, 4f), 5.5f));
                    float frontLeg = Mathf.Max(
                        AlphaCapsule(p, new Vector2(-6f, -6f), new Vector2(16f, -16f), 7f),
                        AlphaCapsule(p, new Vector2(16f, -16f), new Vector2(12f, -42f), 7f));
                    float backLeg = Mathf.Max(
                        AlphaCapsule(p, new Vector2(-8f, -8f), new Vector2(-16f, -30f), 7f),
                        AlphaCapsule(p, new Vector2(-16f, -30f), new Vector2(-42f, -32f), 7f));
                    return Mathf.Max(head, body, Mathf.Max(frontArm, backArm), Mathf.Max(frontLeg, backLeg));
                });
        }

        private static void ImportWeaponIcons(FlagBandits.UI.UITheme theme)
        {
            const string weaponsFolder = SpriteFolder + "/Weapons";
            theme.pistolSprite = LoadAndConfigureSprite($"{weaponsFolder}/Icon_Pistol.png");
            theme.rifleSprite = LoadAndConfigureSprite($"{weaponsFolder}/Icon_Rifle.png");
            theme.shotgunSprite = LoadAndConfigureSprite($"{weaponsFolder}/Icon_Shotgun.png");
            theme.meleeSprite = LoadAndConfigureSprite($"{weaponsFolder}/Icon_Melee.png");
            theme.grenadeSprite = LoadAndConfigureSprite($"{weaponsFolder}/Icon_Grenade.png");
        }

        private static Sprite LoadAndConfigureSprite(string path)
        {
            if (!File.Exists(path)) return null;
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Thin ring of the fuel display, and the flame shown while the move stick flies.</summary>
        public static void GenerateJetpackSprites(FlagBandits.UI.UITheme theme)
        {
            theme.thinRingSprite = CreateSprite("ThinRing", 256, 256, Vector4.zero,
                (x, y, w, h) =>
                {
                    float r = new Vector2(x - w * 0.5f, y - h * 0.5f).magnitude;
                    return Mathf.Min(AlphaAA(124f - r), AlphaAA(r - 106f));
                });

            theme.flameSprite = CreateSprite("Flame", 128, 128, Vector4.zero,
                (x, y, w, h) =>
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    float outer = AlphaDrop(p, -50f, 104f, 34f);
                    float core = AlphaDrop(p, -42f, 50f, 15f);
                    return outer * (1f - core);
                });
        }

        /// <summary>A drop with a round bottom and a pointed top.</summary>
        private static float AlphaDrop(Vector2 p, float bottom, float height, float halfWidth)
        {
            float t = Mathf.Clamp01((p.y - bottom) / height);
            return AlphaAA(halfWidth * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.6f)) - Mathf.Abs(p.x));
        }

        public static void GenerateAllFonts(FlagBandits.UI.UITheme theme)
        {
            theme.headingFont = EnsureTmpFontAsset($"{FontFolder}/LilitaOne-Regular.ttf", "LilitaOne-Regular SDF");
            theme.bodyFont = EnsureTmpFontAsset($"{FontFolder}/Nunito-Bold.ttf", "Nunito-Bold SDF");
            theme.bodyExtraBoldFont = EnsureTmpFontAsset($"{FontFolder}/Nunito-ExtraBold.ttf", "Nunito-ExtraBold SDF");

            float outlineWidth = theme != null ? theme.inGameOutlineWidth : 0.2f;
            Color outlineCol = theme != null ? theme.outlineColor : new Color32(0x0D, 0x10, 0x22, 0xFF);

            theme.headingOutlineMaterial = EnsureOutlineMaterial(theme.headingFont, "LilitaOne-Regular Outline", outlineWidth, outlineCol);
            theme.bodyOutlineMaterial = EnsureOutlineMaterial(theme.bodyFont, "Nunito-Bold Outline", outlineWidth, outlineCol);
            theme.bodyExtraBoldOutlineMaterial = EnsureOutlineMaterial(theme.bodyExtraBoldFont, "Nunito-ExtraBold Outline", outlineWidth, outlineCol);
        }

        private static TMP_FontAsset EnsureTmpFontAsset(string ttfPath, string assetName)
        {
            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (sourceFont == null)
            {
                Debug.LogError($"[UISetup] Missing font file at {ttfPath}");
                return null;
            }

            string assetPath = $"{FontFolder}/{assetName}.asset";
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;

            FontEngine.InitializeFontEngine();
            TMP_FontAsset created = TMP_FontAsset.CreateFontAsset(
                sourceFont, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);

            if (created == null)
            {
                Debug.LogError($"[UISetup] TMP_FontAsset.CreateFontAsset failed for {ttfPath}");
                return null;
            }

            created.name = assetName;
            AssetDatabase.CreateAsset(created, assetPath);

            if (created.atlasTextures != null && created.atlasTextures.Length > 0 && created.atlasTextures[0] != null)
            {
                created.atlasTextures[0].name = assetName + " Atlas";
                AssetDatabase.AddObjectToAsset(created.atlasTextures[0], created);
            }

            if (created.material != null)
            {
                created.material.name = assetName + " Material";
                AssetDatabase.AddObjectToAsset(created.material, created);
            }

            EditorUtility.SetDirty(created);
            AssetDatabase.SaveAssets();
            return created;
        }

        private static Material EnsureOutlineMaterial(TMP_FontAsset fontAsset, string materialName, float outlineWidth, Color outlineColor)
        {
            if (fontAsset == null || fontAsset.material == null) return null;

            string matPath = $"{FontFolder}/{materialName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(fontAsset.material) { name = materialName };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = fontAsset.material.shader;
                mat.SetTexture(ShaderUtilities.ID_MainTex, fontAsset.atlasTexture);
                if (fontAsset.material.HasProperty(ShaderUtilities.ID_GradientScale))
                    mat.SetFloat(ShaderUtilities.ID_GradientScale, fontAsset.material.GetFloat(ShaderUtilities.ID_GradientScale));
                if (fontAsset.material.HasProperty(ShaderUtilities.ID_TextureWidth))
                    mat.SetFloat(ShaderUtilities.ID_TextureWidth, fontAsset.material.GetFloat(ShaderUtilities.ID_TextureWidth));
                if (fontAsset.material.HasProperty(ShaderUtilities.ID_TextureHeight))
                    mat.SetFloat(ShaderUtilities.ID_TextureHeight, fontAsset.material.GetFloat(ShaderUtilities.ID_TextureHeight));
            }

            mat.EnableKeyword(ShaderUtilities.Keyword_Outline);
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, outlineWidth);
            mat.SetColor(ShaderUtilities.ID_OutlineColor, outlineColor);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Sprite CreateSprite(string name, int width, int height, Vector4 border, Func<float, float, int, int, float> alphaEval)
        {
            string path = $"{SpriteFolder}/{name}.png";
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float a = Mathf.Clamp01(alphaEval(x + 0.5f, y + 0.5f, width, height));
                    byte alphaByte = (byte)Mathf.RoundToInt(a * 255f);
                    pixels[y * width + x] = new Color32(255, 255, 255, alphaByte);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.spriteBorder = border;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static float AlphaAA(float signedInside) => Mathf.Clamp01(signedInside + 0.5f);

        private static float AlphaRoundedBox(float px, float py, float halfW, float halfH, float radius)
        {
            float r = Mathf.Min(radius, Mathf.Min(halfW, halfH));
            Vector2 d = new Vector2(Mathf.Abs(px) - (halfW - r), Mathf.Abs(py) - (halfH - r));
            float sdf = new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - r;
            return AlphaAA(-sdf);
        }

        private static float AlphaRoundedOutline(float px, float py, float halfW, float halfH, float radius, float stroke)
        {
            float r = Mathf.Min(radius, Mathf.Min(halfW, halfH));
            Vector2 d = new Vector2(Mathf.Abs(px) - (halfW - r), Mathf.Abs(py) - (halfH - r));
            float sdf = new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - r;
            return Mathf.Min(AlphaAA(-sdf), AlphaAA(sdf + stroke));
        }

        private static float AlphaTriangle(Vector2 p, float size)
        {
            const float k = 1.7320508f; // sqrt(3)
            Vector2 q = p / size;
            q.x = Mathf.Abs(q.x) - 1f;
            q.y = q.y + 1f / k;
            if (q.x + k * q.y > 0f) q = new Vector2(q.x - k * q.y, -k * q.x - q.y) * 0.5f;
            q.x -= Mathf.Clamp(q.x, -2f, 0f);
            float sdf = -q.magnitude * Mathf.Sign(q.y) * size;
            return AlphaAA(-sdf);
        }

        private static float AlphaCapsule(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
            return AlphaAA(r - (pa - ba * h).magnitude);
        }
    }
}
#endif
