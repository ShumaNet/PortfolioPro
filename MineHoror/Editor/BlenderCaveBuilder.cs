using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MinePrototype.Editor
{
    public static class BlenderCaveBuilder
    {
        public const string ExportPath = "Assets/_Project/Art/Blender/Exports/Caves.minekit";
        public const string LayoutPath = "Assets/_Project/Art/Blender/Exports/CaveLayout.json";
        public const string SourceFolder = "Assets/_Project/EditorData/CaveModelSources";
        public const string VisualName = "Blender cave visuals";
        private const string MeshFolder = "Assets/_Project/Meshes/Caves";
        private const string RoughRestCase = "TurnRight";
        private const float PositionKeyScale = 10000f;
        private static readonly HashSet<string> s_legacySurfaces = new()
        {
            "Continuous closed tunnel shell", "Rough wall rock", "Rough roof rock", "Roof coverage rock",
            "Seam transition rock", "Seam roof bridge rock", "Decorative rubble - no collider",
            "Continuous floor", "Continuous ceiling", "Closed rock backing", "Decorative wall rock", "Decorative roof rock"
        };

        [Serializable]
        public sealed class Layout
        {
            public CaveCase[] cases;
        }

        [Serializable]
        public sealed class CaveCase
        {
            public string name;
            public float[] controls;
            public int lengthCells;
            public float[] heights;
            public Vector2Int[] cells;
        }

        [MenuItem("Mine Prototype/Models/Refresh Blender Caves And Bake")]
        public static void RefreshAssets() =>
            RefreshSources(false);

        public static void RefreshSources(bool refreshEquipment)
        {
            AssetDatabase.ImportAsset(ExportPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(LayoutPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(RoughTurnStudyBuilder.ExportPath, ImportAssetOptions.ForceUpdate);

            if (File.Exists(ExpandedLocationBuilder.ExportPath))
            {
                AssetDatabase.ImportAsset(ExpandedLocationBuilder.ExportPath, ImportAssetOptions.ForceUpdate);
                AssetDatabase.ImportAsset(ExpandedLocationBuilder.LayoutPath, ImportAssetOptions.ForceUpdate);
            }

            if (refreshEquipment)
                AssetDatabase.ImportAsset(BlenderKitBuilder.ExportPath, ImportAssetOptions.ForceUpdate);

            foreach (string guid in AssetDatabase.FindAssets("t:ModelBakeRecipe", new[] { ModelBakeBuilder.SourceFolder }))
            {
                ModelBakeRecipe recipe = AssetDatabase.LoadAssetAtPath<ModelBakeRecipe>(AssetDatabase.GUIDToAssetPath(guid));

                if (recipe.Baked.GetComponent<MineModule>() == null)
                    continue;

                string relative = AssetDatabase.GetAssetPath(recipe.Baked).Substring("Assets/_Project/Prefabs/".Length);
                string path = SourceFolder + "/" + relative;
                RefreshSource(AssetDatabase.GetAssetPath(recipe.Source), path, refreshEquipment);
                recipe.Source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                EditorUtility.SetDirty(recipe);
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { BlenderKitBuilder.SourceFolder + "/SceneModules" }))
            {
                string previous = AssetDatabase.GUIDToAssetPath(guid);
                RefreshSource(previous, SourceFolder + "/SceneModules/" + Path.GetFileName(previous), refreshEquipment);
            }

            ModelBakeBuilder.BakeAll();
        }

        public static void Apply(GameObject root)
        {
            MineModule module = root.GetComponent<MineModule>();
            GameObject kit = AssetDatabase.LoadAssetAtPath<GameObject>(ExportPath);

            if (module == null || kit == null || root.transform.Find(VisualName) != null)
                return;

            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (s_legacySurfaces.Contains(filter.name) == false)
                    continue;

                Component[] components = filter.GetComponents<Component>();

                if (components.Length == 3 && filter.transform.childCount == 0)
                    Object.DestroyImmediate(filter.gameObject);
                else
                {
                    Object.DestroyImmediate(filter.GetComponent<MeshRenderer>());
                    Object.DestroyImmediate(filter);
                }
            }

            bool isTunnel = module.GetComponent<MineLocation>() == null;
            GameObject roughKit = isTunnel ? AssetDatabase.LoadAssetAtPath<GameObject>(RoughTurnStudyBuilder.ExportPath) : null;
            GameObject locationKit = isTunnel == false ? AssetDatabase.LoadAssetAtPath<GameObject>(ExpandedLocationBuilder.ExportPath) : null;
            string name = roughKit != null ? RoughRestCase : GetCaseName(module);

            if (roughKit != null)
                kit = roughKit;

            if (locationKit != null)
                kit = locationKit;

            Layout layouts = locationKit != null
                ? JsonUtility.FromJson<Layout>(AssetDatabase.LoadAssetAtPath<TextAsset>(ExpandedLocationBuilder.LayoutPath).text)
                : LoadLayout();
            CaveCase layout = layouts.cases.First(item => item.name == name);
            Transform group = CraftParts.Group(root.transform, VisualName);
            Transform sourceRoot = kit.transform.Find(name);
            Dictionary<Vector3Int, (Vector3 Position, float Parameter)> sharedVertices = GetSharedVertices(sourceRoot);

            foreach (MeshFilter source in sourceRoot.GetComponentsInChildren<MeshFilter>())
            {
                Mesh mesh = source.sharedMesh;

                if (layout.lengthCells == 0)
                    mesh = Deform(module, layout, mesh, sharedVertices);

                CraftParts.MeshPart(group, source.name, Vector3.zero, Vector3.one, Quaternion.identity, mesh, source.GetComponent<MeshRenderer>().sharedMaterial);
            }
        }

        public static void Remove(GameObject root)
        {
            Transform group = root.transform.Find(VisualName);

            if (group != null)
                Object.DestroyImmediate(group.gameObject);
        }

        public static Layout LoadLayout() =>
            JsonUtility.FromJson<Layout>(AssetDatabase.LoadAssetAtPath<TextAsset>(LayoutPath).text);

        public static string GetCaseName(MineModule module)
        {
            MineLocation location = module.GetComponent<MineLocation>();

            if (location != null)
                return location.Kind switch { MineLocationKind.Warehouse => "MiningWarehouse", MineLocationKind.Workshop => "AbandonedWorkshop", _ => "ExtractionHall" };

            float horizontal = module.transform.InverseTransformPoint(module.EvaluateParameter(1f).position).x;

            return horizontal < -0.1f ? "TurnLeft" : horizontal > 0.1f ? "TurnRight" : "Straight";
        }

        public static Pose EvaluateRest(CaveCase layout, float parameter)
        {
            Vector3[] points = new Vector3[4];

            for (int index = 0; index < 4; index++)
                points[index] = new Vector3(layout.controls[index * 3], layout.controls[index * 3 + 1], layout.controls[index * 3 + 2]);

            float inverse = 1f - parameter;
            Vector3 position = inverse * inverse * inverse * points[0] + 3f * inverse * inverse * parameter * points[1] +
                3f * inverse * parameter * parameter * points[2] + parameter * parameter * parameter * points[3];
            Vector3 tangent = 3f * inverse * inverse * (points[1] - points[0]) + 6f * inverse * parameter * (points[2] - points[1]) +
                3f * parameter * parameter * (points[3] - points[2]);

            return new Pose(position, Quaternion.LookRotation(tangent));
        }

        private static void RefreshSource(string previous, string path, bool refreshEquipment)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.Refresh();
            GameObject source = PrefabUtility.LoadPrefabContents(AssetDatabase.LoadAssetAtPath<GameObject>(path) != null ? path : previous);

            try
            {
                if (refreshEquipment)
                {
                    BlenderKitBuilder.Remove(source);
                    BlenderKitBuilder.Apply(source);
                }

                Remove(source);
                Apply(source);
                PrefabUtility.SaveAsPrefabAsset(source, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(source);
            }
        }

        private static Dictionary<Vector3Int, (Vector3 Position, float Parameter)> GetSharedVertices(Transform source)
        {
            Dictionary<Vector3Int, (Vector3 Position, float Parameter)> sharedVertices = new();

            foreach (MeshFilter filter in source.GetComponentsInChildren<MeshFilter>())
            {
                Vector3[] vertices = filter.sharedMesh.vertices;
                Vector2[] parameters = filter.sharedMesh.uv2;

                for (int index = 0; index < vertices.Length; index++)
                {
                    Vector3Int positionKey = Vector3Int.RoundToInt(vertices[index] * PositionKeyScale);
                    sharedVertices.TryAdd(positionKey, (vertices[index], parameters[index].x));
                }
            }

            return sharedVertices;
        }

        private static Mesh Deform(MineModule module, CaveCase layout, Mesh source,
            Dictionary<Vector3Int, (Vector3 Position, float Parameter)> sharedVertices)
        {
            Mesh mesh = Object.Instantiate(source);
            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;

            for (int index = 0; index < vertices.Length; index++)
            {
                Vector3Int positionKey = Vector3Int.RoundToInt(vertices[index] * PositionKeyScale);
                (Vector3 position, float parameter) = sharedVertices[positionKey];
                Pose rest = EvaluateRest(layout, parameter);
                Pose world = module.EvaluateParameter(parameter);
                Quaternion rotation = Quaternion.Inverse(module.transform.rotation) * world.rotation;
                Vector3 local = Quaternion.Inverse(rest.rotation) * (position - rest.position);
                vertices[index] = module.transform.InverseTransformPoint(world.position) + rotation * local;
                normals[index] = rotation * Quaternion.Inverse(rest.rotation) * normals[index];
            }

            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            Directory.CreateDirectory(MeshFolder);
            AssetDatabase.Refresh();
            string path = MeshFolder + "/" + CraftParts.CurveKey(module) + " " + source.name + ".asset";
            Mesh saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);

            if (saved == null)
            {
                AssetDatabase.CreateAsset(mesh, path);

                return mesh;
            }

            EditorUtility.CopySerialized(mesh, saved);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(saved);

            return saved;
        }
    }
}
