using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MinePrototype.Editor
{
    public static class CartCollisionBuilder
    {
        [MenuItem("Mine Prototype/Repair Cart Cargo Physics")]
        public static void RepairDemo()
        {
            const string path = "Assets/_Project/Prefabs/RailCart.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);

            try
            {
                CargoLootBuilder.ConfigureCart(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            Scene previous = SceneManager.GetActiveScene();
            Scene demo = SceneManager.GetSceneByPath(ExplorationLocationBuilder.ScenePath);
            bool wasLoaded = demo.isLoaded;

            if (wasLoaded == false)
                demo = EditorSceneManager.OpenScene(ExplorationLocationBuilder.ScenePath, OpenSceneMode.Additive);

            try
            {
                foreach (GameObject sceneRoot in demo.GetRootGameObjects())
                {
                    foreach (RailCart cart in sceneRoot.GetComponentsInChildren<RailCart>(true))
                        CargoLootBuilder.ConfigureCart(cart.gameObject);

                    foreach (PrototypePlayer player in sceneRoot.GetComponentsInChildren<PrototypePlayer>(true))
                        InteractionVisualBuilder.ConfigurePlayer(player);
                }

                EditorSceneManager.SaveScene(demo);
                AssetDatabase.SaveAssets();
                Debug.Log("Cart collision shell and intake updated; existing demo placements and catalogs preserved.");
            }
            finally
            {
                if (wasLoaded == false)
                    EditorSceneManager.CloseScene(demo, true);

                if (previous.IsValid() && previous.isLoaded)
                    SceneManager.SetActiveScene(previous);
            }
        }

        public static BoxCollider Configure(GameObject root, CartCargo cargo)
        {
            foreach (BoxCollider legacy in root.GetComponents<BoxCollider>())
            {
                if (legacy.isTrigger == false)
                    Object.DestroyImmediate(legacy);
            }

            Transform shell = root.transform.Find("Cart collision shell");

            if (shell == null)
            {
                shell = new GameObject("Cart collision shell").transform;
                shell.SetParent(root.transform, false);
            }

            ConfigureBox(shell, "Bin floor", new Vector3(0f, 0.69f, 0f), new Vector3(1.45f, 0.12f, 1.7f), Quaternion.identity);
            ConfigureBox(shell, "Lower frame", new Vector3(0f, 0.43f, 0f), new Vector3(1.6f, 0.42f, 1.7f), Quaternion.identity);
            ConfigureBox(shell, "Handle crossbar", new Vector3(0f, 1.02f, -1.18f), new Vector3(1.3f, 0.15f, 0.15f), Quaternion.identity);

            for (int side = -1; side <= 1; side += 2)
            {
                ConfigureBox(shell, side < 0 ? "Left bin wall" : "Right bin wall", new Vector3(side * 0.69f, 0.96f, 0f),
                    new Vector3(0.1f, 0.64f, 1.7f), Quaternion.Euler(0f, 0f, -side * 8f));
                ConfigureBox(shell, side < 0 ? "Rear bin wall" : "Front bin wall", new Vector3(0f, 0.96f, side * 0.78f),
                    new Vector3(1.4f, 0.64f, 0.1f), Quaternion.Euler(side * 8f, 0f, 0f));
            }

            BoxCollider intake = ConfigureBox(shell, "Cargo intake", new Vector3(0f, 1.15f, 0f), new Vector3(1.32f, 1f, 1.6f), Quaternion.identity);
            intake.isTrigger = true;
            CargoIntake receiver = intake.GetComponent<CargoIntake>();

            if (receiver == null)
                receiver = intake.gameObject.AddComponent<CargoIntake>();

            receiver.Configure(cargo, intake);

            return intake;
        }

        private static BoxCollider ConfigureBox(Transform parent, string name, Vector3 position, Vector3 size, Quaternion rotation)
        {
            Transform target = parent.Find(name);

            if (target == null)
            {
                target = new GameObject(name).transform;
                target.SetParent(parent, false);
            }

            target.SetLocalPositionAndRotation(position, rotation);
            target.localScale = Vector3.one;
            BoxCollider collider = target.GetComponent<BoxCollider>();

            if (collider == null)
                collider = target.gameObject.AddComponent<BoxCollider>();

            collider.center = Vector3.zero;
            collider.size = size;

            return collider;
        }
    }
}
