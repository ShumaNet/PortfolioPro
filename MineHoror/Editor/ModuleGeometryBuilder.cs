using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MinePrototype.Editor
{
    public static class ModuleGeometryBuilder
    {
        private const float SegmentOverlap = 0.08f;
        private const float RailHeight = 0.12f;
        private const float RailThickness = 0.12f;
        private const float SleeperInterval = 0.9f;
        private const float LampRange = 11f;
        private const float RockDepth = 0.6f;
        private const float RockLength = 1.5f;
        private const float RockHeight = 1.7f;
        private const float RockAngle = 8f;
        private const int RockSeed = 1729;
        private const int RoofSeed = 3067;
        private const int RoofColumnCount = 5;
        private const float RoofSpacing = 1.6f;
        private const float RoofColumnSpacing = 1.85f;
        private const float RoofBlockWidth = 2.2f;
        private const float RoofBlockDepth = 0.35f;
        private const float RoofBlockHeight = 4.48f;
        private const float RoofJitter = 0.08f;
        private const float RoofOverlap = 0.3f;
        private const float RoofSeamClearance = 0.1f;
        private const float SeamRockOffset = 0.08f;
        private const float SeamRockDepth = 0.45f;
        private const float SeamRockLength = 1f;
        private const float SeamRockHeight = 2.1f;
        private const float SeamRockAngle = 4f;
        private const int RubbleSeed = 4217;
        private const float BoulderAngle = 26f;
        private const float WallExtentLimit = 0.75f;
        private const float RoofExtentLimit = 0.65f;
        private const int SupportCount = 2;
        private const float TunnelHalfWidth = MineModule.TunnelWidth * 0.5f;
        private const float WallRockHorizontal = TunnelHalfWidth + 0.05f;
        private const float SupportHorizontal = TunnelHalfWidth - 0.2f;
        private const float SupportHeight = 4.2f;
        private const float SupportThickness = 0.48f;
        private const float CrossbeamHeight = 4.1f;
        private const float CrossbeamThickness = 0.56f;
        private const float CrossbeamWidth = MineModule.TunnelWidth - 0.2f;
        private const float SupportClearance = 0.08f;
        private const float SupportStoneExtent = 0.4f;
        private const float SupportStoneFront = SupportHorizontal + SupportThickness * 0.5f + SupportClearance;

        [MenuItem("Mine Prototype/Apply Support Thickness")]
        public static void ApplySupportThickness()
        {
            string[] names = { "Straight", "TurnLeft", "TurnRight" };

            foreach (string name in names)
            {
                string path = "Assets/_Project/Prefabs/" + name + ".prefab";
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                RefreshSupportFrames(root.GetComponent<MineModule>());
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }

            Scene scene = SceneManager.GetSceneByPath(PrototypeBuilder.ScenePath);
            bool isLoaded = scene.IsValid() && scene.isLoaded;

            if (isLoaded == false)
                scene = EditorSceneManager.OpenScene(PrototypeBuilder.ScenePath, OpenSceneMode.Additive);

            bool isPreviouslyDirty = scene.isDirty;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MineModule module in root.GetComponentsInChildren<MineModule>(true))
                    RefreshSupportFrames(module);
            }

            EditorSceneManager.MarkSceneDirty(scene);

            if (isPreviouslyDirty == false)
                EditorSceneManager.SaveScene(scene);

            if (isLoaded == false)
                EditorSceneManager.CloseScene(scene, true);

            AssetDatabase.SaveAssets();
            Debug.Log("Support posts: 0.48 m; crossbeams: 0.56 m. Existing materials and rail geometry preserved.");
        }

        public static void RefreshSupportFrames(MineModule module)
        {
            Transform geometry = module.transform.Find("Geometry");

            foreach (Transform item in geometry)
            {
                if (item.name == "Support")
                    item.localScale = new Vector3(SupportThickness, SupportHeight, SupportThickness);
                else if (item.name == "Crossbeam")
                    item.localScale = new Vector3(CrossbeamWidth, CrossbeamThickness, CrossbeamThickness);
            }

            PreserveSupportClearance(module, geometry);
        }

        public static void Rebuild(MineModule module)
        {
            ModelBakeBuilder.RemoveBaked(module.gameObject);
            BlenderKitBuilder.Remove(module.gameObject);
            BlenderCaveBuilder.Remove(module.gameObject);
            Transform crafted = module.transform.Find("Crafted mine details");

            if (crafted != null)
                Object.DestroyImmediate(crafted.gameObject);

            MineModuleVisuals visuals = module.GetComponent<MineModuleVisuals>();
            Material stone = visuals.Stone;
            Material floor = visuals.Floor;
            Material wood = visuals.Wood;
            Material metal = visuals.Metal;
            Material lampMaterial = visuals.Lamp;
            Transform previous = module.transform.Find("Geometry");

            if (previous != null)
                Object.DestroyImmediate(previous.gameObject);

            GameObject geometry = new("Geometry");
            geometry.transform.SetParent(module.transform, false);
            module.RefreshConnectors();
            GameObject shell = new("Continuous closed tunnel shell");
            shell.transform.SetParent(geometry.transform, false);
            Mesh mesh = TunnelShellBuilder.Build(module);
            shell.AddComponent<MeshFilter>().sharedMesh = mesh;
            shell.AddComponent<MeshRenderer>().sharedMaterials = new[] { stone, floor };
            shell.AddComponent<MeshCollider>().sharedMesh = TunnelShellBuilder.Build(module, true);
            System.Random random = new(RockSeed);

            for (int index = 0; index < MineModule.GeometrySteps; index++)
            {
                Pose first = module.EvaluateParameter((float)index / MineModule.GeometrySteps);
                Pose last = module.EvaluateParameter((float)(index + 1) / MineModule.GeometrySteps);
                Quaternion rotation = Quaternion.LookRotation(last.position - first.position);
                Vector3 center = (first.position + last.position) * 0.5f;
                float length = Vector3.Distance(first.position, last.position) + SegmentOverlap;
                for (int side = -1; side <= 1; side += 2)
                {
                    CreateBox(geometry.transform, "Rail", center + rotation * new Vector3(side * MineModule.TrackGauge * 0.5f, RailHeight, 0f), rotation,
                        new Vector3(RailThickness, RailThickness, length), metal, false);
                }

                if (index > 1 && index < MineModule.GeometrySteps - 2 && index % 2 == 0)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int row = 0; row < 3; row++)
                        {
                            Vector3 rockPosition = new(side * WallRockHorizontal, 0.7f + row * 1.45f + Sample(random, -0.4f, 0.4f), Sample(random, -0.25f, 0.25f));
                            Vector3 size = new(RockDepth * Sample(random, 1.1f, 1.8f), RockHeight * Sample(random, 0.75f, 1.35f), RockLength * Sample(random, 0.7f, 1.4f));
                            Quaternion tilt = Quaternion.Euler(Sample(random, -BoulderAngle, BoulderAngle), Sample(random, -BoulderAngle, BoulderAngle), Sample(random, -BoulderAngle, BoulderAngle));
                            size = RockMath.FitExtent(size, tilt, 0, WallExtentLimit);
                            CreateBox(geometry.transform, "Rough wall rock", center + rotation * rockPosition, rotation * tilt, size, stone, false);
                        }
                    }

                    Quaternion roofTilt = Quaternion.Euler(Sample(random, -RockAngle, RockAngle), Sample(random, -RockAngle, RockAngle), Sample(random, -RockAngle, RockAngle));
                    CreateBox(geometry.transform, "Rough roof rock", center + rotation * new Vector3(Sample(random, -1.4f, 1.4f), 4.4f, 0f), rotation * roofTilt,
                        new Vector3(2f, RockDepth, RockLength), stone, false);
                }
            }

            for (float distance = SleeperInterval * 0.5f; distance < module.Length; distance += SleeperInterval)
            {
                Pose pose = module.Evaluate(distance);
                CreateBox(geometry.transform, "Sleeper", pose.position + pose.rotation * new Vector3(0f, 0.015f, 0f), pose.rotation,
                    new Vector3(1.8f, 0.1f, 0.22f), wood, false);
            }

            BuildRoofCoverage(module, geometry.transform, stone);
            BuildSeamCoverage(module, geometry.transform, stone);
            BuildFloorRubble(module, geometry.transform, stone);
            PreserveSupportClearance(module, geometry.transform);

            for (int index = 0; index < SupportCount; index++)
            {
                Pose pose = module.Evaluate(module.Length * (0.25f + index * 0.5f));

                for (int side = -1; side <= 1; side += 2)
                    CreateBox(geometry.transform, "Support", pose.position + pose.rotation * new Vector3(side * SupportHorizontal, SupportHeight * 0.5f, 0f), pose.rotation,
                        new Vector3(SupportThickness, SupportHeight, SupportThickness), wood);

                CreateBox(geometry.transform, "Crossbeam", pose.position + pose.rotation * new Vector3(0f, CrossbeamHeight, 0f), pose.rotation,
                    new Vector3(CrossbeamWidth, CrossbeamThickness, CrossbeamThickness), wood);
                GameObject lamp = CreateBox(geometry.transform, "Amber lamp", pose.position + pose.rotation * new Vector3(SupportHorizontal - 0.2f, 3f, 0f), pose.rotation,
                    new Vector3(0.18f, 0.3f, 0.18f), lampMaterial, false);
                Light light = lamp.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.73f, 0.43f);
                light.intensity = 3f;
                light.range = LampRange;
                light.shadows = LightShadows.None;
            }

            visuals.ConfirmGeometry();
            MineCraftBuilder.Apply(module);
            ModelBakeBuilder.PublishGenerated(module.gameObject);
        }

        private static void BuildRoofCoverage(MineModule module, Transform parent, Material material)
        {
            System.Random random = new(RoofSeed);
            int rowCount = Mathf.CeilToInt(module.Length / RoofSpacing);
            float rowLength = module.Length / rowCount;

            for (int row = 0; row < rowCount; row++)
            {
                Pose pose = module.Evaluate((row + 0.5f) * rowLength);
                bool isBoundary = row == 0 || row == rowCount - 1;
                float length = isBoundary ? rowLength - RoofSeamClearance : rowLength + RoofOverlap;

                for (int column = 0; column < RoofColumnCount; column++)
                {
                    float horizontal = (column - (RoofColumnCount - 1) * 0.5f) * RoofColumnSpacing + Sample(random, -RoofJitter, RoofJitter);
                    Vector3 position = new(horizontal, RoofBlockHeight + Sample(random, -RoofJitter, RoofJitter), 0f);
                    float pitch = isBoundary ? 0f : Sample(random, -BoulderAngle, BoulderAngle);
                    float yaw = isBoundary ? 0f : Sample(random, -BoulderAngle, BoulderAngle);
                    Quaternion tilt = Quaternion.Euler(pitch, yaw, Sample(random, -BoulderAngle, BoulderAngle));
                    Vector3 size = new(RoofBlockWidth * Sample(random, 0.8f, 1.25f), RoofBlockDepth * Sample(random, 1.4f, 2.5f), length * Sample(random, 0.9f, 1.25f));
                    size = RockMath.FitExtent(size, tilt, 1, RoofExtentLimit);
                    CreateBox(parent, "Roof coverage rock", pose.position + pose.rotation * position, pose.rotation * tilt, size, material, false);
                }
            }
        }

        private static void BuildSeamCoverage(MineModule module, Transform parent, Material material)
        {
            System.Random random = new(RoofSeed + RockSeed);

            for (int end = 0; end < 2; end++)
            {
                Pose pose = module.Evaluate(end == 0 ? 0f : module.Length);
                float longitudinal = end == 0 ? SeamRockOffset : -SeamRockOffset;

                for (int side = -1; side <= 1; side += 2)
                {
                    for (int row = 0; row < 2; row++)
                    {
                        float height = 1.05f + row * 2f + Sample(random, -RoofJitter, RoofJitter);
                        Vector3 position = new(side * WallRockHorizontal, height, longitudinal);
                        Quaternion tilt = Quaternion.Euler(Sample(random, -SeamRockAngle, SeamRockAngle), Sample(random, -BoulderAngle, BoulderAngle), Sample(random, -BoulderAngle, BoulderAngle));
                        Vector3 size = new(SeamRockDepth * Sample(random, 1.2f, 2f), SeamRockHeight * Sample(random, 0.9f, 1.2f), SeamRockLength * Sample(random, 1f, 1.3f));
                        size = RockMath.FitExtent(size, tilt, 0, WallExtentLimit);
                        CreateBox(parent, "Seam transition rock", pose.position + pose.rotation * position, pose.rotation * tilt,
                            size, material, false);
                    }
                }

                for (int column = 0; column < 4; column++)
                {
                    Quaternion tilt = Quaternion.Euler(Sample(random, -BoulderAngle, BoulderAngle), Sample(random, -BoulderAngle, BoulderAngle), Sample(random, -BoulderAngle, BoulderAngle));
                    Vector3 size = new(Sample(random, 1.8f, 2.4f), Sample(random, 0.5f, 0.8f), Sample(random, 1.1f, 1.5f));
                    size = RockMath.FitExtent(size, tilt, 1, RoofExtentLimit);
                    Vector3 position = new((column - 1.5f) * 2.1f, RoofBlockHeight, longitudinal);
                    CreateBox(parent, "Seam roof bridge rock", pose.position + pose.rotation * position, pose.rotation * tilt, size, material, false);
                }
            }
        }

        private static void BuildFloorRubble(MineModule module, Transform parent, Material material)
        {
            int seed = RubbleSeed + Mathf.RoundToInt(module.Length * 100f + module.Exit.localPosition.x * 17f);
            System.Random random = new(seed);
            int clusterCount = random.Next(2, 5);

            for (int cluster = 0; cluster < clusterCount; cluster++)
            {
                float distance = Sample(random, 1f, module.Length - 1f);
                float side = random.NextDouble() < 0.5 ? -1f : 1f;
                float horizontal = Sample(random, TunnelHalfWidth - 0.75f, TunnelHalfWidth - 0.4f);
                int stoneCount = random.Next(2, 6);

                for (int index = 0; index < stoneCount; index++)
                {
                    Pose pose = module.Evaluate(distance + Sample(random, -0.65f, 0.65f));
                    Vector3 position = new(side * Mathf.Clamp(horizontal + Sample(random, -0.2f, 0.2f), TunnelHalfWidth - 0.85f, TunnelHalfWidth - 0.25f), 0.02f, 0f);
                    float scale = Sample(random, 0.12f, 0.5f);
                    Vector3 size = new(scale, scale * Sample(random, 0.4f, 0.7f), scale * Sample(random, 0.7f, 1.4f));
                    Quaternion rotation = Quaternion.Euler(Sample(random, -RockAngle, RockAngle), Sample(random, 0f, 180f), Sample(random, -RockAngle, RockAngle));
                    CreateBox(parent, "Decorative rubble - no collider", pose.position + pose.rotation * position, pose.rotation * rotation, size, material, false);
                }
            }
        }

        private static void PreserveSupportClearance(MineModule module, Transform geometry)
        {
            for (int index = 0; index < SupportCount; index++)
            {
                Pose frame = module.Evaluate(module.Length * (0.25f + index * 0.5f));
                Quaternion inverse = Quaternion.Inverse(frame.rotation);

                foreach (Transform stone in geometry)
                {
                    if (stone.name.Contains("rock") == false)
                        continue;

                    RailVolume volume = new(stone.position, stone.rotation, stone.localScale * 0.5f);
                    bool haveIntersection = false;

                    for (int side = -1; side <= 1; side += 2)
                    {
                        RailVolume post = new(frame.position + frame.rotation * new Vector3(side * SupportHorizontal, SupportHeight * 0.5f, 0f), frame.rotation,
                            new Vector3(SupportThickness * 0.5f + SupportClearance, SupportHeight * 0.5f + SupportClearance, SupportThickness * 0.5f + SupportClearance));
                        haveIntersection |= RailMath.HaveOverlap(volume, post);
                    }

                    RailVolume beam = new(frame.position + frame.rotation * new Vector3(0f, CrossbeamHeight, 0f), frame.rotation,
                        new Vector3(CrossbeamWidth * 0.5f + SupportClearance, CrossbeamThickness * 0.5f + SupportClearance, CrossbeamThickness * 0.5f + SupportClearance));
                    haveIntersection |= RailMath.HaveOverlap(volume, beam);

                    if (haveIntersection == false)
                        continue;

                    Vector3 position = inverse * (stone.position - frame.position);
                    Quaternion rotation = inverse * stone.rotation;

                    if (stone.name.Contains("roof") || stone.name.Contains("Roof"))
                    {
                        stone.localScale = RockMath.FitExtent(stone.localScale, rotation, 1, 0.5f);
                        position.y = CrossbeamHeight + CrossbeamThickness * 0.5f + SupportClearance + RockMath.CalculateExtent(stone.localScale, rotation, 1);
                    }
                    else
                    {
                        stone.localScale = RockMath.FitExtent(stone.localScale, rotation, 0, SupportStoneExtent);
                        position.x = Mathf.Sign(position.x) * (SupportStoneFront + RockMath.CalculateExtent(stone.localScale, rotation, 0));
                    }

                    stone.position = frame.position + frame.rotation * position;
                }
            }
        }

        private static float Sample(System.Random random, float min, float max) =>
            Mathf.Lerp(min, max, (float)random.NextDouble());

        private static GameObject CreateBox(Transform parent, string name, Vector3 position, Quaternion rotation, Vector3 size, Material material, bool hasCollider = true)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.SetPositionAndRotation(position, rotation);
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;

            if (name == "Sleeper")
                SleeperSurfaceBuilder.Configure(box, material);

            if (hasCollider == false)
                Object.DestroyImmediate(box.GetComponent<Collider>());

            return box;
        }
    }
}
