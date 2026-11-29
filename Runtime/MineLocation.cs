using System.Collections.Generic;
using UnityEngine;

namespace MinePrototype
{
    [RequireComponent(typeof(MineModule))]
    public sealed class MineLocation : MonoBehaviour
    {
        [SerializeField] private MineLocationKind _kind;
        [SerializeField] private Bounds[] _occupiedBounds;
        [SerializeField] private Transform[] _explorationPoints;
        [SerializeField] private Transform[] _futureLootPoints;

        public MineLocationKind Kind =>
            _kind;

        public IReadOnlyList<Transform> ExplorationPoints =>
            _explorationPoints;

        public IReadOnlyList<Transform> FutureLootPoints =>
            _futureLootPoints;

        public void Configure(MineLocationKind kind, Bounds[] occupiedBounds, Transform[] explorationPoints, Transform[] futureLootPoints)
        {
            _kind = kind;
            _occupiedBounds = occupiedBounds;
            _explorationPoints = explorationPoints;
            _futureLootPoints = futureLootPoints;
        }

        public void AppendVolumes(List<RailVolume> volumes)
        {
            if (_occupiedBounds == null)
                return;

            foreach (Bounds bounds in _occupiedBounds)
                volumes.Add(new RailVolume(transform.TransformPoint(bounds.center), transform.rotation, bounds.extents));
        }
    }
}
