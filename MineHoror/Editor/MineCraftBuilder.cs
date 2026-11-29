using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MinePrototype.Editor
{
    public static class MineCraftBuilder
    {
        public static void Apply(MineModule module)
        {
            if (module.transform.Find(ModelBakeBuilder.VisualName) != null || module.transform.Find(BlenderKitBuilder.VisualName) != null)
                return;

            if (module.transform.Find("Crafted mine details") != null)
                return;

            Transform group = CraftParts.Group(module.transform, "Crafted mine details");
            MineModuleVisuals materials = module.GetComponent<MineModuleVisuals>();
            TimberCraftBuilder.Build(module, group, materials);
            TrackCraftBuilder.Build(module, group, materials.Metal);
        }

        [MenuItem("Mine Prototype/Apply Crafted Model Details")]
        public static void ApplyAssets()
        {
            string[] paths = { "Straight", "TurnLeft", "TurnRight", "Locations/MiningWarehouse", "Locations/AbandonedWorkshop", "Locations/ExtractionHall" };

            foreach (string name in paths)
            {
                string path = "Assets/_Project/Prefabs/" + name + ".prefab";
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                Apply(root.GetComponent<MineModule>());
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }

            string cartPath = "Assets/_Project/Prefabs/RailCart.prefab";
            GameObject cart = PrefabUtility.LoadPrefabContents(cartPath);
            CartCraftBuilder.Apply(cart);
            PrefabUtility.SaveAsPrefabAsset(cart, cartPath);
            PrefabUtility.UnloadPrefabContents(cart);
            Scene scene = EditorSceneManager.OpenScene(ExplorationLocationBuilder.ScenePath, OpenSceneMode.Additive);

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MineModule module in root.GetComponentsInChildren<MineModule>(true))
                    Apply(module);
            }

            EditorSceneManager.SaveScene(scene);
            EditorSceneManager.CloseScene(scene, true);
            AssetDatabase.SaveAssets();
            Debug.Log("Crafted details saved on six module prefabs, cart and exploration scene; no gameplay components changed.");
        }
    }
}
