using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace MinePrototype.Editor
{
    public static class ExplorationLocationValidation
    {
        private const float GridStep = 0.75f;
        private static readonly Vector2Int[] Directions = { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };

        public static void Validate(MineRoute route, MineModule[] prefabs)
        {
            StringBuilder report = new();
            Require(route.Modules.Count == 11, "Demo did not produce all 11 modules.");
            HashSet<MineLocationKind> kinds = new();
            float distance = 0f;

            for (int index = 0; index < route.Modules.Count; index++)
            {
                MineModule module = route.Modules[index];

                if (index > 0)
                {
                    Transform previous = route.Modules[index - 1].Exit;
                    Require(Vector3.Distance(previous.position, module.Entrance.position) < 0.002f, "Disconnected rail positions.");
                    Require(Quaternion.Angle(previous.rotation, module.Entrance.rotation) < 0.02f, "Disconnected rail tangents.");
                }

                if (module.TryGetComponent(out MineLocation location))
                {
                    Require(index % 3 == 2, "Location interval was not respected.");
                    Require(kinds.Add(location.Kind), "A location repeats before all three types appear.");
                    report.AppendLine(location.Kind + ": cart stop at route distance " + (distance + module.Length * 0.5f).ToString("F2"));
                }

                report.AppendLine(index + ": " + module.name);
                distance += module.Length;
            }

            Require(kinds.Count == 3, "Missing location type.");
            report.AppendLine("Seed: " + route.Seed + "; modules: " + route.Modules.Count + "; length: " + route.Length.ToString("F2"));

            foreach (MineModule prefab in prefabs)
                ValidatePrefab(prefab, report);

            Directory.CreateDirectory("Library/ExplorationQA");
            File.WriteAllText("Library/ExplorationQA/Report.txt", report.ToString());
            Debug.Log(report.ToString());
        }

        public static void ValidateCart(MineRoute route, RailCart cart)
        {
            cart.ResetPosition();
            int samples = 0;

            for (int step = 0; step < 10000 && cart.IsAtEnd == false; step++)
            {
                cart.Advance(1f, 0.1f);
                Physics.SyncTransforms();
                Vector3 center = cart.transform.TransformPoint(new Vector3(0f, 0.75f, 0f));
                Collider[] overlaps = Physics.OverlapBox(center, new Vector3(0.79f, 0.59f, 0.89f), cart.transform.rotation);

                foreach (Collider overlap in overlaps)
                {
                    if (overlap.gameObject.scene == cart.gameObject.scene && overlap.transform.IsChildOf(cart.transform) == false)
                        Require(false, "Cart body intersects " + overlap.name + " at route distance " + cart.Distance);
                }

                samples++;
            }

            Require(cart.IsAtEnd, "Cart did not reach the route end.");
            float endDistance = cart.Distance;
            cart.Advance(1f, 2f);
            Require(Mathf.Approximately(endDistance, cart.Distance), "Cart passed the end limit.");

            for (int step = 0; step < 10000 && cart.IsAtBeginning == false; step++)
                cart.Advance(-1f, 0.1f);

            Require(cart.IsAtBeginning, "Cart did not return to the entrance.");
            float firstDistance = cart.Distance;
            cart.Advance(-1f, 2f);
            Require(Mathf.Approximately(firstDistance, cart.Distance), "Cart passed the entrance limit.");
            string result = "Cart: " + samples + " forward body-clearance samples across " + route.Modules.Count + " modules; reverse travel and both end limits passed.";
            File.AppendAllText("Library/ExplorationQA/Report.txt", result + Environment.NewLine);
            Debug.Log(result);
        }

        private static void ValidatePrefab(MineModule prefab, StringBuilder report)
        {
            MineModule module = UnityEngine.Object.Instantiate(prefab, new Vector3(5000f, 0f, 5000f), Quaternion.identity);
            GameObject probe = new("Location traversal probe");

            try
            {
                MineLocation location = module.GetComponent<MineLocation>();
                LocationBlueprint plan = new(location.Kind);
                Physics.SyncTransforms();
                Dictionary<Vector2Int, Vector3> nodes = BuildWalkNodes(module, plan);
                Vector2Int first = FindNearest(nodes, module.transform.TransformPoint(new Vector3(1.5f, 0f, 1.5f)));
                Dictionary<Vector2Int, Vector2Int> parents = BuildPaths(nodes, first);
                CharacterController controller = probe.AddComponent<CharacterController>();
                controller.height = 1.8f;
                controller.radius = 0.3f;
                controller.center = Vector3.up * 0.9f;
                controller.stepOffset = 0.3f;
                controller.slopeLimit = 50f;
                int reached = 0;

                foreach (Transform goal in location.ExplorationPoints)
                {
                    Vector2Int last = FindNearest(nodes, goal.position);
                    Require(parents.ContainsKey(last), "Unreachable room: " + location.Kind + " / " + goal.name);
                    List<Vector3> path = new();
                    Vector2Int cursor = last;

                    while (cursor != first)
                    {
                        path.Add(nodes[cursor]);
                        cursor = parents[cursor];
                    }

                    path.Add(nodes[first]);
                    path.Reverse();
                    controller.enabled = false;
                    probe.transform.position = path[0];
                    controller.enabled = true;
                    Physics.SyncTransforms();
                    Traverse(controller, path, location.Kind);
                    path.Reverse();
                    Traverse(controller, path, location.Kind);
                    reached++;
                }

                foreach (Transform child in module.GetComponentsInChildren<Transform>())
                {
                    if (child.name.StartsWith("Decorative", StringComparison.Ordinal))
                        Require(child.GetComponent<Collider>() == null, "Decorative rock has a collider.");
                }

                List<RailVolume> volumes = module.GetVolumes();
                Vector3 side = plan.ExplorationPositions[plan.ExplorationPositions.Length - 1] + Vector3.up * 2f;
                RailVolume roomProbe = new(module.transform.TransformPoint(side), Quaternion.identity, new Vector3(0.25f, 0.5f, 0.25f));
                bool haveRoomVolume = false;

                for (int index = MineModule.GeometrySteps; index < volumes.Count; index++)
                    haveRoomVolume |= RailMath.HaveOverlap(roomProbe, volumes[index]);

                Require(haveRoomVolume, "Side room missing from occupancy bounds.");
                report.AppendLine(location.Kind + ": continuous floor/roof rays; " + nodes.Count + " free capsule samples; " + reached + "/" + location.ExplorationPoints.Count + " exploration targets walked out and back with CharacterController; side bounds present; decorative rocks have no colliders.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(probe);
                UnityEngine.Object.DestroyImmediate(module.gameObject);
            }
        }

        private static Dictionary<Vector2Int, Vector3> BuildWalkNodes(MineModule module, LocationBlueprint plan)
        {
            Dictionary<Vector2Int, Vector3> nodes = new();
            Collider floor = module.transform.Find("Geometry/Continuous floor").GetComponent<Collider>();
            Collider roof = module.transform.Find("Geometry/Continuous ceiling").GetComponent<Collider>();

            foreach (Vector2Int cell in plan.Cells)
            {
                Vector3 center = module.transform.TransformPoint(new Vector3((cell.x + 0.5f) * LocationBlueprint.CellSize, 2f, (cell.y + 0.5f) * LocationBlueprint.CellSize));
                Require(floor.Raycast(new Ray(center, Vector3.down), out RaycastHit floorHit, 3f), "Hole in location floor.");
                Require(roof.Raycast(new Ray(center, Vector3.up), out RaycastHit roofHit, plan.Height), "Hole in location roof.");

                for (int x = 0; x < 2; x++)
                {
                    for (int z = 0; z < 2; z++)
                    {
                        Vector2Int key = cell * 2 + new Vector2Int(x, z);
                        Vector3 origin = module.transform.TransformPoint(new Vector3((key.x + 0.5f) * GridStep, 2.95f, (key.y + 0.5f) * GridStep));

                        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 4f) == false)
                            continue;

                        Vector3 feet = hit.point + Vector3.up * 0.025f;

                        if (Physics.CheckCapsule(feet + Vector3.up * 0.34f, feet + Vector3.up * 1.5f, 0.3f) == false)
                            nodes.Add(key, feet);
                    }
                }
            }

            return nodes;
        }

        private static Dictionary<Vector2Int, Vector2Int> BuildPaths(Dictionary<Vector2Int, Vector3> nodes, Vector2Int first)
        {
            Dictionary<Vector2Int, Vector2Int> parents = new() { { first, first } };
            Queue<Vector2Int> pending = new();
            pending.Enqueue(first);

            while (pending.Count > 0)
            {
                Vector2Int current = pending.Dequeue();

                foreach (Vector2Int direction in Directions)
                {
                    Vector2Int next = current + direction;

                    if (parents.ContainsKey(next) || nodes.TryGetValue(next, out Vector3 target) == false || Mathf.Abs(target.y - nodes[current].y) > 0.26f)
                        continue;

                    Vector3 origin = nodes[current];
                    origin.y = Mathf.Max(origin.y, target.y);
                    Vector3 offset = Vector3.ProjectOnPlane(target - origin, Vector3.up);

                    if (Physics.CapsuleCast(origin + Vector3.up * 0.34f, origin + Vector3.up * 1.5f, 0.3f, offset.normalized, offset.magnitude))
                        continue;

                    parents.Add(next, current);
                    pending.Enqueue(next);
                }
            }

            return parents;
        }

        private static Vector2Int FindNearest(Dictionary<Vector2Int, Vector3> nodes, Vector3 point)
        {
            Vector2Int result = default;
            float distance = float.PositiveInfinity;

            foreach (KeyValuePair<Vector2Int, Vector3> node in nodes)
            {
                float candidate = Vector3.SqrMagnitude(node.Value - point);

                if (candidate < distance)
                {
                    result = node.Key;
                    distance = candidate;
                }
            }

            Require(distance < 1f, "No standing space near exploration point: " + point);

            return result;
        }

        private static void Traverse(CharacterController controller, List<Vector3> path, MineLocationKind kind)
        {
            foreach (Vector3 target in path)
            {
                for (int step = 0; step < 40; step++)
                {
                    Vector3 offset = Vector3.ProjectOnPlane(target - controller.transform.position, Vector3.up);

                    if (offset.magnitude < 0.08f)
                        break;

                    controller.Move(Vector3.ClampMagnitude(offset, 0.08f) + Vector3.down * 0.04f);
                }

                Require(Vector3.ProjectOnPlane(target - controller.transform.position, Vector3.up).magnitude < 0.12f, "CharacterController blocked in " + kind + " near " + target);
                Require(Mathf.Abs(target.y - controller.transform.position.y) < 0.3f, "CharacterController left walk surface in " + kind);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (condition == false)
                throw new InvalidOperationException(message);
        }
    }
}
