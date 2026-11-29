using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MinePrototype.Editor
{
    public static class ModelBakeBuilder
    {
        public const string SourceFolder = "Assets/_Project/EditorData/ModelSources";
        public const string MeshFolder = "Assets/_Project/Meshes/Baked";
        public const string VisualName = "Baked model visuals";
        private static readonly string[] s_models = { "Straight", "TurnLeft", "TurnRight", "Locations/MiningWarehouse", "Locations/AbandonedWorkshop", "Locations/ExtractionHall", "RailCart" };

        [MenuItem("Mine Prototype/Models/Create Sources And Bake")]
        public static void CreateSourcesAndBake()
        {
            foreach (string name in s_models)
            {
                string path = "Assets/_Project/Prefabs/" + name + ".prefab";
                string sourcePath = SourceFolder + "/" + name + ".prefab";

                if (AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath) == null)
                {
                    GameObject root = PrefabUtility.LoadPrefabContents(path);

                    try
                    {
                        RestoreEditableDetails(root);
                        SaveSource(root, sourcePath);
                    }
                    finally
                    {
                        PrefabUtility.UnloadPrefabContents(root);
                    }
                }

                string recipePath = sourcePath.Replace(".prefab", " Bake.asset");
                ModelBakeRecipe recipe = AssetDatabase.LoadAssetAtPath<ModelBakeRecipe>(recipePath);

                if (recipe == null)
                {
                    recipe = ScriptableObject.CreateInstance<ModelBakeRecipe>();
                    recipe.Source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
                    recipe.Baked = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    AssetDatabase.CreateAsset(recipe, recipePath);
                }

                BakeRecipe(recipe);
            }

            BakeDemo();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Mine Prototype/Models/Bake All Saved Sources")]
        public static void BakeAll()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:ModelBakeRecipe", new[] { SourceFolder }))
                BakeRecipe(AssetDatabase.LoadAssetAtPath<ModelBakeRecipe>(AssetDatabase.GUIDToAssetPath(guid)));

            BakeDemo();
            AssetDatabase.SaveAssets();
        }

        public static void BakeRecipe(ModelBakeRecipe recipe)
        {
            if (recipe.Source == null || recipe.Baked == null)
                throw new InvalidOperationException("Assign source and baked prefab before baking.");

            string target = AssetDatabase.GetAssetPath(recipe.Baked);
            GameObject root = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(recipe.Source));

            try
            {
                BakeInPlace(root, Path.GetFileNameWithoutExtension(target));
                PrefabUtility.SaveAsPrefabAsset(root, target);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            AssetDatabase.SaveAssets();
        }

        public static void PublishGenerated(GameObject root)
        {
            BlenderKitBuilder.Apply(root);
            BlenderCaveBuilder.Apply(root);
            PrefabStage stage = PrefabStageUtility.GetPrefabStage(root);

            if (stage != null && (stage.assetPath.StartsWith(SourceFolder, StringComparison.Ordinal) || stage.assetPath.StartsWith(BlenderKitBuilder.SourceFolder, StringComparison.Ordinal) || stage.assetPath.StartsWith(BlenderCaveBuilder.SourceFolder, StringComparison.Ordinal)))
                return;

            string key = Key(root);
            string sourcePath = SourceFolder + "/Generated/" + key + ".prefab";

            if (AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath) == null)
                SaveSource(root, sourcePath);

            BakeInPlace(root, key);
        }

        public static void RemoveBaked(GameObject root)
        {
            Transform previous = root.transform.Find(VisualName);

            if (previous != null)
                Object.DestroyImmediate(previous.gameObject);
        }

        public static void BakeInPlace(GameObject root, string key)
        {
            if (root.transform.Find(VisualName) != null)
                return;

            MeshFilter[] filters = GetVisuals(root);
            Dictionary<Material, List<CombineInstance>> batches = new();

            foreach (MeshFilter filter in filters)
            {
                MeshRenderer renderer = filter.GetComponent<MeshRenderer>();

                if (renderer == null || renderer.enabled == false || filter.gameObject.activeInHierarchy == false)
                    continue;

                if (renderer.shadowCastingMode != ShadowCastingMode.On || renderer.receiveShadows == false || renderer.HasPropertyBlock())
                    throw new InvalidOperationException("Unsupported static renderer settings: " + filter.name);

                Material[] materials = renderer.sharedMaterials;

                for (int index = 0; index < filter.sharedMesh.subMeshCount; index++)
                {
                    Material material = materials[Mathf.Min(index, materials.Length - 1)];

                    if (batches.TryGetValue(material, out List<CombineInstance> instances) == false)
                    {
                        instances = new List<CombineInstance>();
                        batches.Add(material, instances);
                    }

                    instances.Add(new CombineInstance { mesh = filter.sharedMesh, subMeshIndex = index, transform = root.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix });
                }
            }

            EnsureFolder(MeshFolder);
            Transform visuals = CraftParts.Group(root.transform, VisualName);

            foreach (KeyValuePair<Material, List<CombineInstance>> batch in batches)
            {
                string name = key + " " + batch.Key.name;
                Mesh mesh = new() { name = name, indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(batch.Value.ToArray(), true, true);
                string path = MeshFolder + "/" + name + ".asset";
                Mesh saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);

                if (saved == null)
                {
                    saved = mesh;
                    AssetDatabase.CreateAsset(saved, path);
                }
                else
                {
                    EditorUtility.CopySerialized(mesh, saved);
                    Object.DestroyImmediate(mesh);
                    EditorUtility.SetDirty(saved);
                }

                CraftParts.MeshPart(visuals, batch.Key.name, Vector3.zero, Vector3.one, Quaternion.identity, saved, batch.Key);
            }

            foreach (MeshFilter filter in filters)
            {
                MeshRenderer renderer = filter.GetComponent<MeshRenderer>();
                Component[] components = filter.GetComponents<Component>();

                if (components.Length == 3 && filter.transform.childCount == 0)
                    Object.DestroyImmediate(filter.gameObject);
                else
                {
                    Object.DestroyImmediate(renderer);
                    Object.DestroyImmediate(filter);
                }
            }

            BlenderKitBuilder.Remove(root);
            BlenderCaveBuilder.Remove(root);
        }

        public static MeshFilter[] GetVisuals(GameObject root)
        {
            bool isCart = root.GetComponent<RailCart>() != null;

            return root.GetComponentsInChildren<MeshFilter>(true).Where(filter =>
                filter.sharedMesh != null && filter.GetComponentInParent<LootItem>() == null &&
                filter.GetComponent<TextMesh>() == null &&
                (isCart ? IsCartVisual(root.transform, filter.transform) : IsModuleVisual(root.transform, filter.transform))).ToArray();
        }

        private static bool IsCartVisual(Transform root, Transform item) =>
            IsUnder(root, item, BlenderKitBuilder.VisualName) || IsUnder(root, item, "Cart visuals") || IsUnder(root, item, "Crafted cart details") ||
            IsUnder(root, item, "Cargo value plate") || item.name == "Value plate mounting bracket";

        private static bool IsModuleVisual(Transform root, Transform item) =>
            IsUnder(root, item, BlenderCaveBuilder.VisualName) || IsUnder(root, item, BlenderKitBuilder.VisualName) || IsUnder(root, item, "Geometry") || IsUnder(root, item, "Crafted mine details");

        private static bool IsUnder(Transform root, Transform item, string name)
        {
            Transform group = root.Find(name);

            return group != null && item.IsChildOf(group);
        }

        private static void RestoreEditableDetails(GameObject root)
        {
            bool isCart = root.GetComponent<RailCart>() != null;
            Transform details = root.transform.Find(isCart ? "Crafted cart details" : "Crafted mine details");

            if (details != null)
                Object.DestroyImmediate(details.gameObject);

            if (isCart)
                CartCraftBuilder.Apply(root);
            else
                MineCraftBuilder.Apply(root.GetComponent<MineModule>());
        }

        private static void SaveSource(GameObject root, string path)
        {
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            GameObject copy = Object.Instantiate(root);
            copy.name = root.name;
            copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            PrefabUtility.SaveAsPrefabAsset(copy, path);
            Object.DestroyImmediate(copy);
        }

        private static void BakeDemo()
        {
            Scene scene = SceneManager.GetSceneByPath(ExplorationLocationBuilder.ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;

            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("Save ExplorationDemo before baking it.");

            if (wasLoaded == false)
                scene = EditorSceneManager.OpenScene(ExplorationLocationBuilder.ScenePath, OpenSceneMode.Additive);

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MineModule module in root.GetComponentsInChildren<MineModule>(true))
                {
                    string key = Key(module.gameObject);
                    string path = SourceFolder + "/SceneModules/" + key + ".prefab";
                    string blenderPath = BlenderKitBuilder.SourceFolder + "/SceneModules/" + key + ".prefab";

                    if (AssetDatabase.LoadAssetAtPath<GameObject>(blenderPath) != null)
                        path = blenderPath;

                    string cavePath = BlenderCaveBuilder.SourceFolder + "/SceneModules/" + key + ".prefab";

                    if (AssetDatabase.LoadAssetAtPath<GameObject>(cavePath) != null)
                        path = cavePath;

                    if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                    {
                        if (module.transform.Find(VisualName) != null)
                            continue;

                        RestoreEditableDetails(module.gameObject);
                        SaveSource(module.gameObject, path);
                    }

                    GameObject source = PrefabUtility.LoadPrefabContents(path);

                    try
                    {
                        BakeInPlace(source, key);
                        if (module.transform.Find(VisualName) == null)
                            BakeInPlace(module.gameObject, key);

                        RemoveBaked(module.gameObject);
                        GameObject visuals = Object.Instantiate(source.transform.Find(VisualName).gameObject, module.transform, false);
                        visuals.name = VisualName;
                    }
                    finally
                    {
                        PrefabUtility.UnloadPrefabContents(source);
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            if (wasLoaded == false)
                EditorSceneManager.CloseScene(scene, true);
        }

        private static string Key(GameObject root) =>
            root.GetComponent<MineModule>() != null ? CraftParts.CurveKey(root.GetComponent<MineModule>()) : "RailCart";

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
