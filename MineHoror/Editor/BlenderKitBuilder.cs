using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MinePrototype.Editor
{
    public static class BlenderKitBuilder
    {
        public const string ExportPath = "Assets/_Project/Art/Blender/Exports/MineKit.minekit";
        public const string SourceFolder = "Assets/_Project/EditorData/BlenderModelSources";
        public const string VisualName = "Blender kit visuals";

        [MenuItem("Mine Prototype/Models/Refresh Blender Kit And Bake")]
        public static void RefreshAssets()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(BlenderCaveBuilder.ExportPath) != null)
            {
                BlenderCaveBuilder.RefreshSources(true);

                return;
            }

            AssetDatabase.ImportAsset(ExportPath, ImportAssetOptions.ForceUpdate);

            foreach (string guid in AssetDatabase.FindAssets("t:ModelBakeRecipe", new[] { ModelBakeBuilder.SourceFolder }))
            {
                ModelBakeRecipe recipe = AssetDatabase.LoadAssetAtPath<ModelBakeRecipe>(AssetDatabase.GUIDToAssetPath(guid));
                string target = AssetDatabase.GetAssetPath(recipe.Baked);
                string relative = target.Substring("Assets/_Project/Prefabs/".Length);
                string path = SourceFolder + "/" + relative;
                RefreshSource(AssetDatabase.GetAssetPath(recipe.Source), path);
                recipe.Source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                EditorUtility.SetDirty(recipe);
            }

            string legacy = ModelBakeBuilder.SourceFolder + "/SceneModules";

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { legacy }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                RefreshSource(path, SourceFolder + "/SceneModules/" + Path.GetFileName(path));
            }

            ModelBakeBuilder.BakeAll();
        }

        public static void Apply(GameObject root)
        {
            GameObject kit = AssetDatabase.LoadAssetAtPath<GameObject>(ExportPath);

            if (kit == null || root.transform.Find(VisualName) != null)
                return;

            bool isCart = root.GetComponent<RailCart>() != null;
            Transform crafted = root.transform.Find(isCart ? "Crafted cart details" : "Crafted mine details");

            if (crafted != null)
                Object.DestroyImmediate(crafted.gameObject);

            foreach (MeshFilter filter in ModelBakeBuilder.GetVisuals(root))
            {
                if (isCart || filter.name == "Rail" || filter.name == "Sleeper" || filter.name == "Support" || filter.name == "Entrance support" ||
                    filter.name == "Heavy timber post" || filter.name == "Crossbeam" || filter.name == "Entrance crossbeam" ||
                    filter.name == "Old gantry beam" || filter.name == "Amber lamp" || filter.name == "Caged mine lamp")
                    filter.GetComponent<MeshRenderer>().enabled = false;
            }

            Transform group = CraftParts.Group(root.transform, VisualName);

            if (isCart)
            {
                Spawn(kit, "Cart", group, Vector3.zero, Quaternion.identity, Vector3.one);

                return;
            }

            MineModule module = root.GetComponent<MineModule>();
            Transform geometry = root.transform.Find("Geometry");

            foreach (Transform anchor in geometry)
            {
                Vector3 position = root.transform.InverseTransformPoint(anchor.position);
                Quaternion rotation = Quaternion.Inverse(root.transform.rotation) * anchor.rotation;

                if (anchor.name == "Sleeper")
                    Spawn(kit, "SleeperAssembly", group, position, rotation, Vector3.one);

                if (anchor.name == "Support" || anchor.name == "Entrance support" || anchor.name == "Heavy timber post")
                {
                    Pose first = module.Evaluate(module.Length * 0.25f);
                    Pose last = module.Evaluate(module.Length * 0.75f);
                    Pose near = Quaternion.Angle(first.rotation, anchor.rotation) < Quaternion.Angle(last.rotation, anchor.rotation) ? first : last;
                    float side = Vector3.Dot(anchor.position - near.position, anchor.right);
                    string part = anchor.name == "Heavy timber post" ? "PlainPost" : side >= 0f ? "FramePostRight" : "FramePostLeft";
                    Vector3 scale = new(anchor.lossyScale.x / 0.48f, anchor.lossyScale.y / 4.2f, anchor.lossyScale.z / 0.48f);
                    Spawn(kit, part, group, position - rotation * Vector3.up * anchor.lossyScale.y * 0.5f, rotation, scale);
                }

                if (anchor.name == "Crossbeam" || anchor.name == "Entrance crossbeam" || anchor.name == "Old gantry beam")
                    Spawn(kit, "FrameBeam", group, position, rotation, new Vector3(anchor.lossyScale.x / 8.8f, anchor.lossyScale.y / 0.56f, anchor.lossyScale.z / 0.56f));

                if (anchor.name == "Amber lamp" || anchor.name == "Caged mine lamp")
                {
                    if (anchor.name == "Amber lamp")
                        position += rotation * new Vector3(-0.24f, -0.25f, 0f);

                    Spawn(kit, "WallLantern", group, position, rotation, Vector3.one);
                }
            }

            BuildRails(module, kit, group);
        }

        public static void Remove(GameObject root)
        {
            Transform group = root.transform.Find(VisualName);

            if (group != null)
                Object.DestroyImmediate(group.gameObject);
        }

        private static void RefreshSource(string previous, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.Refresh();
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
            GameObject root = PrefabUtility.LoadPrefabContents(exists ? path : previous);

            try
            {
                Remove(root);
                Apply(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void Spawn(GameObject kit, string name, Transform parent, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            GameObject instance = Object.Instantiate(kit.transform.Find(name).gameObject, parent, false);
            instance.name = name;
            instance.transform.SetLocalPositionAndRotation(position, rotation);
            instance.transform.localScale = scale;
        }

        private static void BuildRails(MineModule module, GameObject kit, Transform parent)
        {
            MeshFilter source = kit.transform.Find("RailStrip").GetComponentInChildren<MeshFilter>();

            for (int side = -1; side <= 1; side += 2)
            {
                Mesh mesh = Object.Instantiate(source.sharedMesh);
                Vector3[] vertices = mesh.vertices;
                Vector3[] normals = mesh.normals;

                for (int index = 0; index < vertices.Length; index++)
                {
                    Vector3 point = vertices[index];
                    float parameter = point.z / 12f;
                    Pose pose = module.EvaluateParameter(parameter);
                    Quaternion rotation = Quaternion.Inverse(module.transform.rotation) * pose.rotation;
                    Vector3 center = module.transform.InverseTransformPoint(pose.position);
                    float overlap = parameter == 0f ? -0.025f : parameter == 1f ? 0.025f : 0f;
                    vertices[index] = center + rotation * new Vector3(point.x + side * MineModule.TrackGauge * 0.5f, point.y, overlap);
                    normals[index] = rotation * normals[index];
                }

                mesh.vertices = vertices;
                mesh.normals = normals;
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
                mesh = CraftMeshBuilder.Save(mesh, CraftParts.CurveKey(module) + " Blender rail " + side);
                CraftParts.MeshPart(parent, "Swept Blender rail", Vector3.zero, Vector3.one, Quaternion.identity, mesh, source.GetComponent<MeshRenderer>().sharedMaterial);
                Pose joint = module.Evaluate(0.18f);
                Vector3 position = module.transform.InverseTransformPoint(joint.position + joint.rotation * Vector3.right * (side * MineModule.TrackGauge * 0.5f));
                Spawn(kit, "Fishplate", parent, position, Quaternion.Inverse(module.transform.rotation) * joint.rotation, Vector3.one);
            }
        }
    }
}
