using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MinePrototype.Editor
{
    public static class CraftParts
    {
        public static Transform Group(Transform parent, string name)
        {
            Transform root = new GameObject(name).transform;
            root.SetParent(parent, false);

            return root;
        }

        public static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material, Quaternion? rotation = null) =>
            LocationGeometryBuilder.CreateBox(parent, name, position, size, material, false, rotation);

        public static GameObject MeshPart(Transform parent, string name, Vector3 position, Vector3 size, Quaternion rotation, Mesh mesh, Material material)
        {
            GameObject part = new(name);
            part.transform.SetParent(parent, false);
            part.transform.SetLocalPositionAndRotation(position, rotation);
            part.transform.localScale = size;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;

            return part;
        }

        public static void Bolt(Transform parent, Vector3 position, Vector3 normal, float diameter, Material metal)
        {
            Mesh mesh = CraftMeshBuilder.GetLathe("Hex bolt", new[] { new Vector2(0.42f, -0.5f), new Vector2(0.5f, -0.3f), new Vector2(0.5f, 0.25f), new Vector2(0.42f, 0.5f) }, 6);
            MeshPart(parent, "Hex fastener", position, new Vector3(diameter, diameter * 0.42f, diameter), Quaternion.FromToRotation(Vector3.up, normal), mesh, metal);
        }

        public static void Beam(Transform parent, Vector3 first, Vector3 last, float thickness, Material wood)
        {
            Vector3 delta = last - first;
            Box(parent, "Timber knee brace", (first + last) * 0.5f, new Vector3(thickness, delta.magnitude, thickness), wood, Quaternion.FromToRotation(Vector3.up, delta.normalized));
        }

        public static void Combine(Transform group, string stem)
        {
            MeshFilter[] filters = group.GetComponentsInChildren<MeshFilter>();
            Dictionary<Material, List<CombineInstance>> batches = new();

            foreach (MeshFilter filter in filters)
            {
                Material material = filter.GetComponent<Renderer>().sharedMaterial;

                if (batches.TryGetValue(material, out List<CombineInstance> instances) == false)
                {
                    instances = new List<CombineInstance>();
                    batches.Add(material, instances);
                }

                instances.Add(new CombineInstance { mesh = filter.sharedMesh, transform = group.worldToLocalMatrix * filter.transform.localToWorldMatrix });
            }

            foreach (KeyValuePair<Material, List<CombineInstance>> batch in batches)
            {
                Mesh mesh = new() { name = stem + " " + batch.Key.name, indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(batch.Value.ToArray(), true, true);
                Mesh saved = CraftMeshBuilder.Save(mesh, mesh.name);
                MeshPart(group, batch.Key.name + " details", Vector3.zero, Vector3.one, Quaternion.identity, saved, batch.Key);
            }

            foreach (MeshFilter filter in filters)
                Object.DestroyImmediate(filter.gameObject);
        }

        public static string CurveKey(MineModule module)
        {
            string key = module.name.Replace("(Clone)", "").Trim();

            for (int index = 0; index <= 3; index++)
            {
                Vector3 point = module.transform.InverseTransformPoint(module.EvaluateParameter(index / 3f).position);
                key += "_" + Mathf.RoundToInt(point.x * 100f) + "_" + Mathf.RoundToInt(point.y * 100f) + "_" + Mathf.RoundToInt(point.z * 100f);
            }

            return key;
        }
    }
}
