using UnityEngine;

namespace MinePrototype
{
    [RequireComponent(typeof(MineModule))]
    public sealed class MineModuleVisuals : MonoBehaviour
    {
        public const int CurrentGeometryVersion = 9;
        [SerializeField, HideInInspector] private int _geometryVersion;
        [SerializeField] private Material _stone;
        [SerializeField] private Material _floor;
        [SerializeField] private Material _wood;
        [SerializeField] private Material _metal;
        [SerializeField] private Material _lamp;

        public Material Stone =>
            _stone;

        public int GeometryVersion =>
            _geometryVersion;

        public Material Floor =>
            _floor;

        public Material Wood =>
            _wood;

        public Material Metal =>
            _metal;

        public Material Lamp =>
            _lamp;

        public void Configure(Material stone, Material floor, Material wood, Material metal, Material lamp)
        {
            _stone = stone;
            _floor = floor;
            _wood = wood;
            _metal = metal;
            _lamp = lamp;
        }

        public void ConfirmGeometry() =>
            _geometryVersion = CurrentGeometryVersion;
    }
}
