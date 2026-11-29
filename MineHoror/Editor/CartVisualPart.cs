using System;
using UnityEngine;

namespace MinePrototype.Editor
{
    [Serializable]
    public sealed class CartVisualPart
    {
        [SerializeField] private string _name;
        [SerializeField] private PrimitiveType _primitive;
        [SerializeField] private Vector3 _position;
        [SerializeField] private Vector3 _rotation;
        [SerializeField] private Vector3 _size;
        [SerializeField] private int _material;

        public string Name =>
            _name;

        public PrimitiveType Primitive =>
            _primitive;

        public Vector3 Position =>
            _position;

        public Vector3 Rotation =>
            _rotation;

        public Vector3 Size =>
            _size;

        public int MaterialIndex =>
            _material;
    }
}
