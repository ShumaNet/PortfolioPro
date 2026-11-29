using System;
using UnityEngine;

namespace MinePrototype.Editor
{
    [Serializable]
    public sealed class CartVisualLayout
    {
        [SerializeField] private CartVisualPart[] _parts;

        public CartVisualPart[] Parts =>
            _parts;
    }
}
