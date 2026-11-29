using System.Collections.Generic;
using UnityEngine;

namespace MinePrototype.Editor
{
    public static class LocationGeometryBuilder
    {
        private const float WallThickness = 0.5f;
        private const float CollisionInset = 0.7f;
        private const float RoofClearance = 0.8f;
        private const float SleeperInterval = 0.9f;
        private const float RockAngle = 23f;

        public static void Rebuild(MineModule module, LocationBlueprint plan)
        {
            ModelBakeBuilder.RemoveBaked(module.gameObject);
            BlenderKitBuilder.Remove(module.gameObject);
            BlenderCaveBuilder.Remove(module.gameObject);
            Transform crafted = module.transform.Find("Crafted mine details");

            if (crafted != null)
                Object.DestroyImmediate(crafted.gameObject);

            Transform previous = module.transform.Find("Geometry");

            if (previous != null)
                Object.DestroyImmediate(previous.gameObject);

            MineModuleVisuals materials = module.GetComponent<MineModuleVisuals>();
            Transform geometry = new GameObject("Geometry").transform;
            geometry.SetParent(module.transform, false);
            CreateSurface(geometry, "Continuous floor", LocationShellBuilder.BuildSurface(plan, module.name + "Floor", false, false), materials.Floor, true);
            Mesh roof = LocationShellBuilder.BuildSurface(plan, module.name + "Roof", true, false);
            GameObject ceiling = CreateSurface(geometry, "Continuous ceiling", roof, materials.Stone, false);
            ceiling.AddComponent<MeshCollider>().sharedMesh = LocationShellBuilder.BuildSurface(plan, module.name + "CollisionRoof", true, true);
            BuildBoundary(geometry, plan, materials.Stone);
            BuildTrack(module, geometry, materials);
            BuildRoofRocks(geometry, plan, materials.Stone);
            BuildPortalFrames(geometry, plan.Length, materials.Wood);
            LocationPropsBuilder.Build(geometry, plan, materials);
            Transform points = new GameObject("Exploration points").transform;
            points.SetParent(geometry, false);
            List<Transform> goals = new();
            List<Transform> futurePoints = new();

            foreach (Vector3 position in plan.ExplorationPositions)
                goals.Add(CreateMarker(points, "Walk target " + goals.Count, position));

            foreach (Vector3 position in plan.LootPositions)
                futurePoints.Add(CreateMarker(points, "Future loot point " + futurePoints.Count, position));

            CreateMarker(points, "Cart stopping bay", new Vector3(0f, 0.1f, plan.Length * 0.5f));
            module.GetComponent<MineLocation>().Configure(plan.Kind, plan.OccupiedBounds, goals.ToArray(), futurePoints.ToArray());
            module.RefreshConnectors();
            LootDemoBuilder.Populate(module);
            MineCraftBuilder.Apply(module);
            ModelBakeBuilder.PublishGenerated(module.gameObject);
        }

        public static GameObject CreateBox(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool haveCollider = false, Quaternion? rotation = null)
        {
            GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.SetLocalPositionAndRotation(position, rotation ?? Quaternion.identity);
            item.transform.localScale = size;
            item.GetComponent<Renderer>().sharedMaterial = material;

            if (haveCollider == false)
                Object.DestroyImmediate(item.GetComponent<Collider>());

            return item;
        }

        public static void CreateLight(Transform parent, string name, Vector3 position, Color color)
        {
            GameObject root = new(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;
            Light light = root.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = 13f;
            light.intensity = 4f;
            light.shadows = LightShadows.None;
        }

        private static GameObject CreateSurface(Transform parent, string name, Mesh mesh, Material material, bool haveCollider)
        {
            GameObject item = new(name);
            item.transform.SetParent(parent, false);
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            item.AddComponent<MeshRenderer>().sharedMaterial = material;

            if (haveCollider)
                item.AddComponent<MeshCollider>().sharedMesh = mesh;

            return item;
        }

        private static Transform CreateMarker(Transform parent, string name, Vector3 position)
        {
            Transform marker = new GameObject(name).transform;
            marker.SetParent(parent, false);
            marker.localPosition = position;

            return marker;
        }

        private static void BuildBoundary(Transform geometry, LocationBlueprint plan, Material stone)
        {
            int min = 0;
            int max = 0;

            foreach (Vector2Int cell in plan.Cells)
            {
                min = Mathf.Min(min, cell.x);
                max = Mathf.Max(max, cell.x);
            }

            System.Random random = new(3109 + (int)plan.Kind);

            for (int direction = 0; direction < 2; direction++)
            {
                bool isForward = direction == 0;
                int firstLine = isForward ? min : 0;
                int lastLine = isForward ? max + 1 : plan.LengthCells;
                int firstCell = isForward ? 0 : min;
                int lastCell = isForward ? plan.LengthCells - 1 : max;

                for (int line = firstLine; line <= lastLine; line++)
                {
                    int cursor = firstCell;

                    while (cursor <= lastCell)
                    {
                        if (TryGetBoundary(plan, isForward, line, cursor, out int sign, out float height) == false)
                        {
                            cursor++;
                            continue;
                        }

                        int first = cursor++;

                        while (cursor <= lastCell && TryGetBoundary(plan, isForward, line, cursor, out int nextSign, out float nextHeight)
                            && nextSign == sign && Mathf.Approximately(height, nextHeight))
                            cursor++;

                        BuildWall(geometry, plan, isForward, line, first, cursor, sign, height, stone, random);
                    }
                }
            }
        }

        private static bool TryGetBoundary(LocationBlueprint plan, bool isForward, int line, int cell, out int sign, out float height)
        {
            bool first = isForward ? plan.HasCell(line - 1, cell) : plan.HasCell(cell, line - 1);
            bool second = isForward ? plan.HasCell(line, cell) : plan.HasCell(cell, line);
            sign = first ? 1 : -1;
            height = plan.GetHeight(isForward ? cell : first ? line - 1 : line);

            if (isForward == false && (line == 0 || line == plan.LengthCells) && cell >= -3 && cell < 3)
                return false;

            return first != second;
        }

        private static void BuildWall(Transform parent, LocationBlueprint plan, bool isForward, int line, int first, int last, int sign,
            float height, Material stone, System.Random random)
        {
            float length = (last - first) * LocationBlueprint.CellSize;
            float along = (first + last) * LocationBlueprint.CellSize * 0.5f;
            Vector3 normal = sign * (isForward ? Vector3.right : Vector3.forward);
            Vector3 boundary = isForward ? new Vector3(line * LocationBlueprint.CellSize, 0f, along) : new Vector3(along, 0f, line * LocationBlueprint.CellSize);
            Vector3 size = isForward ? new Vector3(WallThickness, height - LocationBlueprint.FloorHeight, length + WallThickness)
                : new Vector3(length + WallThickness, height - LocationBlueprint.FloorHeight, WallThickness);
            Vector3 center = boundary + WallThickness * 0.5f * normal + (height + LocationBlueprint.FloorHeight) * 0.5f * Vector3.up;
            CreateBox(parent, "Closed rock backing", center, size, stone);
            GameObject collision = new("Smooth room boundary");
            collision.transform.SetParent(parent, false);
            collision.transform.localPosition = boundary + (WallThickness * 0.5f - CollisionInset) * normal
                + (height - RoofClearance + LocationBlueprint.FloorHeight) * 0.5f * Vector3.up;
            size.y -= RoofClearance;
            collision.AddComponent<BoxCollider>().size = size;

            for (float distance = 0.8f; distance < length - 0.5f; distance += 1.9f)
            {
                Vector3 position = boundary + (distance - length * 0.5f) * (isForward ? Vector3.forward : Vector3.right);

                if (position.z < 2f || position.z > plan.Length - 2f)
                    continue;

                for (float vertical = 0.8f; vertical < height; vertical += 1.6f)
                {
                    Quaternion rotation = Quaternion.Euler(Sample(random, -RockAngle, RockAngle), Sample(random, -RockAngle, RockAngle) + (isForward ? 0f : 90f), Sample(random, -RockAngle, RockAngle));
                    Vector3 rockSize = new(Sample(random, 0.6f, 1f), Sample(random, 1.3f, 2f), Sample(random, 1.7f, 2.5f));
                    rockSize = RockMath.FitExtent(rockSize, rotation, isForward ? 0 : 2, 0.55f);
                    Vector3 rockPosition = position - normal * 0.1f + Vector3.up * Mathf.Min(height - 0.6f, vertical + Sample(random, -0.3f, 0.3f));
                    CreateBox(parent, "Decorative wall rock", rockPosition, rockSize, stone, false, rotation);
                }
            }
        }

        private static void BuildRoofRocks(Transform parent, LocationBlueprint plan, Material material)
        {
            System.Random random = new(8161 + (int)plan.Kind);

            foreach (Vector2Int cell in plan.Cells)
            {
                if (cell.y < 2 || cell.y >= plan.LengthCells - 2 || (cell.x + cell.y) % 2 != 0)
                    continue;

                Quaternion rotation = Quaternion.Euler(Sample(random, -RockAngle, RockAngle), Sample(random, -RockAngle, RockAngle), Sample(random, -RockAngle, RockAngle));
                Vector3 size = new(Sample(random, 2.3f, 3f), Sample(random, 0.5f, 0.9f), Sample(random, 2.3f, 3f));
                size = RockMath.FitExtent(size, rotation, 1, 0.55f);
                size = RockMath.FitExtent(size, rotation, 0, 1.3f);
                size = RockMath.FitExtent(size, rotation, 2, 1.3f);
                Vector3 position = new((cell.x + 0.5f) * LocationBlueprint.CellSize, plan.GetHeight(cell.y) - 0.1f, (cell.y + 0.5f) * LocationBlueprint.CellSize);
                CreateBox(parent, "Decorative roof rock", position, size, material, false, rotation);
            }
        }

        private static void BuildTrack(MineModule module, Transform parent, MineModuleVisuals materials)
        {
            for (int index = 0; index < MineModule.GeometrySteps; index++)
            {
                Pose first = module.EvaluateParameter((float)index / MineModule.GeometrySteps);
                Pose last = module.EvaluateParameter((float)(index + 1) / MineModule.GeometrySteps);
                Vector3 center = module.transform.InverseTransformPoint((first.position + last.position) * 0.5f);
                Quaternion rotation = Quaternion.Inverse(module.transform.rotation) * Quaternion.LookRotation(last.position - first.position);

                for (int side = -1; side <= 1; side += 2)
                    CreateBox(parent, "Rail", center + rotation * new Vector3(side * MineModule.TrackGauge * 0.5f, 0.12f, 0f),
                        new Vector3(0.12f, 0.12f, Vector3.Distance(first.position, last.position) + 0.08f), materials.Metal, false, rotation);
            }

            for (float distance = SleeperInterval * 0.5f; distance < module.Length; distance += SleeperInterval)
            {
                Pose pose = module.Evaluate(distance);
                GameObject sleeper = CreateBox(parent, "Sleeper", module.transform.InverseTransformPoint(pose.position) + new Vector3(0f, 0.015f, 0f),
                    new Vector3(1.8f, 0.1f, 0.22f), materials.Wood, false, Quaternion.Inverse(module.transform.rotation) * pose.rotation);
                SleeperSurfaceBuilder.Configure(sleeper, materials.Wood);
            }
        }

        private static void BuildPortalFrames(Transform parent, float length, Material wood)
        {
            foreach (float longitudinal in new[] { 1f, length - 1f })
            {
                for (int side = -1; side <= 1; side += 2)
                    CreateBox(parent, "Entrance support", new Vector3(side * 4.3f, 2.1f, longitudinal), new Vector3(0.48f, 4.2f, 0.48f), wood, true);

                CreateBox(parent, "Entrance crossbeam", new Vector3(0f, 4.22f, longitudinal), new Vector3(8.8f, 0.56f, 0.56f), wood, true);
            }
        }

        private static float Sample(System.Random random, float min, float max) =>
            Mathf.Lerp(min, max, (float)random.NextDouble());
    }
}
