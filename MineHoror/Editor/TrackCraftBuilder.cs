using System.Collections.Generic;
using UnityEngine;

namespace MinePrototype.Editor
{
    public static class TrackCraftBuilder
    {
        private static readonly Vector2[] s_profile =
        {
            new(-0.09f, 0.08f), new(0.09f, 0.08f), new(0.09f, 0.10f), new(0.02f, 0.10f),
            new(0.02f, 0.14f), new(0.06f, 0.145f), new(0.06f, 0.18f), new(-0.06f, 0.18f),
            new(-0.06f, 0.145f), new(-0.02f, 0.14f), new(-0.02f, 0.10f), new(-0.09f, 0.10f)
        };

        public static void Build(MineModule module, Transform group, Material metal)
        {
            List<Vector3> vertices = new();
            List<Vector2> uv = new();
            List<int> indices = new();

            foreach (Transform child in module.transform.Find("Geometry"))
            {
                if (child.name == "Rail")
                    child.GetComponent<Renderer>().enabled = false;

                if (child.name == "Sleeper")
                    BuildTie(module, group, child, metal);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                for (int section = 0; section < MineModule.GeometrySteps; section++)
                {
                    Pose first = LocalPose(module, (float)section / MineModule.GeometrySteps);
                    Pose last = LocalPose(module, (float)(section + 1) / MineModule.GeometrySteps);

                    if (section == 0)
                        first.position -= first.rotation * Vector3.forward * 0.025f;

                    if (section == MineModule.GeometrySteps - 1)
                        last.position += last.rotation * Vector3.forward * 0.025f;

                    for (int edge = 0; edge < s_profile.Length; edge++)
                    {
                        Vector2 a = s_profile[edge];
                        Vector2 b = s_profile[(edge + 1) % s_profile.Length];
                        Vector3 firstA = first.position + first.rotation * new Vector3(side * 0.6f + a.x, a.y, 0f);
                        Vector3 firstB = first.position + first.rotation * new Vector3(side * 0.6f + b.x, b.y, 0f);
                        Vector3 lastA = last.position + last.rotation * new Vector3(side * 0.6f + a.x, a.y, 0f);
                        Vector3 lastB = last.position + last.rotation * new Vector3(side * 0.6f + b.x, b.y, 0f);
                        CraftMeshBuilder.Quad(vertices, uv, indices, firstA, firstB, lastB, lastA);
                    }
                }
            }

            Mesh mesh = new() { name = CraftParts.CurveKey(module) + " Rail profile" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            CraftParts.MeshPart(group, "Continuous profiled rails", Vector3.zero, Vector3.one, Quaternion.identity, CraftMeshBuilder.Save(mesh, mesh.name), metal);
            BuildJoint(module, group, metal);
        }

        private static Pose LocalPose(MineModule module, float parameter)
        {
            Pose pose = module.EvaluateParameter(parameter);

            return new Pose(module.transform.InverseTransformPoint(pose.position), Quaternion.Inverse(module.transform.rotation) * pose.rotation);
        }

        private static void BuildTie(MineModule module, Transform parent, Transform sleeper, Material metal)
        {
            Vector3 center = module.transform.InverseTransformPoint(sleeper.position);
            Quaternion rotation = Quaternion.Inverse(module.transform.rotation) * sleeper.rotation;

            for (int side = -1; side <= 1; side += 2)
            {
                CraftParts.Box(parent, "Tie plate", center + rotation * new Vector3(side * 0.6f, 0.0575f, 0f), new Vector3(0.36f, 0.015f, 0.2f), metal, rotation);

                for (int clip = -1; clip <= 1; clip += 2)
                {
                    CraftParts.Box(parent, "Rail foot clamp", center + rotation * new Vector3(side * 0.6f + clip * 0.11f, 0.0875f, 0f), new Vector3(0.10f, 0.022f, 0.09f), metal, rotation);
                    CraftParts.Bolt(parent, center + rotation * new Vector3(side * 0.6f + clip * 0.14f, 0.111f, 0f), rotation * Vector3.up, 0.06f, metal);
                }
            }
        }

        private static void BuildJoint(MineModule module, Transform parent, Material metal)
        {
            Pose world = module.Evaluate(0.18f);
            Vector3 center = module.transform.InverseTransformPoint(world.position);
            Quaternion rotation = Quaternion.Inverse(module.transform.rotation) * world.rotation;

            for (int rail = -1; rail <= 1; rail += 2)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    CraftParts.Box(parent, "Rail joint fishplate", center + rotation * new Vector3(rail * 0.6f + side * 0.035f, 0.123f, 0f), new Vector3(0.025f, 0.05f, 0.42f), metal, rotation);

                    foreach (float along in new[] { -0.13f, 0.13f })
                        CraftParts.Bolt(parent, center + rotation * new Vector3(rail * 0.6f + side * 0.054f, 0.123f, along), rotation * Vector3.right * side, 0.035f, metal);
                }
            }
        }
    }
}
