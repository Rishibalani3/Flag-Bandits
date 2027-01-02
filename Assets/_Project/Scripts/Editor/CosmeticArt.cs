#if UNITY_EDITOR
using System;
using UnityEngine;

namespace FlagBandits.Editor
{
    /// <summary>
    /// PLACEHOLDER pictures: wrap patterns, particle shapes, badges and the item pictures of the shop. Real
    /// art comes in build step 6. A Painter gives the colour of one pixel; y goes up.
    /// </summary>
    public static class CosmeticArt
    {
        public delegate Color32 Painter(int x, int y, int size);

        private static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        private static readonly Color32 Gold = new Color32(0xFF, 0xC9, 0x3C, 0xFF);
        private static readonly Color32 DarkGold = new Color32(0xC9, 0x8A, 0x12, 0xFF);
        private static readonly Color32 Purple = new Color32(0x9B, 0x4F, 0xD0, 0xFF);
        private static readonly Color32 Green = new Color32(0x5F, 0xD1, 0x6A, 0xFF);
        private static readonly Color32 DarkGreen = new Color32(0x2F, 0x6B, 0x3A, 0xFF);
        private static readonly Color32 White = new Color32(0xFF, 0xFF, 0xFF, 0xFF);
        private static readonly Color32 Ink = new Color32(0x1B, 0x22, 0x36, 0xFF);

        // ------------------------------------------------------------------
        // Weapon wraps. Every pattern repeats without a seam.
        // ------------------------------------------------------------------

        // Wavy dunes.
        public static Color32 Sandstorm(int x, int y, int size)
        {
            float turn = 2f * Mathf.PI / size;
            float wave = Mathf.Sin((y * 4f + Mathf.Sin(x * turn) * 10f) * turn);
            return wave > 0.35f ? new Color32(0xB8, 0x86, 0x3E, 0xFF) : new Color32(0xE2, 0xB8, 0x6C, 0xFF);
        }

        public static Color32 CandyStripes(int x, int y, int size)
        {
            return (x + y) / (size / 8) % 2 == 0 ? new Color32(0xE8, 0x5A, 0xB4, 0xFF) : new Color32(0xF6, 0xF2, 0xF4, 0xFF);
        }

        // Dark rock with glowing cracks between the stones.
        public static Color32 LavaCrack(int x, int y, int size)
        {
            Vector2[] stones =
            {
                new Vector2(0.12f, 0.15f), new Vector2(0.55f, 0.08f), new Vector2(0.85f, 0.38f), new Vector2(0.38f, 0.45f),
                new Vector2(0.08f, 0.62f), new Vector2(0.65f, 0.65f), new Vector2(0.30f, 0.86f), new Vector2(0.88f, 0.85f)
            };
            var point = new Vector2(x / (float)size, y / (float)size);
            float nearest = float.MaxValue;
            float second = float.MaxValue;
            foreach (Vector2 stone in stones)
            {
                Vector2 offset = point - stone;
                offset.x -= Mathf.Round(offset.x); // the nearest copy in the tiled pattern
                offset.y -= Mathf.Round(offset.y);
                float distance = offset.magnitude;
                if (distance < nearest)
                {
                    second = nearest;
                    nearest = distance;
                }
                else if (distance < second) second = distance;
            }
            return second - nearest < 0.07f ? new Color32(0xFF, 0x9A, 0x1E, 0xFF) : new Color32(0x33, 0x31, 0x32, 0xFF);
        }

        public static Color32 NeonGrid(int x, int y, int size)
        {
            int cell = size / 4;
            return x % cell < 2 || y % cell < 2 ? new Color32(0xE0, 0x40, 0xE0, 0xFF) : new Color32(0x2A, 0x18, 0x40, 0xFF);
        }

        public static Color32 RoyalGold(int x, int y, int size)
        {
            int cell = size / 4;
            return (x + y) % cell < 2 || (x - y + size) % cell < 2 ? DarkGold : new Color32(0xF5, 0xC0, 0x30, 0xFF);
        }

        // ------------------------------------------------------------------
        // Particles and badges
        // ------------------------------------------------------------------

        public static Color32 Coin(int x, int y, int size)
        {
            float distance = new Vector2(x - size * 0.5f, y - size * 0.5f).magnitude / (size * 0.5f);
            byte alpha = (byte)(distance < 0.94f ? 255 : 0);
            Color32 color = distance > 0.72f ? DarkGold : Gold;
            color.a = alpha;
            return color;
        }

        // Tinted by the particle's own colour.
        public static Color32 Spark(int x, int y, int size)
        {
            return Fill(x, y, size, White, (u, v) => Mathf.Abs(u - 0.5f) * Mathf.Abs(v - 0.5f) < 0.012f && Near(u, v, 0.5f, 0.5f, 0.48f)
                || Near(u, v, 0.5f, 0.5f, 0.22f));
        }

        public static Color32 Crown(int x, int y, int size)
        {
            return Fill(x, y, size, Gold, InCrown);
        }

        // One big pad and four toes.
        public static Color32 Paw(int x, int y, int size)
        {
            return Fill(x, y, size, Gold, (u, v) => Near(u, v * 1.15f, 0.5f, 0.38f, 0.27f) || Near(u, v, 0.17f, 0.56f, 0.105f)
                || Near(u, v, 0.38f, 0.78f, 0.115f) || Near(u, v, 0.62f, 0.78f, 0.115f) || Near(u, v, 0.83f, 0.56f, 0.105f));
        }

        // Two upward stripes, like a new recruit's.
        public static Color32 Rookie(int x, int y, int size)
        {
            return Fill(x, y, size, Green, (u, v) =>
            {
                float slope = v + Mathf.Abs(u - 0.5f) * 0.8f;
                return Mathf.Abs(u - 0.5f) < 0.38f && (slope > 0.34f && slope < 0.52f || slope > 0.62f && slope < 0.80f);
            });
        }

        public static Color32 Supporter(int x, int y, int size)
        {
            return Fill(x, y, size, Gold, (u, v) =>
            {
                float a = (u - 0.5f) * 2.5f;
                float b = (v - 0.47f) * 2.5f;
                float ring = a * a + b * b - 1f;
                return ring * ring * ring - a * a * b * b * b <= 0f;
            });
        }

        // ------------------------------------------------------------------
        // Item pictures
        // ------------------------------------------------------------------

        /// <summary>A gun in the wrap's pattern.</summary>
        public static Painter Gun(Painter pattern)
        {
            return (x, y, size) =>
            {
                Color32 color = Fill(x, y, size, White, (u, v) => InGun(u, v, 0f));
                if (color.a > 0)
                {
                    Color32 paint = pattern(x * 64 / size * 2 % 64, y * 64 / size * 2 % 64, 64);
                    paint.a = color.a;
                    return paint;
                }
                return Fill(x, y, size, Ink, (u, v) => InGun(u, v, 0.025f));
            };
        }

        public static Color32 CoinShowerIcon(int x, int y, int size)
        {
            Color32 color = Clear;
            foreach (Vector3 coin in new[] { new Vector3(0.28f, 0.34f, 0.22f), new Vector3(0.70f, 0.42f, 0.19f), new Vector3(0.48f, 0.74f, 0.17f) })
            {
                Color32 ring = Fill(x, y, size, DarkGold, (u, v) => Near(u, v, coin.x, coin.y, coin.z));
                if (ring.a > 0) color = ring;
                Color32 face = Fill(x, y, size, Gold, (u, v) => Near(u, v, coin.x, coin.y, coin.z * 0.7f));
                if (face.a > 0) color = face;
            }
            return color;
        }

        public static Color32 FireworkIcon(int x, int y, int size)
        {
            Color32 color = Clear;
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI / 6f;
                float reach = i % 2 == 0 ? 0.38f : 0.26f;
                float cx = 0.5f + Mathf.Cos(angle) * reach;
                float cy = 0.5f + Mathf.Sin(angle) * reach;
                Color32 dot = Fill(x, y, size, i % 2 == 0 ? Purple : Green, (u, v) => Near(u, v, cx, cy, 0.075f));
                if (dot.a > 0) color = dot;
            }
            Color32 middle = Fill(x, y, size, White, (u, v) => Near(u, v, 0.5f, 0.5f, 0.09f));
            return middle.a > 0 ? middle : color;
        }

        public static Color32 CrownBurstIcon(int x, int y, int size)
        {
            Color32 color = Fill(x, y, size, Gold, (u, v) => InCrown((u - 0.18f) / 0.64f, (v - 0.08f) / 0.64f));
            if (color.a > 0) return color;
            return Fill(x, y, size, DarkGreen, (u, v) => Near(u, v, 0.18f, 0.78f, 0.06f) || Near(u, v, 0.5f, 0.88f, 0.07f) || Near(u, v, 0.82f, 0.78f, 0.06f));
        }

        /// <summary>A picture of a mesh seen from the front, a little from above and from the side.</summary>
        public static Painter Mesh(Mesh mesh, Texture2D palette, int size)
        {
            const int Over = 3; // drawn this much larger, then shrunk for soft edges
            int n = size * Over;
            Vector3 toViewer = new Vector3(0.45f, 0.5f, 1f).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, -toViewer).normalized;
            Vector3 up = Vector3.Cross(-toViewer, right);
            Vector3 light = new Vector3(0.2f, 0.8f, 0.55f).normalized;

            Vector3[] vertices = mesh.vertices;
            var points = new Vector3[vertices.Length];
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < vertices.Length; i++)
            {
                points[i] = new Vector3(Vector3.Dot(vertices[i], right), Vector3.Dot(vertices[i], up), Vector3.Dot(vertices[i], toViewer));
                min = Vector2.Min(min, points[i]);
                max = Vector2.Max(max, points[i]);
            }
            float scale = 0.92f * n / Mathf.Max(max.x - min.x, max.y - min.y);
            Vector2 middle = (min + max) * 0.5f;
            for (int i = 0; i < points.Length; i++)
            {
                points[i].x = (points[i].x - middle.x) * scale + n * 0.5f;
                points[i].y = (points[i].y - middle.y) * scale + n * 0.5f;
            }

            var depth = new float[n * n];
            var image = new Color[n * n];
            for (int i = 0; i < depth.Length; i++) depth[i] = float.MinValue;

            int[] triangles = mesh.triangles;
            Vector2[] uvs = mesh.uv;
            for (int t = 0; t < triangles.Length; t += 3)
            {
                Vector3 normal = Vector3.Cross(vertices[triangles[t + 1]] - vertices[triangles[t]], vertices[triangles[t + 2]] - vertices[triangles[t]]).normalized;
                if (Vector3.Dot(normal, toViewer) <= 0f) continue;

                Vector3 a = points[triangles[t]];
                Vector3 b = points[triangles[t + 1]];
                Vector3 c = points[triangles[t + 2]];
                float area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
                if (Mathf.Abs(area) < 0.0001f) continue;

                Vector2 uv = uvs[triangles[t]];
                Color color = palette.GetPixelBilinear(uv.x, uv.y) * (0.6f + 0.4f * Mathf.Max(0f, Vector3.Dot(normal, light)));
                color.a = 1f;

                int fromX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))));
                int toX = Mathf.Min(n - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
                int fromY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))));
                int toY = Mathf.Min(n - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
                for (int y = fromY; y <= toY; y++)
                {
                    for (int x = fromX; x <= toX; x++)
                    {
                        float px = x + 0.5f;
                        float py = y + 0.5f;
                        float wa = ((b.x - px) * (c.y - py) - (c.x - px) * (b.y - py)) / area;
                        float wb = ((c.x - px) * (a.y - py) - (a.x - px) * (c.y - py)) / area;
                        float wc = 1f - wa - wb;
                        if (wa < -0.001f || wb < -0.001f || wc < -0.001f) continue;
                        float z = wa * a.z + wb * b.z + wc * c.z;
                        if (z <= depth[y * n + x]) continue;
                        depth[y * n + x] = z;
                        image[y * n + x] = color;
                    }
                }
            }

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color sum = Color.clear;
                    int covered = 0;
                    for (int j = 0; j < Over; j++)
                    {
                        for (int i = 0; i < Over; i++)
                        {
                            Color sample = image[(y * Over + j) * n + x * Over + i];
                            if (sample.a <= 0f) continue;
                            sum += sample;
                            covered++;
                        }
                    }
                    if (covered == 0) continue;
                    Color result = sum / covered;
                    result.a = covered / (float)(Over * Over);
                    pixels[y * size + x] = result;
                }
            }
            return (x, y, s) => pixels[y * size + x];
        }

        // ------------------------------------------------------------------
        // Helpers: shapes in 0..1 space, drawn with soft edges
        // ------------------------------------------------------------------

        private static bool Near(float u, float v, float x, float y, float radius)
        {
            return (u - x) * (u - x) + (v - y) * (v - y) <= radius * radius;
        }

        private static bool InBox(float u, float v, float fromX, float fromY, float toX, float toY)
        {
            return u >= fromX && u <= toX && v >= fromY && v <= toY;
        }

        private static bool InGun(float u, float v, float grow)
        {
            return InBox(u, v, 0.08f - grow, 0.46f - grow, 0.92f + grow, 0.68f + grow) // barrel and body
                || InBox(u, v, 0.18f - grow, 0.22f - grow, 0.38f + grow, 0.46f + grow) // grip
                || InBox(u, v, 0.52f - grow, 0.30f - grow, 0.66f + grow, 0.46f + grow) // magazine
                || InBox(u, v, 0.80f - grow, 0.68f - grow, 0.88f + grow, 0.76f + grow); // sight
        }

        private static bool InCrown(float u, float v)
        {
            if (u < 0.08f || u > 0.92f || v < 0.18f) return false;
            // The top edge runs through the three points and the two dips.
            float t = Mathf.Abs(u - 0.5f);
            float top = t < 0.2f ? Mathf.Lerp(0.86f, 0.52f, t / 0.2f) : Mathf.Lerp(0.52f, 0.78f, (t - 0.2f) / 0.22f);
            return v <= top;
        }

        private static Color32 Fill(int x, int y, int size, Color32 color, Func<float, float, bool> inside)
        {
            int covered = 0;
            for (int j = 0; j < 3; j++)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (inside((x + (i + 0.5f) / 3f) / size, (y + (j + 0.5f) / 3f) / size)) covered++;
                }
            }
            color.a = (byte)(covered * 255 / 9);
            return color;
        }
    }
}
#endif
