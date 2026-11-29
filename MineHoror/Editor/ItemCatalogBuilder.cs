using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MinePrototype.Editor
{
    public static class ItemCatalogBuilder
    {
        public const string Folder = "Assets/_Project/Data/Items";
        public const string CatalogPath = Folder + "/ItemCatalog.asset";
        private static readonly string[] s_names = { "CopperSalvage", "MachineAssembly", "CrystalSample" };
        private static readonly string[] s_ids = { "salvage.copper", "salvage.machine", "salvage.crystal" };
        private static readonly int[] s_initialPrices = { 25, 75, 200 };

        public static ItemCatalog EnsureCatalog()
        {
            if (AssetDatabase.IsValidFolder("Assets/_Project/Data") == false)
                AssetDatabase.CreateFolder("Assets/_Project", "Data");

            if (AssetDatabase.IsValidFolder(Folder) == false)
                AssetDatabase.CreateFolder("Assets/_Project/Data", "Items");

            ItemDefinition[] definitions = new ItemDefinition[s_names.Length];

            for (int index = 0; index < s_names.Length; index++)
            {
                string path = LootDemoBuilder.Folder + "/" + s_names[index] + ".prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

                if (prefab == null)
                    throw new InvalidOperationException("Missing demo prefab: " + path);

                GameObject root = PrefabUtility.LoadPrefabContents(path);

                try
                {
                    LootItem item = root.GetComponent<LootItem>();

                    if (item == null)
                        throw new InvalidOperationException(path + " needs a root LootItem. Prepare it through an Item Definition inspector.");

                    ItemDefinition definition = item.Definition != null ? item.Definition
                        : AssetDatabase.LoadAssetAtPath<ItemDefinition>(Folder + "/" + s_names[index] + ".asset");

                    if (definition == null)
                    {
                        bool haveLegacy = item.TryGetLegacyData(out string legacyName, out int legacyPrice);
                        definition = ScriptableObject.CreateInstance<ItemDefinition>();
                        definition.Configure(prefab, haveLegacy ? legacyName : s_names[index], haveLegacy ? legacyPrice : s_initialPrices[index], s_ids[index]);
                        AssetDatabase.CreateAsset(definition, Folder + "/" + s_names[index] + ".asset");
                    }

                    if (definition.Prefab != prefab)
                        throw new InvalidOperationException(definition.name + " references a different prefab; existing user data was preserved.");

                    if (item.Definition == null)
                    {
                        item.ConfigureDefinition(definition);
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                    }

                    definitions[index] = definition;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            ItemCatalog catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogPath);

            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ItemCatalog>();
                catalog.Configure(definitions);
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            AssetDatabase.SaveAssets();

            return catalog;
        }

        [MenuItem("Mine Prototype/Items/Migrate Demo Items")]
        public static void MigrateDemo()
        {
            LootDemoBuilder.EnsurePrefabs();
            ItemCatalog catalog = EnsureCatalog();
            string[] errors = catalog.GetErrors();

            if (errors.Length > 0)
                throw new InvalidOperationException(string.Join("\n", errors));

            string[] locationNames = { "MiningWarehouse", "AbandonedWorkshop", "ExtractionHall" };

            foreach (string name in locationNames)
            {
                string path = ExplorationLocationBuilder.PrefabFolder + "/" + name + ".prefab";

                if (File.Exists(path) == false)
                    continue;

                GameObject root = PrefabUtility.LoadPrefabContents(path);

                try
                {
                    if (MigrateInstances(root, catalog))
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            Scene previous = SceneManager.GetActiveScene();
            Scene demo = SceneManager.GetSceneByPath(ExplorationLocationBuilder.ScenePath);
            bool wasLoaded = demo.isLoaded;

            if (wasLoaded == false)
                demo = EditorSceneManager.OpenScene(ExplorationLocationBuilder.ScenePath, OpenSceneMode.Additive);

            try
            {
                SceneManager.SetActiveScene(demo);

                foreach (GameObject root in demo.GetRootGameObjects())
                    MigrateInstances(root, catalog);

                bool havePoint = false;

                foreach (GameObject root in demo.GetRootGameObjects())
                    havePoint |= root.name == "Catalog spawn example";

                if (havePoint == false && catalog.Items.Count > 0)
                {
                    GameObject point = new("Catalog spawn example");
                    point.transform.position = new Vector3(2f, 0.25f, 3.5f);
                    point.AddComponent<ItemSpawnPoint>().Configure(catalog, catalog.Items[0].Id);
                }

                EditorSceneManager.SaveScene(demo);
                AssetDatabase.SaveAssets();
                Debug.Log("Item catalog migration complete. Existing geometry, placements and user catalog entries were preserved.");
            }
            finally
            {
                if (wasLoaded == false)
                    EditorSceneManager.CloseScene(demo, true);

                if (previous.IsValid() && previous.isLoaded)
                    SceneManager.SetActiveScene(previous);
            }
        }

        private static bool MigrateInstances(GameObject root, ItemCatalog catalog)
        {
            bool haveChanges = false;

            foreach (LootItem item in root.GetComponentsInChildren<LootItem>(true))
            {
                if (item.Definition != null)
                    continue;

                if (item.TryGetLegacyData(out string legacyName, out int legacyPrice) == false)
                    throw new InvalidOperationException("Assign an Item Definition manually to " + item.name + "; no legacy data exists.");

                ItemDefinition match = null;

                foreach (ItemDefinition definition in catalog.Items)
                {
                    if (definition != null && definition.DisplayName == legacyName && definition.Price == legacyPrice)
                    {
                        if (match != null)
                            throw new InvalidOperationException("Ambiguous legacy item " + legacyName + ". Assign its definition manually.");

                        match = definition;
                    }
                }

                if (match == null)
                    throw new InvalidOperationException("Legacy item " + legacyName + " ($" + legacyPrice + ") has no matching definition. Preserve this override in a separate type and assign it manually.");

                item.ConfigureDefinition(match);
                EditorUtility.SetDirty(item);

                if (PrefabUtility.IsPartOfPrefabInstance(item))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(item);

                haveChanges = true;
            }

            return haveChanges;
        }
    }
}
