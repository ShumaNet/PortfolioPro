using System.Collections.Generic;
using UnityEngine;

namespace MinePrototype
{
    [DefaultExecutionOrder(-100)]
    public sealed class MineRoute : MonoBehaviour
    {
        private const int DefaultModuleCount = 18;
        private const int DefaultSeed = 7319;
        private const float EndWallThickness = 0.4f;
        private const float SeamClearance = MineModule.TunnelWidth * 1.5f;
        [SerializeField] private MineModule[] _catalog;
        [SerializeField] private MineModule[] _locationCatalog;
        [SerializeField, Min(1)] private int _tunnelsBetweenLocations = 2;
        [SerializeField] private int _seed = DefaultSeed;
        [SerializeField, Min(1)] private int _moduleCount = DefaultModuleCount;
        [SerializeField] private Material _barrierMaterial;
        [SerializeField] private Transform _generatedRoot;
        private readonly List<MineModule> _modules = new();
        private readonly List<List<RailVolume>> _volumes = new();
        private int _nextLocationIndex;

        public IReadOnlyList<MineModule> Modules =>
            _modules;

        public float Length { get; private set; }
        public string Status { get; private set; }
        public int Seed =>
            _seed;

        private void Awake() =>
            Generate();

        public void Configure(MineModule[] catalog, Material barrierMaterial)
        {
            _catalog = catalog;
            _barrierMaterial = barrierMaterial;
        }

        public void ConfigureLocations(MineModule[] locations, int tunnelsBetweenLocations, int moduleCount)
        {
            _locationCatalog = locations;
            _tunnelsBetweenLocations = Mathf.Max(1, tunnelsBetweenLocations);
            _moduleCount = Mathf.Max(1, moduleCount);
        }

        public void Generate(int seed)
        {
            _seed = seed;
            Generate();
        }

        public void Generate()
        {
            ClearGenerated();
            Length = 0f;
            _nextLocationIndex = 0;
            Status = "Route ready";

            if (_catalog == null || _catalog.Length == 0)
            {
                Status = "No module prefabs assigned";
                Debug.LogError(Status, this);

                return;
            }

            _generatedRoot = new GameObject("Generated route").transform;
            _generatedRoot.SetParent(transform, false);
            System.Random random = new(_seed);

            for (int index = 0; index < _moduleCount; index++)
            {
                bool canAppend = IsLocationPosition(index)
                    ? TryAppendLocation()
                    : TryAppend(random, index == 0);

                if (canAppend == false)
                {
                    Status = $"Safe stop: {_modules.Count}/{_moduleCount} modules; no compatible continuation";
                    break;
                }
            }

            if (_modules.Count > 0)
            {
                BuildBarrier(_modules[0].Evaluate(0f), "Entrance barrier");
                BuildBarrier(Evaluate(Length), "End of prototype");
            }
        }

        public Pose Evaluate(float distance)
        {
            distance = Mathf.Clamp(distance, 0f, Length);

            foreach (MineModule module in _modules)
            {
                if (distance <= module.Length)
                    return module.Evaluate(distance);

                distance -= module.Length;
            }

            return _modules.Count > 0 ? _modules[^1].Evaluate(_modules[^1].Length) : new Pose(transform.position, transform.rotation);
        }

        public bool CanAppend(MineModule candidate)
        {
            List<RailVolume> candidateVolumes = candidate.GetVolumes();

            for (int firstIndex = 0; firstIndex < MineModule.GeometrySteps; firstIndex++)
            {
                for (int secondIndex = firstIndex + 1; secondIndex < MineModule.GeometrySteps; secondIndex++)
                {
                    float separation = (float)(secondIndex - firstIndex) / MineModule.GeometrySteps * candidate.Length;

                    if (separation > SeamClearance && RailMath.HaveOverlap(candidateVolumes[firstIndex], candidateVolumes[secondIndex]))
                        return false;
                }
            }

            for (int index = 0; index < _volumes.Count; index++)
            {
                List<RailVolume> existingVolumes = _volumes[index];

                for (int candidateIndex = 0; candidateIndex < candidateVolumes.Count; candidateIndex++)
                {
                    for (int existingIndex = 0; existingIndex < existingVolumes.Count; existingIndex++)
                    {
                        float candidateDistance = (candidateIndex + 0.5f) / MineModule.GeometrySteps * candidate.Length;
                        float remainingDistance = (1f - (existingIndex + 0.5f) / MineModule.GeometrySteps) * _modules[index].Length;

                        if (index == _volumes.Count - 1 && candidateIndex < MineModule.GeometrySteps
                            && existingIndex < MineModule.GeometrySteps && candidateDistance + remainingDistance <= SeamClearance)
                            continue;

                        if (RailMath.HaveOverlap(candidateVolumes[candidateIndex], existingVolumes[existingIndex]))
                            return false;
                    }
                }
            }

            return true;
        }

        private bool IsLocationPosition(int index) =>
            _locationCatalog != null && _locationCatalog.Length > 0 && (index + 1) % (_tunnelsBetweenLocations + 1) == 0;

        private bool TryAppendLocation()
        {
            MineModule prefab = _locationCatalog[_nextLocationIndex % _locationCatalog.Length];

            if (TryAppendPrefab(prefab) == false)
                return false;

            _nextLocationIndex++;

            return true;
        }

        private bool TryAppend(System.Random random, bool isFirst)
        {
            int[] indices = new int[_catalog.Length];

            for (int index = 0; index < indices.Length; index++)
                indices[index] = index;

            for (int index = indices.Length - 1; index > 0; index--)
            {
                int otherIndex = random.Next(index + 1);
                (indices[index], indices[otherIndex]) = (indices[otherIndex], indices[index]);
            }

            if (isFirst)
                indices[0] = 0;

            foreach (int index in indices)
            {
                if (TryAppendPrefab(_catalog[index]))
                    return true;

                if (isFirst)
                    break;
            }

            return false;
        }

        private bool TryAppendPrefab(MineModule prefab)
        {
            MineModule candidate = Instantiate(prefab, _generatedRoot);
            Transform entrance = candidate.Entrance;
            Pose target = _modules.Count == 0
                ? new Pose(transform.position, transform.rotation)
                : new Pose(_modules[^1].Exit.position, _modules[^1].Exit.rotation);
            Quaternion rotation = target.rotation * Quaternion.Inverse(entrance.rotation) * candidate.transform.rotation;
            candidate.transform.rotation = rotation;
            candidate.transform.position += target.position - entrance.position;

            if (CanAppend(candidate) == false)
            {
                RemoveObject(candidate.gameObject);

                return false;
            }

            _modules.Add(candidate);
            _volumes.Add(candidate.GetVolumes());
            Length += candidate.Length;

            return true;
        }

        private void BuildBarrier(Pose pose, string objectName)
        {
            GameObject barrier = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barrier.name = objectName;
            barrier.transform.SetParent(_generatedRoot, false);
            barrier.transform.SetPositionAndRotation(pose.position + pose.rotation * new Vector3(0f, MineModule.TunnelHeight * 0.5f, 0f), pose.rotation);
            barrier.transform.localScale = new Vector3(MineModule.TunnelWidth, MineModule.TunnelHeight, EndWallThickness);
            barrier.GetComponent<Renderer>().sharedMaterial = _barrierMaterial;
        }

        private void ClearGenerated()
        {
            if (_generatedRoot != null)
                RemoveObject(_generatedRoot.gameObject);

            _modules.Clear();
            _volumes.Clear();
        }

        private void RemoveObject(GameObject target)
        {
            target.SetActive(false);

            if (Application.isPlaying)
                Destroy(target);
            else
                DestroyImmediate(target);
        }
    }
}
