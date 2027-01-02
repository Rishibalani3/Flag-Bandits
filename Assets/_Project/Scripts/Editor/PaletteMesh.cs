#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;

namespace FlagBandits.Editor
{
    /// <summary>
    /// Puts many blockout parts with different colors into one mesh with one material, so they cost one draw call.
    /// Every part points at its own pixel of a tiny palette texture. The colors come from the blockout materials.
    /// </summary>
    public class PaletteMesh
    {
        private const string MaterialsDir = "Assets/_Project/Materials/Blockout";
        private const string MaterialPath = MaterialsDir + "/M_Palette.mat";
        private const string TexturePath = MaterialsDir + "/T_Palette.asset";
        // Add new ones at the end: saved meshes point at a color by its place in this list.
        private static readonly string[] ColorMaterials =
        {
            "M_Ground", "M_Sand", "M_Wall", "M_Roof", "M_Cover", "M_Wood", "M_Interact", "M_Signal", "M_Buggy"
        };

        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<int> triangles = new List<int>();

        public static bool HasColor(Material material) => material != null && Array.IndexOf(ColorMaterials, material.name) >= 0;

        public void AddBox(Vector3 center, Vector3 size, Material color)
        {
            Add(Resources.GetBuiltinResource<Mesh>("Cube.fbx"), Matrix4x4.TRS(center, Quaternion.identity, size), color);
        }

        public void AddCylinder(Vector3 center, Quaternion rotation, Vector3 scale, Material color)
        {
            Add(Resources.GetBuiltinResource<Mesh>("Cylinder.fbx"), Matrix4x4.TRS(center, rotation, scale), color);
        }

        public void Add(Mesh part, Matrix4x4 placement, Material color)
        {
            int index = Array.IndexOf(ColorMaterials, color.name);
            if (index < 0) Debug.LogError($"[PaletteMesh] {color.name} is not in the palette.");
            Add(part, placement, new Vector2((index + 0.5f) / ColorMaterials.Length, 0.5f));
        }

        /// <summary>For a mesh that keeps its own material, such as the team colors.</summary>
        public void AddUncolored(Mesh part, Matrix4x4 placement) => Add(part, placement, Vector2.zero);

        private void Add(Mesh part, Matrix4x4 placement, Vector2 uv)
        {
            Matrix4x4 normalMatrix = placement.inverse.transpose;
            int first = vertices.Count;
            foreach (Vector3 vertex in part.vertices)
            {
                vertices.Add(placement.MultiplyPoint3x4(vertex));
                uvs.Add(uv);
            }
            foreach (Vector3 normal in part.normals) normals.Add(normalMatrix.MultiplyVector(normal).normalized);
            foreach (int corner in part.triangles) triangles.Add(first + corner);
        }

        /// <summary>Saves the mesh. An existing file keeps its identity, so prefabs and scenes don't lose it.</summary>
        public Mesh Save(string path)
        {
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            mesh.Clear();
            mesh.name = Path.GetFileNameWithoutExtension(path);
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>The one material of all palette meshes. Repaints the palette from the blockout materials.</summary>
        public static Material LoadMaterial()
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
            if (texture == null || texture.width != ColorMaterials.Length)
            {
                AssetDatabase.DeleteAsset(TexturePath);
                texture = new Texture2D(ColorMaterials.Length, 1, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                AssetDatabase.CreateAsset(texture, TexturePath);
            }
            for (int i = 0; i < ColorMaterials.Length; i++)
            {
                var source = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/{ColorMaterials[i]}.mat");
                if (source != null) texture.SetPixel(i, 0, source.GetColor("_BaseColor"));
            }
            texture.Apply();
            EditorUtility.SetDirty(texture);

            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/M_Ground.mat"));
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BaseMap", texture);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
#endif
