using UnityEngine;

namespace MinePrototype.Editor
{
    public static class ItemAuthoringMath
    {
        public static Bounds GetBounds(Transform root)
        {
            Bounds result = new(Vector3.zero, Vector3.zero);

            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                Bounds bounds = renderer.bounds;

                for (int index = 0; index < 8; index++)
                {
                    Vector3 sign = new((index & 1) == 0 ? -1f : 1f, (index & 2) == 0 ? -1f : 1f, (index & 4) == 0 ? -1f : 1f);
                    result.Encapsulate(root.InverseTransformPoint(bounds.center + Vector3.Scale(bounds.extents, sign)));
                }
            }

            return result;
        }

        public static Vector3 GetEnvelope(Bounds bounds) =>
            2f * new Vector3(Mathf.Abs(bounds.center.x) + bounds.extents.x, Mathf.Abs(bounds.center.y) + bounds.extents.y, Mathf.Abs(bounds.center.z) + bounds.extents.z);
    }
}
