using System;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace MinePrototype.Editor
{
    [ScriptedImporter(1, "minekit")]
    public sealed class MineKitImporter : ScriptedImporter
    {
        [Serializable]
        private sealed class Kit
        {
            public Part[] parts;
        }

        [Serializable]
        private sealed class Part
        {
            public string name;
            public Surface[] meshes;
        }

        [Serializable]
        private sealed class Surface
        {
            public string name;
            public string material;
            public float[] vertices;
            public float[] normals;
            public float[] uv;
            public float[] uv2;
            public int[] triangles;
        }

        public override void OnImportAsset(AssetImportContext context)
        {
            Kit kit = JsonUtility.FromJson<Kit>(File.ReadAllText(context.assetPath));
            GameObject root = new(Path.GetFileNameWithoutExtension(context.assetPath));
            context.AddObjectToAsset("MineKit", root);
            context.SetMainObject(root);

            foreach (Part part in kit.parts)
            {
                GameObject group = new(part.name);
                group.transform.SetParent(root.transform, false);

                foreach (Surface surface in part.meshes)
                {
                    int count = surface.vertices.Length / 3;
                    Vector3[] vertices = new Vector3[count];
                    Vector3[] normals = new Vector3[count];
                    Vector2[] uv = new Vector2[count];

                    for (int index = 0; index < count; index++)
                    {
                        vertices[index] = new Vector3(surface.vertices[index * 3], surface.vertices[index * 3 + 1], surface.vertices[index * 3 + 2]);
                        normals[index] = new Vector3(surface.normals[index * 3], surface.normals[index * 3 + 1], surface.normals[index * 3 + 2]);
                        uv[index] = new Vector2(surface.uv[index * 2], surface.uv[index * 2 + 1]);
                    }

                    Mesh mesh = new() { name = surface.name, indexFormat = IndexFormat.UInt32, vertices = vertices, normals = normals, uv = uv, triangles = surface.triangles };

                    if (surface.uv2 != null && surface.uv2.Length == count * 2)
                    {
                        Vector2[] pathData = new Vector2[count];

                        for (int index = 0; index < count; index++)
                            pathData[index] = new Vector2(surface.uv2[index * 2], surface.uv2[index * 2 + 1]);

                        mesh.uv2 = pathData;
                    }

                    mesh.RecalculateBounds();
                    mesh.RecalculateTangents();
                    context.AddObjectToAsset(surface.name, mesh);
                    Material material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/" + surface.material + ".mat");
                    context.DependsOnSourceAsset(AssetDatabase.GetAssetPath(material));
                    CraftParts.MeshPart(group.transform, surface.material, Vector3.zero, Vector3.one, Quaternion.identity, mesh, material);
                }
            }
        }
    }
}
