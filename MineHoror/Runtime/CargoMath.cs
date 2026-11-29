using UnityEngine;

namespace MinePrototype
{
    public static class CargoMath
    {
        public static bool IsInside(BoxCollider zone, LootItem item, BoxCollider floor = null)
        {
            if (floor != null)
            {
                bool haveBounds = false;
                Bounds physical = default;

                foreach (Collider collider in item.GetComponentsInChildren<Collider>())
                {
                    if (collider.enabled == false || collider.isTrigger)
                        continue;

                    Bounds world = collider.bounds;

                    for (int index = 0; index < 8; index++)
                    {
                        Vector3 sign = new((index & 1) == 0 ? -1f : 1f, (index & 2) == 0 ? -1f : 1f, (index & 4) == 0 ? -1f : 1f);
                        Vector3 point = floor.transform.InverseTransformPoint(world.center + Vector3.Scale(world.extents, sign));

                        if (haveBounds)
                            physical.Encapsulate(point);
                        else
                        {
                            physical = new Bounds(point, Vector3.zero);
                            haveBounds = true;
                        }
                    }
                }

                Vector3 physicalCenter = physical.center - floor.center;
                float top = floor.size.y * 0.5f;

                return haveBounds && Mathf.Abs(physicalCenter.x) <= floor.size.x * 0.5f - 0.12f && Mathf.Abs(physicalCenter.z) <= floor.size.z * 0.5f - 0.15f
                    && physicalCenter.y >= top + 0.03f && physicalCenter.y <= top + 0.75f && physical.min.y <= floor.center.y + top + 0.10f;
            }

            Vector3 halfSize = item.PackingSize * 0.5f;
            Vector3 right = zone.transform.InverseTransformVector(item.transform.TransformVector(Vector3.right * halfSize.x));
            Vector3 up = zone.transform.InverseTransformVector(item.transform.TransformVector(Vector3.up * halfSize.y));
            Vector3 forward = zone.transform.InverseTransformVector(item.transform.TransformVector(Vector3.forward * halfSize.z));
            Vector3 extent = new(Mathf.Abs(right.x) + Mathf.Abs(up.x) + Mathf.Abs(forward.x), Mathf.Abs(right.y) + Mathf.Abs(up.y) + Mathf.Abs(forward.y),
                Mathf.Abs(right.z) + Mathf.Abs(up.z) + Mathf.Abs(forward.z));
            Vector3 center = zone.transform.InverseTransformPoint(item.transform.position);
            Bounds bounds = new(zone.center, zone.size);

            return bounds.Contains(center - extent) && bounds.Contains(center + extent);
        }

        public static Pose GetSlotPose(int index) =>
            new(new Vector3(index % 2 == 0 ? -0.25f : 0.25f, 0.93f + index / 6 * 0.34f, (index / 2 % 3 - 1) * 0.46f), Quaternion.identity);

        public static bool FitsSlot(Vector3 size) =>
            size.x > 0f && size.y > 0f && size.z > 0f && size.x <= 0.42f && size.y <= 0.32f && size.z <= 0.42f;

        public static float GetTextScale(Vector3 size) =>
            Mathf.Min(0.64f / Mathf.Max(0.001f, size.x), 0.2f / Mathf.Max(0.001f, size.y));

        public static bool IsNear(Transform cart, Vector3 actorPosition) =>
            Vector3.Distance(new Bounds(new Vector3(0f, 0.85f, 0f), new Vector3(1.5f, 1.6f, 1.8f)).ClosestPoint(cart.InverseTransformPoint(actorPosition)), cart.InverseTransformPoint(actorPosition)) <= 1.9f;
    }
}
