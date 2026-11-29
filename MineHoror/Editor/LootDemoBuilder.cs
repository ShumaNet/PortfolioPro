using UnityEditor;
using UnityEngine;

namespace MinePrototype.Editor
{
    public static class LootDemoBuilder
    {
        public const string Folder = "Assets/_Project/Prefabs/Loot";
        private static readonly string[] s_names = { "CopperSalvage", "MachineAssembly", "CrystalSample" };

        public static void EnsurePrefabs()
        {
            if (AssetDatabase.IsValidFolder(Folder) == false)
                AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "Loot");

            for (int index = 0; index < s_names.Length; index++)
            {
                string path = Folder + "/" + s_names[index] + ".prefab";

                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                    continue;

                GameObject root = new(s_names[index]);
                root.AddComponent<Rigidbody>().mass = 2f;
                root.AddComponent<BoxCollider>().size = new Vector3(0.36f, 0.3f, 0.36f);
                root.AddComponent<LootItem>();
                Material steel = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Rail steel.mat");
                Material wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Support timber.mat");
                Material glow = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Lamp glass.mat");

                if (index == 0)
                {
                    LocationGeometryBuilder.CreateBox(root.transform, "Salvage bundle", Vector3.zero, new Vector3(0.32f, 0.24f, 0.32f), wood);

                    foreach (float side in new[] { -0.1f, 0.1f })
                        LocationGeometryBuilder.CreateBox(root.transform, "Metal binding", new Vector3(side, 0f, 0f), new Vector3(0.035f, 0.25f, 0.33f), steel);
                }
                else if (index == 1)
                {
                    GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    wheel.name = "Salvaged drive assembly";
                    wheel.transform.SetParent(root.transform, false);
                    wheel.transform.localScale = new Vector3(0.34f, 0.12f, 0.34f);
                    wheel.GetComponent<Renderer>().sharedMaterial = steel;
                    Object.DestroyImmediate(wheel.GetComponent<Collider>());
                    LocationGeometryBuilder.CreateBox(root.transform, "Bearing block", Vector3.zero, new Vector3(0.18f, 0.29f, 0.18f), wood);
                }
                else
                {
                    LocationGeometryBuilder.CreateBox(root.transform, "Sample base", new Vector3(0f, -0.12f, 0f), new Vector3(0.32f, 0.05f, 0.32f), steel);
                    LocationGeometryBuilder.CreateBox(root.transform, "Valuable crystal sample", Vector3.zero, new Vector3(0.14f, 0.23f, 0.14f), glow, false, Quaternion.Euler(0f, 35f, 22f));
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
                Object.DestroyImmediate(root);
            }

            ItemCatalogBuilder.EnsureCatalog();
        }

        public static void Populate(MineModule module)
        {
            if (module.transform.Find("Valuable salvage") != null)
                return;

            EnsurePrefabs();
            ItemCatalog catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(ItemCatalogBuilder.CatalogPath);
            string[] errors = catalog.GetErrors();

            if (errors.Length > 0 || catalog.Items.Count == 0)
                throw new System.InvalidOperationException("Cannot populate loot: " + (errors.Length > 0 ? string.Join("\n", errors) : "Item Catalog is empty."));

            Transform group = new GameObject("Valuable salvage").transform;
            group.SetParent(module.transform, false);
            MineLocation location = module.GetComponent<MineLocation>();
            int index = (int)location.Kind;

            foreach (Transform point in location.FutureLootPoints)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    GameObject prefab = catalog.Items[index++ % catalog.Items.Count].Prefab;
                    GameObject item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
                    item.transform.position = point.position + new Vector3(0.45f, 0.15f, side * 0.55f);
                }
            }
        }
    }
}
