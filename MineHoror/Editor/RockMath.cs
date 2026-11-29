using UnityEngine;

namespace MinePrototype.Editor
{
    public static class RockMath
    {
        public static Vector3 FitExtent(Vector3 size, Quaternion rotation, int axis, float limit)
        {
            float extent = CalculateExtent(size, rotation, axis);

            return size * Mathf.Min(1f, limit / extent);
        }

        public static float CalculateExtent(Vector3 size, Quaternion rotation, int axis)
        {
            Vector3 right = rotation * Vector3.right;
            Vector3 up = rotation * Vector3.up;
            Vector3 forward = rotation * Vector3.forward;
            return (Mathf.Abs(right[axis]) * size.x + Mathf.Abs(up[axis]) * size.y + Mathf.Abs(forward[axis]) * size.z) * 0.5f;
        }
    }
}
