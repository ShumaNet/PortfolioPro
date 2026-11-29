using UnityEngine;

namespace MinePrototype
{
    public readonly struct RailVolume
    {
        public RailVolume(Vector3 center, Quaternion rotation, Vector3 halfSize)
        {
            Center = center;
            Rotation = rotation;
            HalfSize = halfSize;
        }

        public Vector3 Center { get; }
        public Quaternion Rotation { get; }
        public Vector3 HalfSize { get; }
    }
}
