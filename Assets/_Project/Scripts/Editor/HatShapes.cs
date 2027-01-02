#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace FlagBandits.Editor
{
    /// <summary>
    /// Simple round test hats, made by turning an outline around the vertical axis. Height 0 is the top of
    /// the head. Real hats come in build step 6 and replace these.
    /// </summary>
    public static class HatShapes
    {
        private const int Sides = 16;

        /// <summary>A straight piece of the outline in metres, with its colour in the palette texture.</summary>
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

        // Outlines run from the underside outward, then up and in to the middle, so all faces point outward.

        /// <summary>A cooking pot worn upside down.</summary>
        public static readonly Piece[] CookingPot =
        {
            new Piece(0.44f, -0.30f, 0.56f, -0.30f, 1),
            new Piece(0.56f, -0.30f, 0.56f, -0.25f, 1),
            new Piece(0.56f, -0.25f, 0.50f, -0.25f, 1),
            new Piece(0.50f, -0.25f, 0.46f, 0.10f, 0),
            new Piece(0.46f, 0.10f, 0.40f, 0.14f, 0),
            new Piece(0.40f, 0.14f, 0.05f, 0.14f, 0),
            new Piece(0.05f, 0.14f, 0.09f, 0.20f, 4),
            new Piece(0.09f, 0.20f, 0.00f, 0.22f, 4)
        };

        public static readonly Piece[] StrawHat =
        {
            new Piece(0.30f, -0.16f, 0.58f, -0.20f, 3),
            new Piece(0.58f, -0.20f, 0.58f, -0.17f, 3),
            new Piece(0.58f, -0.17f, 0.38f, -0.13f, 2),
            new Piece(0.38f, -0.13f, 0.37f, -0.05f, 4),
            new Piece(0.37f, -0.05f, 0.30f, 0.13f, 2),
            new Piece(0.30f, 0.13f, 0.20f, 0.18f, 2),
            new Piece(0.20f, 0.18f, 0.00f, 0.19f, 2)
        };

        public static void Build(Piece[] outline, int paletteColumns, out Vector3[] vertices, out Vector3[] normals, out Vector2[] uvs, out int[] triangles)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();

            foreach (Piece piece in outline)
            {
                Vector2 along = (piece.To - piece.From).normalized;
                var outward = new Vector2(along.y, -along.x);
                var color = new Vector2(
                    (piece.Color % paletteColumns + 0.5f) / paletteColumns,
                    (piece.Color / paletteColumns + 0.5f) / paletteColumns);

                int first = v.Count;
                for (int i = 0; i <= Sides; i++)
                {
                    float angle = i * 2f * Mathf.PI / Sides;
                    var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    Vector3 normal = direction * outward.x + Vector3.up * outward.y;
                    v.Add(direction * piece.From.x + Vector3.up * piece.From.y);
                    v.Add(direction * piece.To.x + Vector3.up * piece.To.y);
                    n.Add(normal);
                    n.Add(normal);
                    uv.Add(color);
                    uv.Add(color);
                }

                for (int i = 0; i < Sides; i++)
                {
                    int from = first + i * 2;
                    // A piece that ends in the middle is a fan of single triangles.
                    if (piece.To.x > 0f) t.AddRange(new[] { from, from + 1, from + 3 });
                    t.AddRange(new[] { from, from + 3, from + 2 });
                }
            }

            vertices = v.ToArray();
            normals = n.ToArray();
            uvs = uv.ToArray();
            triangles = t.ToArray();
        }
    }
}
#endif
