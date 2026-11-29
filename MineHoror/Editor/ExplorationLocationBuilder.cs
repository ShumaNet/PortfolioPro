using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MinePrototype.Editor
{
    public static class ExplorationLocationBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/ExplorationDemo.unity";
        public const string PrefabFolder = "Assets/_Project/Prefabs/Locations";
        private const string MeshFolder = "Assets/_Project/Meshes/Locations";
        private const string MaterialFolder = "Assets/_Project/Materials/";
        private static readonly string[] s_prefabNames = { "MiningWarehouse", "AbandonedWorkshop", "ExtractionHall" };

        [MenuItem("Mine Prototype/Build Exploration Demo")]
        public static void Build()
        {
            EnsureFolder(PrefabFolder);
            EnsureFolder(MeshFolder);
            MineModule[] locations = new MineModule[s_prefabNames.Length];

            for (int index = 0; index < locations.Length; index++)
                locations[index] = CreatePrefab((MineLocationKind)index, s_prefabNames[index]);

            AssetDatabase.SaveAssets();
            BuildDemo(locations);
            Debug.Log("Exploration demo ready: " + ScenePath);
        }

        public static void Rebuild(MineModule module, MineLocationKind kind)
        {
            LocationBlueprint plan = new(kind);

            if (Vector3.Distance(module.Evaluate(0f).position, module.transform.position) > 0.01f
                || Vector3.Distance(module.Evaluate(module.Length).position, module.transform.TransformPoint(Vector3.forward * plan.Length)) > 0.01f
                || Mathf.Abs(module.Length - plan.Length) > 0.01f)
                throw new InvalidOperationException("Exploration rooms require their original straight rail controls; restore them before rebuilding.");

            EnsureFolder(MeshFolder);
            LocationGeometryBuilder.Rebuild(module, plan);
            module.GetComponent<MineModuleVisuals>().ConfirmGeometry();
        }

        [MenuItem("Mine Prototype/Open Exploration Demo")]
        public static void OpenScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        private static MineModule CreatePrefab(MineLocationKind kind, string name)
        {
            string path = PrefabFolder + "/" + name + ".prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (existing != null)
                return existing.GetComponent<MineModule>();

            GameObject root = new(name);

            try
            {
                MineModule module = root.AddComponent<MineModule>();
                Transform entrance = new GameObject("Entrance").transform;
                Transform exit = new GameObject("Exit").transform;
                entrance.SetParent(root.transform, false);
                exit.SetParent(root.transform, false);
                LocationBlueprint plan = new(kind);
                module.Configure(Vector3.zero, Vector3.forward * (plan.Length / 3f), Vector3.forward * (plan.Length * 2f / 3f), Vector3.forward * plan.Length, entrance, exit);
                root.AddComponent<MineModuleVisuals>().Configure(LoadMaterial("Tunnel stone"), LoadMaterial("Mine ground"), LoadMaterial("Support timber"), LoadMaterial("Rail steel"), LoadMaterial("Lamp glass"));
                root.AddComponent<MineLocation>();
                Rebuild(module, kind);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);

                return prefab.GetComponent<MineModule>();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BuildDemo(MineModule[] locations)
        {
            if (File.Exists(ScenePath))
            {
                Debug.Log("Existing exploration scene preserved; use Regenerate route preview to update its route.");

                return;
            }

            if (AssetDatabase.CopyAsset(PrototypeBuilder.ScenePath, ScenePath) == false)
                throw new InvalidOperationException("Could not copy the existing solo scene for the exploration demo.");

            Scene previous = SceneManager.GetActiveScene();
            Scene demo = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            try
            {
                SceneManager.SetActiveScene(demo);
                MineRoute route = FindInScene<MineRoute>(demo);
                MineModule[] tunnels = new MineModule[3];
                string[] tunnelNames = { "Straight", "TurnLeft", "TurnRight" };

                for (int index = 0; index < tunnels.Length; index++)
                    tunnels[index] = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/" + tunnelNames[index] + ".prefab").GetComponent<MineModule>();

                route.Configure(tunnels, LoadMaterial("Tunnel stone"));
                route.ConfigureLocations(locations, 2, 11);
                bool haveFullRoute = false;

                foreach (int seed in new[] { 7319, 4, 11, 16, 42, 73, 1337, 2026 })
                {
                    route.Generate(seed);

                    if (route.Modules.Count == 11)
                    {
                        haveFullRoute = true;
                        break;
                    }
                }

                if (haveFullRoute == false)
                {
                    route.Configure(new[] { tunnels[0] }, LoadMaterial("Tunnel stone"));
                    route.Generate(7319);
                    Debug.Log("Demo uses straight connecting tunnels after the bounded curved-route search.");
                }

                ExplorationLocationValidation.Validate(route, locations);
                RailCart cart = FindInScene<RailCart>(demo);
                cart.Configure(route);
                ExplorationLocationValidation.ValidateCart(route, cart);
                cart.ResetPosition();
                PrototypePlayer player = FindInScene<PrototypePlayer>(demo);
                CargoLootBuilder.ConfigurePlayer(player, player.GetComponentInChildren<Camera>(), cart);
                Pose spawn = route.Evaluate(2.5f);
                player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
                EditorSceneManager.MarkSceneDirty(demo);
                EditorSceneManager.SaveScene(demo);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                EditorSceneManager.CloseScene(demo, true);

                if (previous.IsValid() && previous.isLoaded)
                    SceneManager.SetActiveScene(previous);
            }
        }

        private static T FindInScene<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T result = root.GetComponentInChildren<T>(true);

                if (result != null)
                    return result;
            }

            throw new InvalidOperationException("Missing scene component: " + typeof(T).Name);
        }

        private static Material LoadMaterial(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + name + ".mat");

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
        }
    }
}
