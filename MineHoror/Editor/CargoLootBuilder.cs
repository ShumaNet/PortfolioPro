using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MinePrototype.Editor
{
    public static class CargoLootBuilder
    {
        private const string CartPath = "Assets/_Project/Prefabs/RailCart.prefab";

        [MenuItem("Mine Prototype/Build Cargo Demo")]
        public static void BuildDemo()
        {
            LootDemoBuilder.EnsurePrefabs();
            GameObject cartRoot = PrefabUtility.LoadPrefabContents(CartPath);
            ConfigureCart(cartRoot);
            PrefabUtility.SaveAsPrefabAsset(cartRoot, CartPath);
            PrefabUtility.UnloadPrefabContents(cartRoot);
            string[] names = { "MiningWarehouse", "AbandonedWorkshop", "ExtractionHall" };

            foreach (string name in names)
            {
                string path = ExplorationLocationBuilder.PrefabFolder + "/" + name + ".prefab";
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                LootDemoBuilder.Populate(root.GetComponent<MineModule>());
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }

            Scene previous = SceneManager.GetActiveScene();
            Scene demo = SceneManager.GetSceneByPath(ExplorationLocationBuilder.ScenePath);
            bool wasLoaded = demo.isLoaded;

            if (wasLoaded == false)
                demo = EditorSceneManager.OpenScene(ExplorationLocationBuilder.ScenePath, OpenSceneMode.Additive);

            try
            {
                SceneManager.SetActiveScene(demo);
                MineRoute route = FindInScene<MineRoute>(demo);
                route.Generate();
                RailCart cart = FindInScene<RailCart>(demo);
                ConfigureCart(cart.gameObject);
                cart.ResetPosition();
                PrototypePlayer player = FindInScene<PrototypePlayer>(demo);
                ConfigurePlayer(player, player.GetComponentInChildren<Camera>(), cart);
                EditorSceneManager.SaveScene(demo);
                AssetDatabase.SaveAssets();
                CargoValidation.Validate(demo);
                Debug.Log("Cargo demo ready: " + ExplorationLocationBuilder.ScenePath);
            }
            finally
            {
                if (wasLoaded == false)
                    EditorSceneManager.CloseScene(demo, true);

                if (previous.IsValid() && previous.isLoaded)
                    SceneManager.SetActiveScene(previous);
            }
        }

        public static void ConfigureCart(GameObject root)
        {
            CartCargo cargo = root.GetComponent<CartCargo>();

            if (cargo == null)
                cargo = root.AddComponent<CartCargo>();

            Transform anchor = root.transform.Find("Secured cargo");

            if (anchor == null)
            {
                anchor = new GameObject("Secured cargo").transform;
                anchor.SetParent(root.transform, false);
            }

            cargo.Configure(anchor, CartCollisionBuilder.Configure(root, cargo), root.transform.Find("Cart collision shell/Bin floor").GetComponent<BoxCollider>());
            Transform panel = root.transform.Find("Cargo value plate");

            if (panel == null)
            {
                panel = new GameObject("Cargo value plate").transform;
                panel.SetParent(root.transform, false);
                panel.SetLocalPositionAndRotation(new Vector3(0f, 1.23f, -0.97f), Quaternion.Euler(25f, 0f, 0f));
                Material steel = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Rail steel.mat");
                LocationGeometryBuilder.CreateBox(panel, "Value plate backing", Vector3.zero, new Vector3(0.72f, 0.28f, 0.045f), steel);
                TextMesh text = new GameObject("Current cargo dollars").AddComponent<TextMesh>();
                text.transform.SetParent(panel, false);
                text.transform.localPosition = new Vector3(0f, 0f, -0.027f);
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.fontSize = 64;
                text.anchor = TextAnchor.MiddleCenter;
                text.alignment = TextAlignment.Center;
                text.color = new Color(1f, 0.93f, 0.62f);
                MeshRenderer renderer = text.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = text.font.material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                root.AddComponent<CartCargoDisplay>().Configure(cargo, text, InteractionVisualBuilder.TextMaterial);

                foreach (float side in new[] { -0.24f, 0.24f })
                    LocationGeometryBuilder.CreateBox(root.transform, "Value plate mounting bracket", new Vector3(side, 1.12f, -0.87f), new Vector3(0.05f, 0.24f, 0.05f), steel);
            }
            else
            {
                root.GetComponent<CartCargoDisplay>().Configure(cargo, panel.GetComponentInChildren<TextMesh>(), InteractionVisualBuilder.TextMaterial);
            }
        }

        public static void ConfigurePlayer(PrototypePlayer player, Camera camera, RailCart cart)
        {
            ConfigureCart(cart.gameObject);
            PlayerLoot loot = player.GetComponent<PlayerLoot>();

            if (loot == null)
                loot = player.gameObject.AddComponent<PlayerLoot>();

            Transform hand = camera.transform.Find("Carried loot anchor");

            if (hand == null)
            {
                hand = new GameObject("Carried loot anchor").transform;
                hand.SetParent(camera.transform, false);
                hand.localPosition = new Vector3(0.32f, -0.32f, 0.8f);
            }

            loot.Configure(player, camera, hand);
            InteractionVisualBuilder.ConfigurePlayer(player);
        }

        private static T FindInScene<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T result = root.GetComponentInChildren<T>(true);

                if (result != null)
                    return result;
            }

            throw new System.InvalidOperationException("Missing component: " + typeof(T).Name);
        }
    }
}
