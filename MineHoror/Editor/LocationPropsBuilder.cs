using UnityEngine;

namespace MinePrototype.Editor
{
    public static class LocationPropsBuilder
    {
        private const float TrackLampInterval = 10f;
        private const float TrackLampInset = 5f;
        public static void Build(Transform parent, LocationBlueprint plan, MineModuleVisuals materials)
        {
            switch (plan.Kind)
            {
                case MineLocationKind.Warehouse:
                    BuildWarehouse(parent, materials);
                    break;
                case MineLocationKind.Workshop:
                    BuildWorkshop(parent, materials);
                    break;
                default:
                    BuildExtraction(parent, materials);
                    break;
            }

            Color color = plan.Kind == MineLocationKind.Workshop ? new Color(0.8f, 0.87f, 1f) : new Color(1f, 0.67f, 0.32f);

            for (float distance = TrackLampInset; distance < plan.Length - TrackLampInset; distance += TrackLampInterval)
                BuildLamp(parent, new Vector3(3.5f, 2.7f, distance), materials, color);

            foreach (Vector3 point in plan.ExplorationPositions)
                BuildLamp(parent, point + new Vector3(0f, 2.62f, 1.3f), materials, color);
        }

        private static void BuildWarehouse(Transform parent, MineModuleVisuals materials)
        {
            foreach (Vector3 position in new[] { new Vector3(-40f, 0f, 16f), new Vector3(-40f, 0f, 29f), new Vector3(-23f, 0f, 31f),
                new Vector3(-38f, 0f, 42f), new Vector3(33f, 0f, 29f), new Vector3(33f, 0f, 42f) })
                BuildRack(parent, position, materials);

            BuildCrate(parent, new Vector3(-27f, 0.7f, 14f), new Vector3(1.3f, 1.4f, 1.3f), materials);
            BuildCrate(parent, new Vector3(-27f, 2f, 14f), new Vector3(1.1f, 1.2f, 1.1f), materials);
            BuildCrate(parent, new Vector3(-26f, 0.65f, 27f), new Vector3(1.4f, 1.3f, 1.4f), materials);
            BuildCrate(parent, new Vector3(23f, 0.65f, 42f), new Vector3(1.4f, 1.3f, 1.4f), materials);
            BuildCrate(parent, new Vector3(4.4f, 0.65f, 8f), new Vector3(1.4f, 1.3f, 1.4f), materials);
            BuildFrame(parent, -3.7f, 16f, 4.6f, materials.Wood);
            BuildFrame(parent, 3.7f, 16f, 4.6f, materials.Wood);
        }

        private static void BuildWorkshop(Transform parent, MineModuleVisuals materials)
        {
            foreach (Vector3 position in new[] { new Vector3(44f, 0f, 15f), new Vector3(44f, 0f, 27f), new Vector3(26f, 0f, 15f),
                new Vector3(-33f, 0f, 32f), new Vector3(-33f, 0f, 44f) })
                BuildBench(parent, position, materials);

            BuildMechanism(parent, new Vector3(35f, 0f, 25f), materials);
            BuildMechanism(parent, new Vector3(-30f, 0f, 55f), materials);
            LocationGeometryBuilder.CreateBox(parent, "Technical cabinet", new Vector3(42f, 1.15f, 51f), new Vector3(1.2f, 2.3f, 2.8f), materials.Metal, true);
            LocationGeometryBuilder.CreateBox(parent, "Cabinet door", new Vector3(41.37f, 1.15f, 51f), new Vector3(0.06f, 2.1f, 2.6f), materials.Wood);
            BuildFrame(parent, -3.5f, 26f, 4.4f, materials.Wood);
            BuildFrame(parent, 3.5f, 26f, 4.4f, materials.Wood);
        }

        private static void BuildExtraction(Transform parent, MineModuleVisuals materials)
        {
            LocationGeometryBuilder.CreateBox(parent, "Accessible working platform", new Vector3(-4.8f, 0.275f, 26f), new Vector3(3.6f, 0.65f, 5.2f), materials.Wood, true);
            float angle = -Mathf.Atan2(0.65f, 4f) * Mathf.Rad2Deg;
            LocationGeometryBuilder.CreateBox(parent, "Walkable platform ramp", new Vector3(-4.8f, 0.175f, 21.5f), new Vector3(2.8f, 0.2f, Mathf.Sqrt(16f + 0.65f * 0.65f) + 0.12f),
                materials.Wood, true, Quaternion.Euler(angle, 0f, 0f));
            BuildFrame(parent, -6.3f, 27.8f, 5.5f, materials.Wood);
            BuildMechanism(parent, new Vector3(-43f, 0f, 14f), materials);
            BuildMechanism(parent, new Vector3(-24f, 0f, 38f), materials);
            BuildBench(parent, new Vector3(42f, 0f, 47f), materials);
            LocationGeometryBuilder.CreateBox(parent, "Rock extraction face", new Vector3(45f, 1.4f, 60f), new Vector3(1.4f, 2.8f, 3.6f), materials.Stone, true,
                Quaternion.Euler(0f, -12f, 0f));
            LocationGeometryBuilder.CreateBox(parent, "Old gantry beam", new Vector3(0f, 5.6f, 25f), new Vector3(13.2f, 0.56f, 0.56f), materials.Wood);
            BuildFrame(parent, 6.2f, 25f, 5.6f, materials.Wood);
        }

        private static void BuildRack(Transform parent, Vector3 position, MineModuleVisuals materials)
        {
            Transform root = CreateFurniture(parent, "Fixed storage rack", position, new Vector3(1.2f, 3.2f, 4.2f));

            foreach (float longitudinal in new[] { -1.95f, 1.95f })
            {
                foreach (float horizontal in new[] { -0.5f, 0.5f })
                    LocationGeometryBuilder.CreateBox(root, "Rack upright", new Vector3(horizontal, 1.6f, longitudinal), new Vector3(0.18f, 3.2f, 0.18f), materials.Wood);
            }

            foreach (float height in new[] { 0.2f, 1.25f, 2.3f })
            {
                LocationGeometryBuilder.CreateBox(root, "Rack shelf", new Vector3(0f, height, 0f), new Vector3(1.2f, 0.18f, 4.2f), materials.Wood);
                LocationGeometryBuilder.CreateBox(root, "Stored empty box", new Vector3(0f, height + 0.45f, -1.1f), new Vector3(0.85f, 0.7f, 1.1f), materials.Wood);
            }
        }

        private static void BuildCrate(Transform parent, Vector3 position, Vector3 size, MineModuleVisuals materials)
        {
            GameObject crate = LocationGeometryBuilder.CreateBox(parent, "Fixed empty crate", position, size, materials.Wood, true);

            foreach (float longitudinal in new[] { -0.51f, 0.51f })
                LocationGeometryBuilder.CreateBox(crate.transform, "Crate strap", new Vector3(0f, 0f, longitudinal), new Vector3(0.12f, 1.02f, 0.03f), materials.Metal);
        }

        private static void BuildBench(Transform parent, Vector3 position, MineModuleVisuals materials)
        {
            Transform root = CreateFurniture(parent, "Fixed workbench", position, new Vector3(1.25f, 1.45f, 2.8f));
            LocationGeometryBuilder.CreateBox(root, "Workbench top", new Vector3(0f, 1.25f, 0f), new Vector3(1.25f, 0.22f, 2.8f), materials.Wood);

            foreach (float longitudinal in new[] { -1.2f, 1.2f })
            {
                foreach (float horizontal in new[] { -0.45f, 0.45f })
                    LocationGeometryBuilder.CreateBox(root, "Bench leg", new Vector3(horizontal, 0.6f, longitudinal), new Vector3(0.18f, 1.2f, 0.18f), materials.Metal);
            }

            LocationGeometryBuilder.CreateBox(root, "Fixed vice", new Vector3(0f, 1.48f, 0.75f), new Vector3(0.65f, 0.28f, 0.4f), materials.Metal);
        }

        private static void BuildMechanism(Transform parent, Vector3 position, MineModuleVisuals materials)
        {
            Transform root = CreateFurniture(parent, "Abandoned belt mechanism", position, new Vector3(1.5f, 2.6f, 2.2f));
            LocationGeometryBuilder.CreateBox(root, "Machine pedestal", new Vector3(0f, 0.4f, 0f), new Vector3(1.5f, 0.8f, 2.2f), materials.Stone);
            LocationGeometryBuilder.CreateBox(root, "Drive housing", new Vector3(0f, 1.25f, 0f), new Vector3(1.2f, 0.9f, 1.6f), materials.Metal);
            LocationGeometryBuilder.CreateBox(root, "Drill column", new Vector3(0f, 1.9f, 0.55f), new Vector3(0.32f, 1.4f, 0.32f), materials.Metal);
            LocationGeometryBuilder.CreateBox(root, "Upper drive", new Vector3(0f, 2.45f, 0.15f), new Vector3(0.9f, 0.3f, 1.2f), materials.Metal);
            GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wheel.name = "Fixed drive wheel";
            wheel.transform.SetParent(root, false);
            wheel.transform.SetLocalPositionAndRotation(new Vector3(-0.65f, 1.35f, 0f), Quaternion.Euler(0f, 0f, 90f));
            wheel.transform.localScale = new Vector3(0.95f, 0.12f, 0.95f);
            wheel.GetComponent<Renderer>().sharedMaterial = materials.Metal;
            Object.DestroyImmediate(wheel.GetComponent<Collider>());
        }

        private static Transform CreateFurniture(Transform parent, string name, Vector3 position, Vector3 size)
        {
            Transform root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = position;
            BoxCollider collider = root.gameObject.AddComponent<BoxCollider>();
            collider.center = Vector3.up * size.y * 0.5f;
            collider.size = size;

            return root;
        }

        private static void BuildFrame(Transform parent, float horizontal, float longitudinal, float height, Material wood) =>
            LocationGeometryBuilder.CreateBox(parent, "Heavy timber post", new Vector3(horizontal, height * 0.5f, longitudinal), new Vector3(0.48f, height, 0.48f), wood, true);

        private static void BuildLamp(Transform parent, Vector3 position, MineModuleVisuals materials, Color color)
        {
            LocationGeometryBuilder.CreateBox(parent, "Timber lamp post", position - new Vector3(0f, 1.35f, 0f), new Vector3(0.22f, 2.7f, 0.22f), materials.Wood, true);
            LocationGeometryBuilder.CreateBox(parent, "Caged mine lamp", position, new Vector3(0.28f, 0.4f, 0.28f), materials.Lamp);
            LocationGeometryBuilder.CreateLight(parent, "Warm work light", position + new Vector3(-0.4f, 0f, 0f), color);
        }
    }
}
