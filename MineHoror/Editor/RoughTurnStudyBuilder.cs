using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MinePrototype.Editor
{
    public static class RoughTurnStudyBuilder
    {
        public const string ExportPath = "Assets/_Project/Art/Blender/Exports/RoughTurnStudy.minekit";
        public const string SourcePath = "Assets/_Project/EditorData/CaveStudies/RoughTurnRightSource.prefab";
        public const string PrefabPath = "Assets/_Project/Prefabs/Studies/RoughTurnRight.prefab";

        [MenuItem("Mine Prototype/Models/Build Rough Turn Study")]
        public static void Build()
        {
            AssetDatabase.ImportAsset(ExportPath, ImportAssetOptions.ForceUpdate);
            Directory.CreateDirectory(Path.GetDirectoryName(SourcePath));
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            AssetDatabase.Refresh();
            string original = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePath) != null ? SourcePath : BlenderCaveBuilder.SourceFolder + "/TurnRight.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(original);

            try
            {
                BlenderCaveBuilder.Remove(root);
                Transform group = CraftParts.Group(root.transform, BlenderCaveBuilder.VisualName);
                GameObject kit = AssetDatabase.LoadAssetAtPath<GameObject>(ExportPath);
                GameObject cave = Object.Instantiate(kit.transform.Find("TurnRight").gameObject, group, false);
                cave.name = "Rough turn skin";
                PrefabUtility.SaveAsPrefabAsset(root, SourcePath);
                ModelBakeBuilder.BakeInPlace(root, "RoughTurnRight");
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            string recipePath = "Assets/_Project/EditorData/CaveStudies/Rough Turn Bake.asset";
            ModelBakeRecipe recipe = AssetDatabase.LoadAssetAtPath<ModelBakeRecipe>(recipePath);

            if (recipe == null)
            {
                recipe = ScriptableObject.CreateInstance<ModelBakeRecipe>();
                AssetDatabase.CreateAsset(recipe, recipePath);
            }

            recipe.Source = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePath);
            recipe.Baked = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            EditorUtility.SetDirty(recipe);
            AssetDatabase.SaveAssets();
        }
    }
}
