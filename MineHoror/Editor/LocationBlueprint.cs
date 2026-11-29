using System.Collections.Generic;
using UnityEngine;

namespace MinePrototype.Editor
{
    public sealed class LocationBlueprint
    {
        public const float CellSize = 1.5f;
        public const float FloorHeight = -0.05f;
        private const float BoundsMargin = 1.8f;
        private static readonly RectInt[] s_warehouseAreas =
        {
            new(-5, 6, 10, 28), new(-13, 10, 8, 3), new(-29, 7, 16, 17),
            new(-27, 24, 10, 9), new(5, 21, 6, 3), new(11, 17, 13, 15), new(20, 29, 6, 6)
        };
        private static readonly RectInt[] s_workshopAreas =
        {
            new(-5, 6, 10, 32), new(5, 10, 9, 3), new(14, 7, 17, 15),
            new(23, 22, 4, 8), new(14, 30, 16, 8), new(5, 32, 9, 3),
            new(-12, 23, 7, 3), new(-24, 19, 12, 14), new(-22, 33, 8, 5)
        };
        private static readonly RectInt[] s_extractionAreas =
        {
            new(-6, 6, 12, 36), new(-13, 11, 7, 4), new(-31, 6, 18, 25),
            new(-26, 31, 11, 9), new(6, 27, 8, 4), new(14, 21, 16, 18), new(24, 35, 8, 7)
        };
        private static readonly Vector3[] s_warehouseGoals =
        {
            new(-15f, 0.08f, 17f), new(-30f, 0.08f, 16f), new(-36f, 0.08f, 30f),
            new(-32f, 0.08f, 43f), new(12f, 0.08f, 34f), new(25f, 0.08f, 33f), new(34f, 0.08f, 48f)
        };
        private static readonly Vector3[] s_workshopGoals =
        {
            new(14f, 0.08f, 17f), new(33f, 0.08f, 14f), new(39f, 0.08f, 26f),
            new(37.5f, 0.08f, 39f), new(32f, 0.08f, 50f), new(-13f, 0.08f, 36f), new(-28f, 0.08f, 38f), new(-27f, 0.08f, 53f)
        };
        private static readonly Vector3[] s_extractionGoals =
        {
            new(-14f, 0.08f, 19f), new(-31f, 0.08f, 16f), new(-40f, 0.08f, 32f),
            new(-31f, 0.08f, 53f), new(15f, 0.08f, 44f), new(32f, 0.08f, 37f), new(42f, 0.08f, 58f)
        };
        private readonly HashSet<Vector2Int> _cells = new();
        private readonly List<Bounds> _bounds = new();
        private readonly List<Vector3> _explorationPositions = new();

        public LocationBlueprint(MineLocationKind kind)
        {
            Kind = kind;
            LengthCells = kind switch { MineLocationKind.Warehouse => 40, MineLocationKind.Workshop => 44, _ => 48 };
            Height = kind switch { MineLocationKind.Warehouse => 7f, MineLocationKind.Workshop => 8f, _ => 9.5f };
            AddRectangle(-3, 0, 6, LengthCells, false);
            RectInt[] areas = kind switch
            {
                MineLocationKind.Warehouse => s_warehouseAreas,
                MineLocationKind.Workshop => s_workshopAreas,
                _ => s_extractionAreas
            };

            foreach (RectInt area in areas)
                AddRectangle(area.x, area.y, area.width, area.height, true);

            RectInt pillar = kind switch
            {
                MineLocationKind.Warehouse => new(-23, 15, 3, 3),
                MineLocationKind.Workshop => new(21, 12, 3, 3),
                _ => new(-25, 17, 3, 4)
            };

            foreach (Vector2Int cell in pillar.allPositionsWithin)
                _cells.Remove(cell);

            Vector3[] goals = kind switch
            {
                MineLocationKind.Warehouse => s_warehouseGoals,
                MineLocationKind.Workshop => s_workshopGoals,
                _ => s_extractionGoals
            };
            _explorationPositions.AddRange(goals);
        }

        public MineLocationKind Kind { get; }
        public int LengthCells { get; }
        public float Height { get; }
        public float Length =>
            LengthCells * CellSize;

        public IEnumerable<Vector2Int> Cells =>
            _cells;

        public Bounds[] OccupiedBounds =>
            _bounds.ToArray();

        public Vector3[] ExplorationPositions =>
            _explorationPositions.ToArray();

        public Vector3[] LootPositions =>
            Kind switch
            {
                MineLocationKind.Warehouse => new[] { s_warehouseGoals[1], s_warehouseGoals[2], s_warehouseGoals[3], s_warehouseGoals[5], s_warehouseGoals[6] },
                MineLocationKind.Workshop => new[] { s_workshopGoals[1], s_workshopGoals[2], s_workshopGoals[4], s_workshopGoals[6], s_workshopGoals[7] },
                _ => new[] { s_extractionGoals[1], s_extractionGoals[2], s_extractionGoals[3], s_extractionGoals[5], s_extractionGoals[6] }
            };

        public bool HasCell(int horizontal, int longitudinal) =>
            _cells.Contains(new Vector2Int(horizontal, longitudinal));

        public float GetHeight(int longitudinal) =>
            longitudinal < 2 || longitudinal >= LengthCells - 2 ? MineModule.TunnelHeight : Height;

        private void AddRectangle(int horizontal, int longitudinal, int width, int depth, bool haveBounds)
        {
            for (int x = horizontal; x < horizontal + width; x++)
            {
                for (int z = longitudinal; z < longitudinal + depth; z++)
                    _cells.Add(new Vector2Int(x, z));
            }

            if (haveBounds == false)
                return;

            Vector3 center = new((horizontal + width * 0.5f) * CellSize, Height * 0.5f, (longitudinal + depth * 0.5f) * CellSize);
            Vector3 size = new(width * CellSize + BoundsMargin * 2f, Height + BoundsMargin * 2f, depth * CellSize + BoundsMargin * 2f);
            _bounds.Add(new Bounds(center, size));
        }
    }
}
