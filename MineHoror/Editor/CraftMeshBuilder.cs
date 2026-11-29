using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MinePrototype.Editor
{
    public static class CraftMeshBuilder
    {
        public const string Folder = "Assets/_Project/Meshes/Crafted";

        public static Mesh GetLathe(string name, Vector2[] profile, int sides, bool hollow = false)
        {
            string path = Folder + "/" + name + ".asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);

            if (existing != null)
                return existing;

            List<Vector3> vertices = new();
            List<Vector2> uv = new();
            List<int> indices = new();

            for (int segment = 0; segment < sides; segment++)
            {
                float first = segment * Mathf.PI * 2f / sides;
                float last = (segment + 1) * Mathf.PI * 2f / sides;

                for (int row = 0; row < profile.Length - 1; row++)
                    Quad(vertices, uv, indices, Point(profile[row], first), Point(profile[row + 1], first), Point(profile[row + 1], last), Point(profile[row], last));

                if (hollow == false)
                {
                    Triangle(vertices, uv, indices, new Vector3(0f, profile[0].y, 0f), Point(profile[0], first), Point(profile[0], last));
                    Triangle(vertices, uv, indices, new Vector3(0f, profile[^1].y, 0f), Point(profile[^1], last), Point(profile[^1], first));
                }
            }

            Mesh mesh = new() { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            return Save(mesh, name);
        }

        public static Mesh Save(Mesh mesh, string name)
        {
            if (AssetDatabase.IsValidFolder(Folder) == false)
                AssetDatabase.CreateFolder("Assets/_Project/Meshes", "Crafted");

            string path = Folder + "/" + name + ".asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);

            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);

                return existing;
            }

            AssetDatabase.CreateAsset(mesh, path);

            return mesh;
        }

        public static void Quad(List<Vector3> vertices, List<Vector2> uv, List<int> indices, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int start = vertices.Count;
            vertices.AddRange(new[] { a, b, c, d });
            uv.AddRange(new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up });
            indices.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
        }

        private static Vector3 Point(Vector2 profile, float angle) =>
            new(Mathf.Cos(angle) * profile.x, profile.y, Mathf.Sin(angle) * profile.x);

        private static void Triangle(List<Vector3> vertices, List<Vector2> uv, List<int> indices, Vector3 a, Vector3 b, Vector3 c)
        {
            int start = vertices.Count;
            vertices.AddRange(new[] { a, b, c });
            uv.AddRange(new[] { Vector2.zero, Vector2.right, Vector2.up });
            indices.AddRange(new[] { start, start + 1, start + 2 });
        }
    }
}
