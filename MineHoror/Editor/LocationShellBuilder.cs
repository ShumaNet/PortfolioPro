using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MinePrototype.Editor
{
    public static class LocationShellBuilder
    {
        private const string MeshFolder = "Assets/_Project/Meshes/Locations";
        private const float RoofClearance = 0.8f;
        private const float TextureScale = 0.25f;

        public static Mesh BuildSurface(LocationBlueprint plan, string name, bool isCeiling, bool isCollision)
        {
            List<Vector3> vertices = new();
            List<Vector2> coordinates = new();
            List<int> triangles = new();

            foreach (Vector2Int cell in plan.Cells)
            {
                float height = isCeiling ? plan.GetHeight(cell.y) - (isCollision ? RoofClearance : 0f) : LocationBlueprint.FloorHeight;
                float firstX = cell.x * LocationBlueprint.CellSize;
                float lastX = firstX + LocationBlueprint.CellSize;
                float firstZ = cell.y * LocationBlueprint.CellSize;
                float lastZ = firstZ + LocationBlueprint.CellSize;
                AppendQuad(vertices, coordinates, triangles, new Vector3(firstX, height, firstZ), new Vector3(firstX, height, lastZ),
                    new Vector3(lastX, height, lastZ), new Vector3(lastX, height, firstZ), isCeiling);

                if (isCeiling == false || plan.HasCell(cell.x, cell.y + 1) == false)
                    continue;

                float nextHeight = plan.GetHeight(cell.y + 1) - (isCollision ? RoofClearance : 0f);

                if (Mathf.Approximately(height, nextHeight))
                    continue;

                AppendQuad(vertices, coordinates, triangles, new Vector3(firstX, height, lastZ), new Vector3(lastX, height, lastZ),
                    new Vector3(lastX, nextHeight, lastZ), new Vector3(firstX, nextHeight, lastZ), false);
            }

            Mesh mesh = new() { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, coordinates);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            string path = MeshFolder + "/" + name + ".asset";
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

        private static void AppendQuad(List<Vector3> vertices, List<Vector2> coordinates, List<int> triangles,
            Vector3 first, Vector3 second, Vector3 third, Vector3 fourth, bool isReversed)
        {
            int index = vertices.Count;
            vertices.AddRange(new[] { first, second, third, fourth });

            foreach (Vector3 point in new[] { first, second, third, fourth })
                coordinates.Add(new Vector2(point.x, point.z + point.y) * TextureScale);

            triangles.AddRange(isReversed
                ? new[] { index, index + 2, index + 1, index, index + 3, index + 2 }
                : new[] { index, index + 1, index + 2, index, index + 2, index + 3 });
        }
    }
}
