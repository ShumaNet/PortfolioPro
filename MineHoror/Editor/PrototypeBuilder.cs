using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace MinePrototype.Editor
{
    [InitializeOnLoad]
    public static class PrototypeBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/MinePrototype.unity";
        private const string Root = "Assets/_Project";
        private const string Prefabs = Root + "/Prefabs";
        private const string Materials = Root + "/Materials";
        private const string Textures = Root + "/textures";
        private const string Package = "Assets/Packages/Stylized Terrain Textures/Textures";
        private const string ShaderName = "Universal Render Pipeline/Lit";
        private static bool s_hasAttempt;

        static PrototypeBuilder() =>
            EditorApplication.update += UpdateEditor;

        [MenuItem("Mine Prototype/Build Missing Assets")]
        public static void Build()
        {
            EnsureFolder(Prefabs);
            EnsureFolder(Materials);
            EnsureFolder(Textures);
            Texture2D rockTexture = MoveTexture("Dark_rock_1", "Albedo");
            Texture2D groundTexture = MoveTexture("Rock_3", "Albedo");
            Material stone = CreateMaterial("Tunnel stone", new Color(0.7f, 0.74f, 0.77f), rockTexture);
            Material floor = CreateMaterial("Mine ground", new Color(0.65f, 0.65f, 0.65f), groundTexture);

            if (floor.GetTexture("_BaseMap") is Texture2D previousTexture && previousTexture.name == "Dark_mud_1_Albedo")
            {
                floor.SetTexture("_BaseMap", groundTexture);
                EditorUtility.SetDirty(floor);
            }

            RestoreUnusedFloorTexture();
            Material wood = CreateMaterial("Support timber", new Color(0.26f, 0.14f, 0.07f));
            Material metal = CreateMaterial("Rail steel", new Color(0.32f, 0.37f, 0.4f));
            Material cartMaterial = CreateMaterial("Cart ochre", new Color(0.55f, 0.3f, 0.08f));
            Material lampMaterial = CreateMaterial("Lamp glass", new Color(1f, 0.72f, 0.3f));
            MineModule[] catalog =
            {
                CreateModule("Straight", new Vector3(0f, 0f, 4f), new Vector3(0f, 0f, 8f), new Vector3(0f, 0f, 12f), stone, floor, wood, metal, lampMaterial),
                CreateModule("TurnLeft", new Vector3(0f, 0f, 4.42f), new Vector3(-3.58f, 0f, 8f), new Vector3(-8f, 0f, 8f), stone, floor, wood, metal, lampMaterial),
                CreateModule("TurnRight", new Vector3(0f, 0f, 4.42f), new Vector3(3.58f, 0f, 8f), new Vector3(8f, 0f, 8f), stone, floor, wood, metal, lampMaterial)
            };

            if (File.Exists(ScenePath) == false)
                CreateScene(catalog, stone, metal, cartMaterial);

            AssetDatabase.SaveAssets();
            RefreshPreview();
            PrototypeValidation.Validate();
            Debug.Log("Mine prototype ready: " + ScenePath);
        }

        public static void RebuildGeometry(MineModule module)
        {
            if (module.TryGetComponent(out MineLocation location))
                ExplorationLocationBuilder.Rebuild(module, location.Kind);
            else
                ModuleGeometryBuilder.Rebuild(module);
        }

        [MenuItem("Mine Prototype/Open Test Scene")]
        public static void OpenScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        private static void UpdateEditor()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (s_hasAttempt)
                return;

            s_hasAttempt = true;
            GameObject straight = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/Straight.prefab");
            bool haveOldGeometry = straight != null && (straight.GetComponent<MineModuleVisuals>() == null
                || straight.GetComponent<MineModuleVisuals>().GeometryVersion < MineModuleVisuals.CurrentGeometryVersion);

            if (File.Exists(ScenePath) == false || haveOldGeometry)
                TryExecute(Build);
        }

        private static void TryExecute(Action action)
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                File.WriteAllText("Library/MinePrototypeFailure.txt", exception.ToString());
                Debug.LogException(exception);
            }
        }

        private static Texture2D MoveTexture(string family, string suffix)
        {
            string fileName = family + "_" + suffix + ".png";
            string destination = Textures + "/" + fileName;

            if (AssetDatabase.LoadAssetAtPath<Texture2D>(destination) == null)
            {
                string source = Package + "/" + family + "/" + fileName;
                string guid = AssetDatabase.AssetPathToGUID(source);
                string error = AssetDatabase.MoveAsset(source, destination);

                if (string.IsNullOrEmpty(error) == false || AssetDatabase.AssetPathToGUID(destination) != guid)
                    throw new InvalidOperationException("Texture move failed: " + error);
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(destination);
        }

        private static void RestoreUnusedFloorTexture()
        {
            const string FileName = "Dark_mud_1_Albedo.png";
            string source = Textures + "/" + FileName;
            string folder = Package + "/Dark_mud_1";

            if (AssetDatabase.LoadAssetAtPath<Texture2D>(source) == null)
                return;

            EnsureFolder(folder);
            string guid = AssetDatabase.AssetPathToGUID(source);
            string error = AssetDatabase.MoveAsset(source, folder + "/" + FileName);

            if (string.IsNullOrEmpty(error) == false || AssetDatabase.AssetPathToGUID(folder + "/" + FileName) != guid)
                throw new InvalidOperationException("Previous floor texture restore failed: " + error);
        }

        private static Material CreateMaterial(string name, Color color, Texture2D texture = null)
        {
            string path = Materials + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material != null)
                return material;

            material = new Material(Shader.Find(ShaderName)) { name = name, color = color };
            material.SetFloat("_Smoothness", 0.15f);

            if (texture != null)
                material.SetTexture("_BaseMap", texture);

            AssetDatabase.CreateAsset(material, path);

            return material;
        }

        private static MineModule CreateModule(string name, Vector3 second, Vector3 third, Vector3 fourth,
            Material stone, Material floor, Material wood, Material metal, Material lampMaterial)
        {
            string path = Prefabs + "/" + name + ".prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (existing != null)
            {
                MineModuleVisuals currentVisuals = existing.GetComponent<MineModuleVisuals>();

                if (currentVisuals == null || currentVisuals.GeometryVersion < MineModuleVisuals.CurrentGeometryVersion)
                {
                    GameObject contents = PrefabUtility.LoadPrefabContents(path);
                    MineModule existingModule = contents.GetComponent<MineModule>();
                    MineModuleVisuals visuals = contents.GetComponent<MineModuleVisuals>();

                    if (visuals == null)
                    {
                        GameObject legacyGeometry = new("Geometry");
                        legacyGeometry.transform.SetParent(contents.transform, false);

                        for (int index = contents.transform.childCount - 1; index >= 0; index--)
                        {
                            Transform child = contents.transform.GetChild(index);

                            if (child != existingModule.Entrance && child != existingModule.Exit && child != legacyGeometry.transform)
                                child.SetParent(legacyGeometry.transform, true);
                        }

                        visuals = contents.AddComponent<MineModuleVisuals>();
                    }

                    visuals.Configure(stone, floor, wood, metal, lampMaterial);
                    ModuleGeometryBuilder.Rebuild(existingModule);
                    PrefabUtility.SaveAsPrefabAsset(contents, path);
                    PrefabUtility.UnloadPrefabContents(contents);
                }

                return existing.GetComponent<MineModule>();
            }

            GameObject root = new(name);
            MineModule module = root.AddComponent<MineModule>();
            Transform entrance = new GameObject("Entrance").transform;
            Transform exit = new GameObject("Exit").transform;
            entrance.SetParent(root.transform, false);
            exit.SetParent(root.transform, false);
            exit.SetLocalPositionAndRotation(fourth, Quaternion.LookRotation(fourth - third));
            module.Configure(Vector3.zero, second, third, fourth, entrance, exit);

            root.AddComponent<MineModuleVisuals>().Configure(stone, floor, wood, metal, lampMaterial);
            ModuleGeometryBuilder.Rebuild(module);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);

            return prefab.GetComponent<MineModule>();
        }

        private static void RefreshPreview()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool isLoaded = scene.IsValid() && scene.isLoaded;
            Scene previous = SceneManager.GetActiveScene();

            if (isLoaded == false)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            bool isPreviouslyDirty = scene.isDirty;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.TryGetComponent(out MineRoute route))
                    route.Generate();
            }

            EditorSceneManager.MarkSceneDirty(scene);

            if (isPreviouslyDirty == false)
                EditorSceneManager.SaveScene(scene);

            if (isLoaded == false)
            {
                EditorSceneManager.CloseScene(scene, true);
                SceneManager.SetActiveScene(previous);
            }
        }

        private static void CreateScene(MineModule[] catalog, Material stone, Material metal, Material cartMaterial)
        {
            Scene previous = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.18f, 0.21f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.045f, 0.055f, 0.065f);
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.028f;
            MineRoute route = new GameObject("Mine route - seed and module catalog").AddComponent<MineRoute>();
            route.Configure(catalog, stone);
            route.Generate();
            RailCart cart = CreateCart(route, metal, cartMaterial);
            GameObject playerRoot = new("Player");
            CharacterController controller = playerRoot.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.stepOffset = 0.3f;
            controller.slopeLimit = 50f;
            Camera camera = new GameObject("First person camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.SetParent(playerRoot.transform, false);
            camera.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 120f;
            camera.fieldOfView = 75f;
            camera.gameObject.AddComponent<AudioListener>();
            Light flashlight = camera.gameObject.AddComponent<Light>();
            flashlight.type = LightType.Spot;
            flashlight.range = 22f;
            flashlight.spotAngle = 75f;
            flashlight.innerSpotAngle = 40f;
            flashlight.intensity = 5f;
            flashlight.shadows = LightShadows.Soft;
            PrototypePlayer player = playerRoot.AddComponent<PrototypePlayer>();
            player.Configure(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions"), camera, cart, route);
            CargoLootBuilder.ConfigurePlayer(player, camera, cart);
            playerRoot.AddComponent<FirstPersonCameraEffects>().Configure(player, camera);
            Pose spawn = route.Evaluate(2.5f);
            playerRoot.transform.SetPositionAndRotation(spawn.position + Vector3.up * 0.08f, spawn.rotation);
            new GameObject("Controls and route status").AddComponent<PrototypeHud>().Configure(player, cart, route);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorSceneManager.CloseScene(scene, true);
            SceneManager.SetActiveScene(previous);
        }

        private static RailCart CreateCart(MineRoute route, Material metal, Material cartMaterial)
        {
            string path = Prefabs + "/RailCart.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (prefab == null)
            {
                GameObject root = new("Rail cart");
                CartVisualBuilder.Rebuild(root, metal, cartMaterial);
                Rigidbody body = root.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.useGravity = false;
                root.AddComponent<RailCart>();
                prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                UnityEngine.Object.DestroyImmediate(root);
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            RailCart cart = instance.GetComponent<RailCart>();
            cart.Configure(route);
            cart.ResetPosition();

            return cart;
        }

        private static GameObject CreateBox(Transform parent, string name, Vector3 position, Quaternion rotation, Vector3 size, Material material, bool hasCollider = true)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.SetLocalPositionAndRotation(position, rotation);
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;

            if (hasCollider == false)
                UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());

            return box;
        }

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
