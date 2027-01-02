#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using FlagBandits.Economy;
using FlagBandits.UI;

namespace FlagBandits.Editor
{
    /// <summary>
    /// Measures every item against the fairness limits of SHOP_ECONOMY.md section 4.2 and checks the
    /// permanent numbers. Run it after adding or changing any item.
    /// </summary>
    public static class CosmeticsChecker
    {
        private const string CatalogPath = "Assets/_Project/Settings/CosmeticCatalog.asset";
        private const string ThemePath = "Assets/_Project/Settings/UITheme.asset";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        private const float GreySaturation = 0.15f; // below this a colour has no clear hue

        [MenuItem("Flag Bandits/Check Cosmetics")]
        public static void CheckCosmetics()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CosmeticCatalog>(CatalogPath);
            if (catalog == null)
            {
                Debug.LogError("[CosmeticsChecker] No catalog yet. Run Flag Bandits > Setup Cosmetics.");
                return;
            }

            List<string> problems = FindProblems(catalog);
            foreach (string problem in problems) Debug.LogError($"[CosmeticsChecker] {problem}");
            if (problems.Count == 0) Debug.Log($"[CosmeticsChecker] All {catalog.items.Length} items are within the limits.");
        }

        public static List<string> FindProblems(CosmeticCatalog catalog)
        {
            var problems = new List<string>();
            var ids = new HashSet<string>();
            var numbers = new HashSet<int>();
            Material sharedHatMaterial = null;

            foreach (CosmeticItem item in catalog.items)
            {
                if (item == null)
                {
                    problems.Add("The catalog has an empty entry.");
                    continue;
                }
                if (string.IsNullOrEmpty(item.id) || !ids.Add(item.id)) problems.Add($"{item.name}: id '{item.id}' is empty or used twice.");
                if (item.networkId < 1 || item.networkId > byte.MaxValue || !numbers.Add(item.networkId))
                {
                    problems.Add($"{item.name}: network number {item.networkId} is not 1 to 255 or used twice.");
                }

                switch (item.slot)
                {
                    case CosmeticSlot.Hat: CheckHat(item, catalog, ref sharedHatMaterial, problems); break;
                    case CosmeticSlot.Wrap: CheckWrap(item, catalog, problems); break;
                    case CosmeticSlot.CaptureEffect: CheckEffect(item, catalog, problems); break;
                    case CosmeticSlot.Badge:
                        if (item.icon == null) problems.Add($"{item.name}: a badge needs an icon.");
                        break;
                }
            }
            return problems;
        }

        private static void CheckHat(CosmeticItem item, CosmeticCatalog catalog, ref Material shared, List<string> problems)
        {
            if (item.prefab == null)
            {
                problems.Add($"{item.name}: the hat prefab is missing.");
                return;
            }
            if (item.prefab.GetComponentInChildren<Collider>(true) != null) problems.Add($"{item.name}: hats must not have a collider.");

            float height = float.MinValue;
            float radius = 0f;
            int triangles = 0;
            var color = new ColorAverage();
            Matrix4x4 toMount = item.prefab.transform.worldToLocalMatrix;
            foreach (MeshFilter filter in item.prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = filter.sharedMesh;
                if (mesh == null || !filter.TryGetComponent(out MeshRenderer renderer)) continue;

                triangles += mesh.triangles.Length / 3;
                foreach (Vector3 vertex in mesh.vertices)
                {
                    // The root is placed on the mount with its own position, rotation and size.
                    Vector3 local = Matrix4x4.TRS(item.prefab.transform.localPosition, item.prefab.transform.localRotation, item.prefab.transform.localScale)
                        .MultiplyPoint3x4(toMount.MultiplyPoint3x4(filter.transform.TransformPoint(vertex)));
                    height = Mathf.Max(height, local.y);
                    radius = Mathf.Max(radius, new Vector2(local.x, local.z).magnitude);
                }

                if (renderer.sharedMaterials.Length != 1) problems.Add($"{item.name}: a hat needs exactly one material.");
                Material material = renderer.sharedMaterial;
                if (shared == null) shared = material;
                else if (material != shared) problems.Add($"{item.name}: hats must share one material ({shared.name}), to save draw calls.");
                color.AddMesh(mesh, ReadTexture(material));
            }

            float bodyRadius = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath).GetComponent<CharacterController>().radius;
            float maxRadius = bodyRadius + catalog.maxHatOverhang;
            if (height > catalog.maxHatHeight) problems.Add($"{item.name}: {height:0.00} m above the head, allowed is {catalog.maxHatHeight:0.00} m.");
            if (radius > maxRadius) problems.Add($"{item.name}: {radius:0.00} m wide from the middle, allowed is {maxRadius:0.00} m.");
            if (triangles > catalog.maxHatTriangles) problems.Add($"{item.name}: {triangles} triangles, allowed are {catalog.maxHatTriangles}.");
            CheckTeamColor(item, color.Result, catalog, problems);
            Debug.Log($"[CosmeticsChecker] {item.name}: {height:0.00} m high, {radius:0.00} m from the middle, {triangles} triangles.");
        }

        private static void CheckWrap(CosmeticItem item, CosmeticCatalog catalog, List<string> problems)
        {
            if (item.material == null)
            {
                problems.Add($"{item.name}: the wrap material is missing.");
                return;
            }
            if (item.material.renderQueue >= (int)RenderQueue.Transparent) problems.Add($"{item.name}: wraps must not be see-through.");
            if (item.material.IsKeywordEnabled("_EMISSION")) problems.Add($"{item.name}: glowing wraps need a check by eye against the muzzle flash.");

            var color = new ColorAverage();
            color.AddTexture(ReadTexture(item.material));
            CheckTeamColor(item, color.Result, catalog, problems);
        }

        private static void CheckEffect(CosmeticItem item, CosmeticCatalog catalog, List<string> problems)
        {
            if (item.prefab == null || !item.prefab.TryGetComponent(out ParticleSystem _))
            {
                problems.Add($"{item.name}: the effect prefab needs a particle system on its root.");
                return;
            }

            float seconds = 0f;
            int pieces = 0;
            foreach (ParticleSystem particles in item.prefab.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = particles.main;
                seconds = Mathf.Max(seconds, main.startDelay.constantMax + main.duration + main.startLifetime.constantMax);
                pieces += main.maxParticles;
                if (main.loop) problems.Add($"{item.name}: effects must not loop.");
            }
            if (seconds > catalog.maxEffectSeconds + 0.001f) problems.Add($"{item.name}: lasts {seconds:0.0} s, allowed are {catalog.maxEffectSeconds:0.0} s.");
            if (pieces > catalog.maxEffectPieces) problems.Add($"{item.name}: {pieces} pieces, allowed are {catalog.maxEffectPieces}.");
        }

        private static void CheckTeamColor(CosmeticItem item, Color main, CosmeticCatalog catalog, List<string> problems)
        {
            var theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            Color.RGBToHSV(main, out float hue, out float saturation, out _);
            if (theme == null || saturation < GreySaturation) return;

            foreach (Color team in new[] { theme.teamBlue, theme.teamOrange })
            {
                Color.RGBToHSV(team, out float teamHue, out _, out _);
                float distance = Mathf.Abs(Mathf.DeltaAngle(hue * 360f, teamHue * 360f));
                if (distance < catalog.minTeamHueDistance)
                {
                    problems.Add($"{item.name}: its main colour is only {distance:0} degrees from a team colour, needed are {catalog.minTeamHueDistance:0}.");
                }
            }
        }

        // Reads the file itself, because imported textures cannot be read by scripts.
        private static Texture2D ReadTexture(Material material)
        {
            Texture source = material != null && material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap") : null;
            string path = source != null ? AssetDatabase.GetAssetPath(source) : null;
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            var texture = new Texture2D(2, 2);
            if (texture.LoadImage(File.ReadAllBytes(path))) return texture;
            Object.DestroyImmediate(texture);
            return null;
        }

        /// <summary>Average colour of a hat, weighted by surface, or of a whole texture.</summary>
        private class ColorAverage
        {
            private Color sum = Color.clear;
            private float weight;

            public Color Result => weight > 0f ? sum / weight : Color.grey;

            public void AddMesh(Mesh mesh, Texture2D texture)
            {
                if (texture == null) return;
                Vector3[] vertices = mesh.vertices;
                Vector2[] uvs = mesh.uv;
                int[] triangles = mesh.triangles;
                for (int i = 0; i < triangles.Length && uvs.Length > 0; i += 3)
                {
                    Vector3 a = vertices[triangles[i]];
                    float area = Vector3.Cross(vertices[triangles[i + 1]] - a, vertices[triangles[i + 2]] - a).magnitude;
                    Vector2 uv = (uvs[triangles[i]] + uvs[triangles[i + 1]] + uvs[triangles[i + 2]]) / 3f;
                    Add(texture.GetPixelBilinear(uv.x, uv.y), area);
                }
                Object.DestroyImmediate(texture);
            }

            public void AddTexture(Texture2D texture)
            {
                if (texture == null) return;
                foreach (Color pixel in texture.GetPixels()) Add(pixel, 1f);
                Object.DestroyImmediate(texture);
            }

            private void Add(Color color, float amount)
            {
                sum += color * amount;
                weight += amount;
            }
        }
    }
}
#endif
