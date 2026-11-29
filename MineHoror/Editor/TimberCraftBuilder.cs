using UnityEditor;
using UnityEngine;

namespace MinePrototype.Editor
{
    public static class TimberCraftBuilder
    {
        public static void Build(MineModule module, Transform group, MineModuleVisuals materials)
        {
            foreach (Transform item in module.transform.Find("Geometry"))
            {
                if (item.name == "Crossbeam" || item.name == "Entrance crossbeam" || item.name == "Old gantry beam")
                    item.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Meshes/SleeperCube.asset");

                if (item.name != "Support" && item.name != "Entrance support" && item.name != "Heavy timber post")
                    continue;

                bool haveJoint = item.name != "Heavy timber post";
                float height = item.lossyScale.y;
                Pose first = module.Evaluate(module.Length * 0.25f);
                Pose last = module.Evaluate(module.Length * 0.75f);
                Pose closest = Quaternion.Angle(first.rotation, item.rotation) <= Quaternion.Angle(last.rotation, item.rotation) ? first : last;
                float side = Mathf.Sign(Vector3.Dot(item.position - closest.position, item.right));
                Transform frame = CraftParts.Group(group, "Post hardware");
                frame.SetPositionAndRotation(item.position - item.up * height * 0.5f, item.rotation);
                CraftParts.Box(frame, "Steel foot plate", new Vector3(0f, -0.02f, 0f), new Vector3(0.70f, 0.06f, 0.70f), materials.Metal);
                CraftParts.Box(frame, "Steel post ferrule", new Vector3(0f, 0.12f, 0f), new Vector3(0.56f, 0.24f, 0.56f), materials.Metal);

                foreach (float x in new[] { -0.29f, 0.29f })
                {
                    foreach (float z in new[] { -0.29f, 0.29f })
                        CraftParts.Bolt(frame, new Vector3(x, 0.03f, z), Vector3.up, 0.09f, materials.Metal);
                }

                if (haveJoint == false)
                    continue;

                float beamHeight = item.name == "Entrance support" ? 4.22f : 4.1f;
                CraftParts.Box(frame, "Timber shoulder block", new Vector3(0f, beamHeight - 0.525f, 0f), new Vector3(0.56f, 0.49f, 0.56f), materials.Wood);
                CraftParts.Beam(frame, new Vector3(-side * 0.24f, beamHeight - 0.98f, 0f), new Vector3(-side * 1.18f, beamHeight - 0.22f, 0f), 0.23f, materials.Wood);

                for (int face = -1; face <= 1; face += 2)
                {
                    CraftParts.Box(frame, "Beam splice strap", new Vector3(-side * 0.275f, beamHeight + 0.02f, face * 0.3025f), new Vector3(0.75f, 0.30f, 0.045f), materials.Metal);
                    CraftParts.Box(frame, "Post splice strap", new Vector3(0f, beamHeight - 0.435f, face * 0.3025f), new Vector3(0.20f, 0.61f, 0.045f), materials.Metal);

                    foreach (Vector2 point in new[] { new Vector2(-0.50f, 0.02f), new Vector2(-0.16f, 0.02f), new Vector2(0.02f, -0.30f), new Vector2(0.02f, -0.61f) })
                        CraftParts.Bolt(frame, new Vector3(point.x * side, beamHeight + point.y, face * 0.344f), Vector3.forward * face, 0.09f, materials.Metal);

                    CraftParts.Bolt(frame, new Vector3(0f, 0.13f, face * 0.30f), Vector3.forward * face, 0.09f, materials.Metal);
                }
            }
        }
    }
}
