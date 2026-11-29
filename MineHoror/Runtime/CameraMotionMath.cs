using UnityEngine;

namespace MinePrototype
{
    public static class CameraMotionMath
    {
        public static Vector3 EvaluateStepOffset(float phase, Vector2 amplitude, float weight) =>
            weight * new Vector3(Mathf.Sin(phase) * amplitude.x, Mathf.Sin(phase * 2f) * amplitude.y, 0f);

        public static Vector3 EvaluateBreathingOffset(float phase, Vector2 amplitude, float weight) =>
            weight * new Vector3(Mathf.Cos(phase) * amplitude.x, Mathf.Sin(phase) * amplitude.y, 0f);
    }
}
