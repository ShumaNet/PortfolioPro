using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MinePrototype.Editor
{
    public static class TunnelShellBuilder
    {
        private const string MeshFolder = "Assets/_Project/Meshes";
        private const int CornerCount = 4;
        private const int RingVertexCount = CornerCount * 2;
        private const float FloorHeight = -0.05f;
        private const float ShellThickness = 0.5f;
        private const float JoinOverlap = 0.025f;

        public static Mesh Build(MineModule module, bool isCollision = false)
        {
            float width = isCollision ? MineModule.CollisionWidth : MineModule.TunnelWidth;
            float height = isCollision ? MineModule.CollisionHeight : MineModule.TunnelHeight;
            Vector3[] vertices = new Vector3[(MineModule.GeometrySteps + 1) * RingVertexCount];
            Vector2[] coordinates = new Vector2[vertices.Length];
            Vector3[] normals = new Vector3[vertices.Length];
            float textureRepeats = Mathf.Ceil(module.Length * 0.25f);
            List<int> wallTriangles = new();
            List<int> floorTriangles = new();

            for (int ring = 0; ring <= MineModule.GeometrySteps; ring++)
            {
                Pose worldPose = module.EvaluateParameter((float)ring / MineModule.GeometrySteps);
                Vector3 position = module.transform.InverseTransformPoint(worldPose.position);
                Quaternion rotation = Quaternion.Inverse(module.transform.rotation) * worldPose.rotation;

                if (ring == 0)
                    position -= JoinOverlap * (rotation * Vector3.forward);
                else if (ring == MineModule.GeometrySteps)
                    position += JoinOverlap * (rotation * Vector3.forward);

                for (int layer = 0; layer < 2; layer++)
                {
                    float expansion = layer * ShellThickness;
                    float halfWidth = width * 0.5f + expansion;
                    float bottom = FloorHeight - expansion;
                    float top = height + expansion;
                    Vector3[] corners = { new(-halfWidth, bottom, 0f), new(halfWidth, bottom, 0f), new(halfWidth, top, 0f), new(-halfWidth, top, 0f) };

                    for (int corner = 0; corner < CornerCount; corner++)
                    {
                        int index = ring * RingVertexCount + layer * CornerCount + corner;
                        vertices[index] = position + rotation * corners[corner];
                        Vector3 inward = new(corner == 0 || corner == 3 ? 1f : -1f, corner < 2 ? 1f : -1f, 0f);
                        normals[index] = rotation * (layer == 0 ? inward.normalized : -inward.normalized);
                        coordinates[index] = new Vector2(corner * 2f, (float)ring / MineModule.GeometrySteps * textureRepeats);
                    }
                }
            }

            for (int ring = 0; ring < MineModule.GeometrySteps; ring++)
            {
                for (int corner = 0; corner < CornerCount; corner++)
                {
                    int next = (corner + 1) % CornerCount;
                    int first = ring * RingVertexCount + corner;
                    int second = ring * RingVertexCount + next;
                    List<int> triangles = corner == 0 ? floorTriangles : wallTriangles;
                    AddQuad(triangles, first, second, second + RingVertexCount, first + RingVertexCount);
                    AddQuad(triangles, first + CornerCount, first + RingVertexCount + CornerCount,
                        second + RingVertexCount + CornerCount, second + CornerCount);
                }
            }

            for (int corner = 0; corner < CornerCount; corner++)
            {
                int next = (corner + 1) % CornerCount;
                int end = MineModule.GeometrySteps * RingVertexCount;
                AddQuad(wallTriangles, corner, corner + CornerCount, next + CornerCount, next);
                AddQuad(wallTriangles, end + corner, end + next, end + next + CornerCount, end + corner + CornerCount);
            }

            if (AssetDatabase.IsValidFolder(MeshFolder) == false)
                AssetDatabase.CreateFolder("Assets/_Project", "Meshes");

            string suffix = isCollision ? "CollisionShell" : "Shell";
            string path = MeshFolder + "/" + module.name + suffix + ".asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;

            if (isNew)
                mesh = new Mesh { name = module.name + " " + suffix };

            mesh.Clear();
            mesh.vertices = vertices;
            mesh.uv = coordinates;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(wallTriangles, 0);
            mesh.SetTriangles(floorTriangles, 1);
            mesh.normals = normals;
            mesh.RecalculateBounds();

            if (isNew)
                AssetDatabase.CreateAsset(mesh, path);
            else
                EditorUtility.SetDirty(mesh);

            return mesh;
        }

        private static void AddQuad(List<int> triangles, int first, int second, int third, int fourth)
        {
            triangles.Add(first);
            triangles.Add(third);
            triangles.Add(second);
            triangles.Add(first);
            triangles.Add(fourth);
            triangles.Add(third);
        }
    }
}
