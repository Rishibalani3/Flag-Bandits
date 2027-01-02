#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlagBandits.Editor
{
    /// <summary>
    /// PLACEHOLDER hats made from turned outlines, spikes and boxes. Height 0 is the top of the head and
    /// forward is +Z. Real hats come in build step 6 and replace these. Keep them inside the limits of
    /// SHOP_ECONOMY.md section 4.2: at most 0.25 m up, 0.6 m from the middle and 500 triangles.
    /// </summary>
    public static class HatShapes
    {
        private const int Sides = 16;

        // Positions in the palette texture, see CosmeticsSetup.Palette.
        private const int Steel = 0, DarkSteel = 1, Straw = 2, DarkStraw = 3, Wood = 4, White = 5, Charcoal = 6,
            Gold = 7, DarkGold = 8, Purple = 9, Green = 10, Leather = 11, DarkGreen = 13, Yellow = 14;

        /// <summary>A straight piece of an outline in metres, with its colour in the palette texture.</summary>
        public struct Piece
        {
            public Vector2 From; // x = distance from the middle, y = height
            public Vector2 To;
            public int Color;

            public Piece(float fromRadius, float fromHeight, float toRadius, float toHeight, int color)
            {
                From = new Vector2(fromRadius, fromHeight);
                To = new Vector2(toRadius, toHeight);
                Color = color;
            }
        }

        /// <summary>Collects the triangles of one hat. All faces point outward.</summary>
        public class Shape
        {
            private readonly int paletteColumns;
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector3> normals = new List<Vector3>();
            private readonly List<Vector2> uvs = new List<Vector2>();
            private readonly List<int> triangles = new List<int>();

            public Shape(int paletteColumns)
            {
                this.paletteColumns = paletteColumns;
            }

            /// <summary>
            /// Turns an outline around the vertical axis. Outlines run from the underside outward, then up
            /// and in. Angle 90 is the front.
            /// </summary>
            public void Turn(Piece[] outline, float fromDegrees = 0f, float degrees = 360f)
            {
                Turn(_ => outline, Sides, fromDegrees, degrees);
            }

            /// <param name="outlineAt">The outline at an angle in radians, for brims that are not round.</param>
            public void Turn(Func<float, Piece[]> outlineAt, int sides, float fromDegrees = 0f, float degrees = 360f)
            {
                int pieces = outlineAt(0f).Length;
                for (int p = 0; p < pieces; p++)
                {
                    int first = vertices.Count;
                    for (int i = 0; i <= sides; i++)
                    {
                        float angle = (fromDegrees + degrees * i / sides) * Mathf.Deg2Rad;
                        Piece piece = outlineAt(angle)[p];
                        Vector2 along = (piece.To - piece.From).normalized;
                        var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                        Vector3 normal = direction * along.y + Vector3.up * -along.x;
                        vertices.Add(direction * piece.From.x + Vector3.up * piece.From.y);
                        vertices.Add(direction * piece.To.x + Vector3.up * piece.To.y);
                        normals.Add(normal);
                        normals.Add(normal);
                        uvs.Add(Swatch(piece.Color));
                        uvs.Add(Swatch(piece.Color));
                    }

                    bool endsInMiddle = outlineAt(0f)[p].To.x <= 0f;
                    for (int i = 0; i < sides; i++)
                    {
                        int from = first + i * 2;
                        // A piece that ends in the middle is a fan of single triangles.
                        if (!endsInMiddle) triangles.AddRange(new[] { from, from + 1, from + 3 });
                        triangles.AddRange(new[] { from, from + 3, from + 2 });
                    }
                }
            }

            /// <summary>A pointed cone, open underneath.</summary>
            public void Spike(Vector3 foot, Vector3 tip, float radius, int color, int sides = 5)
            {
                Vector3 axis = (tip - foot).normalized;
                Vector3 side = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                Vector3 other = Vector3.Cross(axis, side);
                for (int i = 0; i < sides; i++)
                {
                    float a = i * 2f * Mathf.PI / sides;
                    float b = (i + 1) * 2f * Mathf.PI / sides;
                    Vector3 from = foot + (side * Mathf.Cos(a) + other * Mathf.Sin(a)) * radius;
                    Vector3 to = foot + (side * Mathf.Cos(b) + other * Mathf.Sin(b)) * radius;
                    Triangle(from, to, tip, (from + to) * 0.5f - foot, color);
                }
            }

            /// <summary>A box that faces away from the middle of the head.</summary>
            public void Box(Vector3 center, Vector3 size, int color)
            {
                var flat = new Vector3(center.x, 0f, center.z);
                Quaternion turn = flat.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(flat) : Quaternion.identity;
                Vector3[] axes = { turn * Vector3.right * (size.x * 0.5f), Vector3.up * (size.y * 0.5f), turn * Vector3.forward * (size.z * 0.5f) };
                for (int axis = 0; axis < 3; axis++)
                {
                    Vector3 u = axes[(axis + 1) % 3];
                    Vector3 v = axes[(axis + 2) % 3];
                    foreach (float direction in new[] { -1f, 1f })
                    {
                        Vector3 out_ = axes[axis] * direction;
                        Vector3 middle = center + out_;
                        Triangle(middle - u - v, middle + u - v, middle + u + v, out_, color);
                        Triangle(middle - u - v, middle + u + v, middle - u + v, out_, color);
                    }
                }
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                return mesh;
            }

            private void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, int color)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(normal, outward) < 0f)
                {
                    (b, c) = (c, b);
                    normal = -normal;
                }
                normal.Normalize();
                foreach (Vector3 corner in new[] { a, b, c })
                {
                    triangles.Add(vertices.Count);
                    vertices.Add(corner);
                    normals.Add(normal);
                    uvs.Add(Swatch(color));
                }
            }

            private Vector2 Swatch(int color)
            {
                return new Vector2((color % paletteColumns + 0.5f) / paletteColumns, (color / paletteColumns + 0.5f) / paletteColumns);
            }
        }

        private static Vector3 Around(float degrees, float radius, float height)
        {
            float angle = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
        }

        // A ring with thickness, so its inside shows from above.
        private static Piece[] Band(float inner, float outer, float low, float high, int color)
        {
            return new[]
            {
                new Piece(inner, low, outer, low, color),
                new Piece(outer, low, outer, high, color),
                new Piece(outer, high, inner, high, color),
                new Piece(inner, high, inner, low, color)
            };
        }

        /// <summary>A cooking pot worn upside down.</summary>
        public static void CookingPot(Shape shape)
        {
            shape.Turn(new[]
            {
                new Piece(0.44f, -0.30f, 0.56f, -0.30f, DarkSteel),
                new Piece(0.56f, -0.30f, 0.56f, -0.25f, DarkSteel),
                new Piece(0.56f, -0.25f, 0.50f, -0.25f, DarkSteel),
                new Piece(0.50f, -0.25f, 0.46f, 0.10f, Steel),
                new Piece(0.46f, 0.10f, 0.40f, 0.14f, Steel),
                new Piece(0.40f, 0.14f, 0.05f, 0.14f, Steel),
                new Piece(0.05f, 0.14f, 0.09f, 0.20f, Wood),
                new Piece(0.09f, 0.20f, 0.00f, 0.22f, Wood)
            });
        }

        public static void StrawHat(Shape shape)
        {
            shape.Turn(new[]
            {
                new Piece(0.30f, -0.16f, 0.58f, -0.20f, DarkStraw),
                new Piece(0.58f, -0.20f, 0.58f, -0.17f, DarkStraw),
                new Piece(0.58f, -0.17f, 0.38f, -0.13f, Straw),
                new Piece(0.38f, -0.13f, 0.37f, -0.05f, Wood),
                new Piece(0.37f, -0.05f, 0.30f, 0.13f, Straw),
                new Piece(0.30f, 0.13f, 0.20f, 0.18f, Straw),
                new Piece(0.20f, 0.18f, 0.00f, 0.19f, Straw)
            });
        }

        public static void PaperCrown(Shape shape)
        {
            shape.Turn(Band(0.38f, 0.42f, -0.13f, 0.02f, Yellow));
            for (int i = 0; i < 6; i++) shape.Spike(Around(90f + i * 60f, 0.40f, 0.02f), Around(90f + i * 60f, 0.42f, 0.20f), 0.10f, Yellow, 4);
        }

        public static void RaccoonMask(Shape shape)
        {
            shape.Turn(Band(0.50f, 0.54f, -0.56f, -0.37f, Charcoal), -10f, 200f);
            shape.Turn(Band(0.48f, 0.54f, -0.37f, -0.32f, White), -10f, 200f);
            foreach (float side in new[] { -1f, 1f })
            {
                shape.Box(Around(90f + side * 24f, 0.545f, -0.46f), new Vector3(0.11f, 0.07f, 0.03f), White);
                shape.Spike(new Vector3(side * 0.26f, -0.11f, 0.05f), new Vector3(side * 0.36f, 0.16f, 0.05f), 0.13f, DarkSteel);
            }
        }

        public static void MinerHelmet(Shape shape)
        {
            shape.Turn(new[]
            {
                new Piece(0.40f, -0.20f, 0.54f, -0.22f, DarkGold),
                new Piece(0.54f, -0.22f, 0.54f, -0.18f, DarkGold),
                new Piece(0.54f, -0.18f, 0.46f, -0.16f, Yellow),
                new Piece(0.46f, -0.16f, 0.44f, 0.02f, Yellow),
                new Piece(0.44f, 0.02f, 0.34f, 0.14f, Yellow),
                new Piece(0.34f, 0.14f, 0.18f, 0.19f, Yellow),
                new Piece(0.18f, 0.19f, 0.00f, 0.20f, Yellow)
            });
            shape.Box(new Vector3(0f, -0.04f, 0.47f), new Vector3(0.18f, 0.14f, 0.10f), Charcoal);
            shape.Box(new Vector3(0f, -0.04f, 0.53f), new Vector3(0.12f, 0.09f, 0.03f), White);
        }

        public static void GoldenFoxMask(Shape shape)
        {
            shape.Turn(Band(0.50f, 0.54f, -0.55f, -0.34f, Gold), -10f, 200f);
            shape.Turn(Band(0.50f, 0.545f, -0.60f, -0.55f, DarkGold), 20f, 140f);
            shape.Spike(new Vector3(0f, -0.52f, 0.50f), new Vector3(0f, -0.55f, 0.59f), 0.09f, White);
            foreach (float side in new[] { -1f, 1f })
            {
                shape.Box(Around(90f + side * 24f, 0.545f, -0.44f), new Vector3(0.10f, 0.05f, 0.03f), Charcoal);
                shape.Spike(new Vector3(side * 0.26f, -0.11f, 0f), new Vector3(side * 0.37f, 0.22f, 0f), 0.15f, Gold);
                shape.Spike(new Vector3(side * 0.27f, -0.07f, 0.07f), new Vector3(side * 0.36f, 0.17f, 0.05f), 0.08f, DarkGold);
            }
        }

        public static void OutlawHat(Shape shape)
        {
            shape.Turn(new[]
            {
                new Piece(0.34f, -0.17f, 0.58f, -0.17f, Leather),
                new Piece(0.58f, -0.17f, 0.58f, -0.13f, Leather),
                new Piece(0.58f, -0.13f, 0.39f, -0.14f, Leather),
                new Piece(0.39f, -0.14f, 0.37f, -0.06f, Charcoal),
                new Piece(0.37f, -0.06f, 0.31f, 0.18f, Leather),
                new Piece(0.31f, 0.18f, 0.20f, 0.21f, Leather),
                new Piece(0.20f, 0.21f, 0.00f, 0.14f, Leather)
            });
        }

        public static void PirateTricorn(Shape shape)
        {
            shape.Turn(new[]
            {
                new Piece(0.36f, -0.14f, 0.34f, 0.06f, Charcoal),
                new Piece(0.34f, 0.06f, 0.24f, 0.14f, Charcoal),
                new Piece(0.24f, 0.14f, 0.00f, 0.15f, Charcoal)
            });
            shape.Turn(angle =>
            {
                // 1 at the three corners, where the brim sticks out flat; 0 between them, where it is turned up.
                float corner = (Mathf.Cos(3f * (angle - Mathf.PI * 0.5f)) + 1f) * 0.5f;
                corner *= corner;
                float radius = 0.44f + 0.15f * corner;
                float height = 0.07f - 0.19f * corner;
                return new[]
                {
                    new Piece(0.34f, -0.16f, radius, height - 0.025f, Charcoal),
                    new Piece(radius, height - 0.025f, radius, height + 0.02f, Gold),
                    new Piece(radius, height + 0.02f, 0.34f, -0.11f, Charcoal)
                };
            }, 24);
        }

        public static void DragonHorns(Shape shape)
        {
            shape.Turn(Band(0.43f, 0.47f, -0.25f, -0.18f, DarkGreen));
            foreach (float side in new[] { -1f, 1f })
            {
                shape.Spike(new Vector3(side * 0.38f, -0.20f, 0.02f), new Vector3(side * 0.53f, 0.09f, 0f), 0.12f, Green, 6);
                shape.Spike(new Vector3(side * 0.47f, -0.01f, 0.01f), new Vector3(side * 0.44f, 0.23f, -0.07f), 0.065f, Green, 6);
            }
            foreach (float z in new[] { 0.20f, 0f, -0.20f })
            {
                float top = -0.5f + Mathf.Sqrt(0.25f - z * z); // the round top of the head
                shape.Spike(new Vector3(0f, top - 0.03f, z), new Vector3(0f, top + 0.15f, z - 0.05f), 0.08f, Green, 4);
            }
        }

        public static void BanditKingCrown(Shape shape)
        {
            shape.Turn(Band(0.40f, 0.47f, -0.20f, -0.15f, DarkGold));
            shape.Turn(Band(0.40f, 0.45f, -0.15f, 0.02f, Gold));
            for (int i = 0; i < 5; i++)
            {
                float degrees = 90f + i * 72f;
                shape.Spike(Around(degrees, 0.43f, 0.02f), Around(degrees, 0.48f, 0.22f), 0.11f, Gold);
                shape.Box(Around(degrees, 0.455f, -0.065f), new Vector3(0.09f, 0.09f, 0.03f), Purple);
            }
        }
    }
}
#endif
