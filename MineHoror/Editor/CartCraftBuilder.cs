using UnityEngine;

namespace MinePrototype.Editor
{
    public static class CartCraftBuilder
    {
        public static void Apply(GameObject cart)
        {
            if (cart.transform.Find(ModelBakeBuilder.VisualName) != null || cart.transform.Find(BlenderKitBuilder.VisualName) != null)
                return;

            if (cart.transform.Find("Crafted cart details") != null)
                return;

            Transform group = CraftParts.Group(cart.transform, "Crafted cart details");
            Material steel = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Rail steel.mat");
            Mesh tread = CraftMeshBuilder.GetLathe("Chamfered wheel tread", new[] { new Vector2(0.46f, -1f), new Vector2(0.5f, -0.78f), new Vector2(0.5f, 0.78f), new Vector2(0.46f, 1f) }, 16);
            Mesh grip = CraftMeshBuilder.GetLathe("Round grip", new[] { new Vector2(0.45f, -0.5f), new Vector2(0.5f, -0.44f), new Vector2(0.5f, 0.44f), new Vector2(0.45f, 0.5f) }, 16);
            Mesh collar = CraftMeshBuilder.GetLathe("Grip collar", new[] { new Vector2(0.40f, -0.5f), new Vector2(0.5f, -0.40f), new Vector2(0.5f, 0.40f), new Vector2(0.40f, 0.5f) }, 12);

            foreach (MeshFilter filter in cart.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.name == "Steel wheel tread")
                    filter.sharedMesh = tread;

                if ((filter.name == "Wooden push grip" || filter.name == "Push handle crossbar" || filter.name == "Handle end cap") && filter.sharedMesh != grip && filter.sharedMesh != collar)
                {
                    Vector3 size = filter.transform.localScale;
                    filter.sharedMesh = filter.name == "Handle end cap" ? collar : grip;
                    filter.transform.localRotation *= Quaternion.Euler(0f, 0f, 90f);
                    filter.transform.localScale = new Vector3(size.y, size.x, size.z);
                }
            }

            Mesh ring = CraftMeshBuilder.GetLathe("Wheel face ring", new[] { new Vector2(0.105f, -0.01f), new Vector2(0.19f, -0.01f), new Vector2(0.19f, 0.01f), new Vector2(0.105f, 0.01f), new Vector2(0.105f, -0.01f) }, 16, true);

            for (int side = -1; side <= 1; side += 2)
            {
                foreach (float z in new[] { -0.58f, 0.58f })
                {
                    CraftParts.MeshPart(group, "Wheel face reinforcing ring", new Vector3(side * 0.675f, 0.41f, z), Vector3.one, Quaternion.Euler(0f, 0f, 90f), ring, steel);
                    CraftParts.Bolt(group, new Vector3(side * 0.75f, 0.41f, z), Vector3.right * side, 0.12f, steel);

                    for (int bolt = 0; bolt < 6; bolt++)
                    {
                        float angle = bolt * Mathf.PI / 3f;
                        CraftParts.Bolt(group, new Vector3(side * 0.693f, 0.41f + Mathf.Cos(angle) * 0.145f, z + Mathf.Sin(angle) * 0.145f), Vector3.right * side, 0.038f, steel);
                    }

                    CraftParts.Box(group, "Split bearing cap", new Vector3(side * 0.46f, 0.56f, z), new Vector3(0.25f, 0.06f, 0.26f), steel);

                    foreach (float offset in new[] { -0.08f, 0.08f })
                        CraftParts.Bolt(group, new Vector3(side * 0.46f, 0.602f, z + offset), Vector3.up, 0.055f, steel);
                }

                CraftParts.Box(group, "Handle bracket heel", new Vector3(side * 0.52f, 0.58f, -0.88f), new Vector3(0.16f, 0.09f, 0.18f), steel);
                CraftParts.Beam(group, new Vector3(side * 0.52f, 0.56f, -0.84f), new Vector3(side * 0.52f, 0.89f, -1.12f), 0.09f, steel);
                CraftParts.Bolt(group, new Vector3(side * 0.612f, 0.61f, -0.90f), Vector3.right * side, 0.055f, steel);

                foreach (float end in new[] { -1f, 1f })
                {
                    CraftParts.Box(group, "Rim corner cap", new Vector3(side * 0.73f, 1.354f, end * 0.74f), new Vector3(0.16f, 0.028f, 0.23f), steel);
                    CraftParts.Bolt(group, new Vector3(side * 0.73f, 1.38f, end * 0.75f), Vector3.up, 0.055f, steel);
                }
            }

        }
    }
}
