using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MinePrototype.Editor
{
    public static class ExpandedLocationBuilder
    {
        public const string ExportPath = "Assets/_Project/Art/Blender/Exports/CaveLocations.minekit";
        public const string LayoutPath = "Assets/_Project/Art/Blender/Exports/CaveLocationsLayout.json";
        private const string InputPath = "Assets/_Project/Art/Blender/Source~/location_inputs.json";
        private const string LootGroupName = "Valuable salvage";
        private const int SeedAttempts = 32;
        private const int DemoModuleCount = 11;
        private static readonly string[] s_names = { "MiningWarehouse", "AbandonedWorkshop", "ExtractionHall" };

        [MenuItem("Mine Prototype/Models/Export Expanded Location Layouts")]
        public static void ExportLayouts()
        {
            BlenderCaveBuilder.Layout data = new() { cases = new BlenderCaveBuilder.CaveCase[s_names.Length] };

            for (int index = 0; index < s_names.Length; index++)
            {
                LocationBlueprint plan = new((MineLocationKind)index);
                data.cases[index] = new BlenderCaveBuilder.CaveCase
                {
                    name = s_names[index],
                    controls = new[] { 0f, 0f, 0f, 0f, 0f, plan.Length / 3f, 0f, 0f, plan.Length * 2f / 3f, 0f, 0f, plan.Length },
                    lengthCells = plan.LengthCells,
                    heights = Enumerable.Range(0, plan.LengthCells).Select(plan.GetHeight).ToArray(),
                    cells = plan.Cells.OrderBy(cell => cell.y).ThenBy(cell => cell.x).ToArray()
                };
            }

            File.WriteAllText(InputPath, JsonUtility.ToJson(data));
            Debug.Log("Expanded location layouts exported: " + InputPath);
        }

        [MenuItem("Mine Prototype/Models/Rebuild Expanded Locations And Demo")]
        public static void Rebuild()
        {
            Scene demo = SceneManager.GetSceneByPath(ExplorationLocationBuilder.ScenePath);

            if (demo.IsValid() && demo.isDirty)
                throw new InvalidOperationException("Save ExplorationDemo before rebuilding its locations.");

            AssetDatabase.ImportAsset(ExportPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(LayoutPath, ImportAssetOptions.ForceUpdate);

            if (AssetDatabase.LoadAssetAtPath<GameObject>(ExportPath) == null)
                throw new InvalidOperationException("Export CaveLocations from Blender before rebuilding.");

            for (int index = 0; index < s_names.Length; index++)
                RebuildSource(index);

            demo = EditorSceneManager.OpenScene(ExplorationLocationBuilder.ScenePath);
            MineRoute route = Object.FindFirstObjectByType<MineRoute>();
            int originalSeed = route.Seed;

            for (int attempt = 0; attempt < SeedAttempts; attempt++)
            {
                route.Generate(originalSeed + attempt);

                if (route.Modules.Count == DemoModuleCount)
                    break;
            }

            if (route.Modules.Count != DemoModuleCount)
                throw new InvalidOperationException("Expanded locations could not fit a complete demonstration route.");

            Object.FindFirstObjectByType<RailCart>().ResetPosition();
            EditorSceneManager.MarkSceneDirty(demo);
            EditorSceneManager.SaveScene(demo);
            AssetDatabase.SaveAssets();
            Debug.Log("Expanded locations installed; route seed " + route.Seed + ", length " + route.Length);
        }

        private static void RebuildSource(int index)
        {
            string sourcePath = BlenderCaveBuilder.SourceFolder + "/Locations/" + s_names[index] + ".prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(sourcePath);

            try
            {
                LocationBlueprint plan = new((MineLocationKind)index);
                MineModule module = root.GetComponent<MineModule>();
                module.Configure(Vector3.zero, Vector3.forward * (plan.Length / 3f), Vector3.forward * (plan.Length * 2f / 3f),
                    Vector3.forward * plan.Length, module.Entrance, module.Exit);
                Transform loot = root.transform.Find(LootGroupName);

                if (loot != null)
                    Object.DestroyImmediate(loot.gameObject);

                ExplorationLocationBuilder.Rebuild(module, plan.Kind);
                PrefabUtility.SaveAsPrefabAsset(root, sourcePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            ModelBakeRecipe recipe = AssetDatabase.LoadAssetAtPath<ModelBakeRecipe>(ModelBakeBuilder.SourceFolder + "/Locations/" + s_names[index] + " Bake.asset");
            recipe.Source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            EditorUtility.SetDirty(recipe);
            ModelBakeBuilder.BakeRecipe(recipe);
        }
    }
}
