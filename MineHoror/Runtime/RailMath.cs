using UnityEngine;

namespace MinePrototype
{
    public static class RailMath
    {
        private const float SeparationTolerance = 0.001f;

        public static Vector3 EvaluatePosition(Vector3 first, Vector3 second, Vector3 third, Vector3 fourth, float parameter)
        {
            float remainder = 1f - parameter;

            return remainder * remainder * remainder * first + 3f * remainder * remainder * parameter * second
                + 3f * remainder * parameter * parameter * third + parameter * parameter * parameter * fourth;
        }

        public static Vector3 EvaluateDirection(Vector3 first, Vector3 second, Vector3 third, Vector3 fourth, float parameter)
        {
            float remainder = 1f - parameter;
            Vector3 tangent = 3f * remainder * remainder * (second - first)
                + 6f * remainder * parameter * (third - second) + 3f * parameter * parameter * (fourth - third);

            return tangent.normalized;
        }

        public static bool HaveOverlap(RailVolume first, RailVolume second)
        {
            float radius = first.HalfSize.magnitude + second.HalfSize.magnitude;

            if ((first.Center - second.Center).sqrMagnitude > radius * radius)
                return false;

            Vector3[] firstAxes = { first.Rotation * Vector3.right, first.Rotation * Vector3.up, first.Rotation * Vector3.forward };
            Vector3[] secondAxes = { second.Rotation * Vector3.right, second.Rotation * Vector3.up, second.Rotation * Vector3.forward };

            for (int index = 0; index < firstAxes.Length; index++)
            {
                if (IsSeparated(first, second, firstAxes[index], firstAxes, secondAxes)
                    || IsSeparated(first, second, secondAxes[index], firstAxes, secondAxes))
                    return false;

                for (int otherIndex = 0; otherIndex < secondAxes.Length; otherIndex++)
                {
                    Vector3 axis = Vector3.Cross(firstAxes[index], secondAxes[otherIndex]);

                    if (axis.sqrMagnitude > SeparationTolerance && IsSeparated(first, second, axis.normalized, firstAxes, secondAxes))
                        return false;
                }
            }

            return true;
        }

        private static bool IsSeparated(RailVolume first, RailVolume second, Vector3 axis, Vector3[] firstAxes, Vector3[] secondAxes)
        {
            float firstRadius = 0f;
            float secondRadius = 0f;

            for (int index = 0; index < firstAxes.Length; index++)
            {
                firstRadius += Mathf.Abs(Vector3.Dot(axis, firstAxes[index])) * first.HalfSize[index];
                secondRadius += Mathf.Abs(Vector3.Dot(axis, secondAxes[index])) * second.HalfSize[index];
            }

            return Mathf.Abs(Vector3.Dot(second.Center - first.Center, axis)) >= firstRadius + secondRadius - SeparationTolerance;
        }
    }
}
