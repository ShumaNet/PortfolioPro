using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MinePrototype.Editor
{
    public static class PrototypeValidation
    {
        private const string ReportPath = "Library/MinePrototypeValidation.txt";
        private const int SeedCount = 20;
        private const float PositionTolerance = 0.002f;
        private const float AngleTolerance = 0.02f;
        private const float SampleStep = 0.5f;
        [MenuItem("Mine Prototype/Validate Generation And Rails")]
        public static void Validate()
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            GameObject root = new("Validation route");
            SceneManager.MoveGameObjectToScene(root, scene);

            try
            {
                MineModule[] catalog =
                {
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Straight.prefab").GetComponent<MineModule>(),
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/TurnLeft.prefab").GetComponent<MineModule>(),
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/TurnRight.prefab").GetComponent<MineModule>()
                };
                MineRoute route = root.AddComponent<MineRoute>();
                route.Configure(catalog, AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Tunnel stone.mat"));
                StringBuilder report = new();
                int moduleTotal = 0;

                foreach (MineModule module in catalog)
                    ValidateShell(module, scene);

                for (int seed = 0; seed < SeedCount; seed++)
                {
                    route.Generate(seed);
                    Require(route.Modules.Count > 1, "Generation produced too few modules");
                    string signature = GetSignature(route);
                    float length = route.Length;
                    route.Generate(seed);
                    Require(signature == GetSignature(route) && Mathf.Abs(length - route.Length) < PositionTolerance, "Seed is not deterministic");

                    for (int index = 1; index < route.Modules.Count; index++)
                    {
                        MineModule previous = route.Modules[index - 1];
                        MineModule next = route.Modules[index];
                        Pose exit = previous.Evaluate(previous.Length);
                        Pose entrance = next.Evaluate(0f);
                        Require(Vector3.Distance(exit.position, entrance.position) < PositionTolerance, "Rail seam position");
                        Require(Quaternion.Angle(exit.rotation, entrance.rotation) < AngleTolerance, "Rail seam direction");
                    }

                    for (int index = 0; index < route.Modules.Count; index++)
                    {
                        for (int otherIndex = index + 2; otherIndex < route.Modules.Count; otherIndex++)
                        {
                            foreach (RailVolume first in route.Modules[index].GetVolumes())
                            {
                                foreach (RailVolume second in route.Modules[otherIndex].GetVolumes())
                                    Require(RailMath.HaveOverlap(first, second) == false, "Nonadjacent tunnel volumes overlap");
                            }
                        }
                    }

                    Pose previousSample = route.Evaluate(0f);

                    for (float distance = SampleStep; distance < route.Length; distance += SampleStep)
                    {
                        Pose sample = route.Evaluate(distance);
                        float displacement = Vector3.Distance(previousSample.position, sample.position);
                        Require(displacement > SampleStep * 0.98f && displacement < SampleStep * 1.02f, "Distance mapping discontinuity");
                        previousSample = sample;
                    }

                    MineModule overlapping = UnityEngine.Object.Instantiate(catalog[0]);
                    overlapping.transform.SetPositionAndRotation(route.Modules[0].transform.position, route.Modules[0].transform.rotation);
                    Require(route.CanAppend(overlapping) == false, "Collision rejection failed");
                    UnityEngine.Object.DestroyImmediate(overlapping.gameObject);
                    moduleTotal += route.Modules.Count;
                    report.AppendLine($"Seed {seed}: {route.Modules.Count} modules, {route.Length:F2} metres, {route.Status}");
                }

                RailCart cart = new GameObject("Validation cart").AddComponent<RailCart>();
                cart.transform.SetParent(root.transform);
                cart.Configure(route);
                cart.ResetPosition();
                float before = cart.Distance;
                cart.Advance(-1f, 1f);
                Require(cart.Distance < before, "Reverse input did not move cart backward");
                cart.Advance(1f, 10000f);
                Require(cart.IsAtEnd, "Cart failed to clamp at end");
                Pose expected = route.Evaluate(cart.Distance);
                Require(Vector3.Distance(cart.transform.position, expected.position) < PositionTolerance, "Cart left rail path");
                Require(Quaternion.Angle(cart.transform.rotation, expected.rotation) < AngleTolerance, "Cart orientation differs from rail");

                while (cart.IsAtBeginning == false)
                {
                    cart.Advance(-1f, SampleStep);
                    Pose reversePose = route.Evaluate(cart.Distance);
                    Require(Vector3.Distance(cart.transform.position, reversePose.position) < PositionTolerance, "Reverse cart left path");
                    Require(Quaternion.Angle(cart.transform.rotation, reversePose.rotation) < AngleTolerance, "Reverse cart flipped orientation");
                }

                float beginning = cart.Distance;
                cart.Advance(-1f, 10000f);
                Require(Mathf.Approximately(beginning, cart.Distance), "Cart failed to clamp at beginning");
                cart.Advance(0f, 10000f);
                Require(Mathf.Approximately(beginning, cart.Distance), "Idle cart moved");
                report.AppendLine($"PASS: closed shell topology and interior wall/floor/roof raycasts for all prefabs; {SeedCount} deterministic seeds, {moduleTotal} modules; seams, gauge frames, OBB rejection, arc length, bidirectional cart and both end clamps.");
                File.WriteAllText(ReportPath, report.ToString());
                Debug.Log(report.ToString());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static string GetSignature(MineRoute route)
        {
            StringBuilder signature = new();

            foreach (MineModule module in route.Modules)
                signature.Append(module.name);

            return signature.ToString();
        }

        private static void ValidateShell(MineModule prefab, Scene scene)
        {
            MineModule instance = UnityEngine.Object.Instantiate(prefab);
            SceneManager.MoveGameObjectToScene(instance.gameObject, scene);

            try
            {
                MeshCollider collider = instance.GetComponentInChildren<MeshCollider>();
                Require(collider != null, "Continuous shell is missing: " + prefab.name);
                Mesh mesh = collider.sharedMesh;
                int[] triangles = mesh.triangles;
                Dictionary<long, int> edgeUses = new();

                for (int index = 0; index < triangles.Length; index += 3)
                {
                    for (int edge = 0; edge < 3; edge++)
                    {
                        int first = triangles[index + edge];
                        int second = triangles[index + (edge + 1) % 3];
                        int min = Mathf.Min(first, second);
                        int max = Mathf.Max(first, second);
                        long key = ((long)min << 32) | (uint)max;
                        edgeUses.TryGetValue(key, out int count);
                        edgeUses[key] = count + 1;
                    }
                }

                foreach (int count in edgeUses.Values)
                    Require(count == 2, "Shell contains an open or nonmanifold edge: " + prefab.name);

                Physics.SyncTransforms();
                Vector3[] directions = { Vector3.right, Vector3.left, Vector3.up, Vector3.down };

                for (float distance = 0.1f; distance < instance.Length - 0.1f; distance += 0.1f)
                {
                    Pose pose = instance.Evaluate(distance);
                    Vector3 origin = pose.position + pose.rotation * new Vector3(0f, 2f, 0f);

                    foreach (Vector3 direction in directions)
                        Require(collider.Raycast(new Ray(origin, pose.rotation * direction), out RaycastHit hit, MineModule.TunnelWidth),
                            "Shell ray escaped " + prefab.name + " at " + distance + " toward " + direction);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance.gameObject);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (condition == false)
                throw new InvalidOperationException(message);
        }

    }
}
