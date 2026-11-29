using System.Collections.Generic;
using UnityEngine;

namespace MinePrototype
{
    public sealed class MineModule : MonoBehaviour
    {
        public const float TrackGauge = 1.2f;
        public const float TunnelWidth = 9f;
        public const float TunnelHeight = 4.5f;
        public const float CollisionWidth = TunnelWidth - 1.4f;
        public const float CollisionHeight = 3.7f;
        public const int GeometrySteps = 24;
        private const int LengthSteps = 128;
        private const float VolumeMargin = 1.2f;
        [SerializeField] private Vector3 _firstControl;
        [SerializeField] private Vector3 _secondControl;
        [SerializeField] private Vector3 _thirdControl;
        [SerializeField] private Vector3 _fourthControl;
        [SerializeField] private Transform _entrance;
        [SerializeField] private Transform _exit;
        private float[] _distances;

        public Transform Entrance =>
            _entrance;

        public Transform Exit =>
            _exit;

        public float Length
        {
            get
            {
                EnsureDistances();

                return _distances[LengthSteps];
            }
        }

        private void OnValidate() =>
            _distances = null;

        public void RefreshConnectors()
        {
            _distances = null;

            if (_entrance == null || _exit == null)
                return;

            Pose entrance = EvaluateParameter(0f);
            Pose exit = EvaluateParameter(1f);
            _entrance.SetPositionAndRotation(entrance.position, entrance.rotation);
            _exit.SetPositionAndRotation(exit.position, exit.rotation);
        }

        public void Configure(Vector3 first, Vector3 second, Vector3 third, Vector3 fourth, Transform entrance, Transform exit)
        {
            _firstControl = first;
            _secondControl = second;
            _thirdControl = third;
            _fourthControl = fourth;
            _entrance = entrance;
            _exit = exit;
            _distances = null;
            RefreshConnectors();
        }

        public Pose Evaluate(float distance)
        {
            float parameter = GetParameter(distance);

            return EvaluateParameter(parameter);
        }

        public Pose EvaluateParameter(float parameter)
        {
            Vector3 position = RailMath.EvaluatePosition(_firstControl, _secondControl, _thirdControl, _fourthControl, parameter);
            Vector3 direction = RailMath.EvaluateDirection(_firstControl, _secondControl, _thirdControl, _fourthControl, parameter);

            return new Pose(transform.TransformPoint(position), Quaternion.LookRotation(transform.TransformDirection(direction), transform.up));
        }

        public List<RailVolume> GetVolumes()
        {
            List<RailVolume> volumes = new();

            for (int index = 0; index < GeometrySteps; index++)
            {
                Pose first = EvaluateParameter((float)index / GeometrySteps);
                Pose second = EvaluateParameter((float)(index + 1) / GeometrySteps);
                Quaternion rotation = Quaternion.LookRotation(second.position - first.position, transform.up);
                Vector3 center = (first.position + second.position) * 0.5f + rotation * new Vector3(0f, TunnelHeight * 0.5f, 0f);
                Vector3 halfSize = new(TunnelWidth * 0.5f + VolumeMargin, TunnelHeight * 0.5f + VolumeMargin,
                    Vector3.Distance(first.position, second.position) * 0.5f + VolumeMargin);
                volumes.Add(new RailVolume(center, rotation, halfSize));
            }

            if (TryGetComponent(out MineLocation location))
                location.AppendVolumes(volumes);

            return volumes;
        }

        private float GetParameter(float distance)
        {
            EnsureDistances();
            distance = Mathf.Clamp(distance, 0f, Length);
            int lower = 0;
            int upper = LengthSteps;

            while (upper - lower > 1)
            {
                int middle = (lower + upper) / 2;

                if (_distances[middle] < distance)
                    lower = middle;
                else
                    upper = middle;
            }

            float fraction = Mathf.InverseLerp(_distances[lower], _distances[upper], distance);

            return (lower + fraction) / LengthSteps;
        }

        private void EnsureDistances()
        {
            if (_distances != null)
                return;

            _distances = new float[LengthSteps + 1];
            Vector3 previous = _firstControl;

            for (int index = 1; index <= LengthSteps; index++)
            {
                Vector3 position = RailMath.EvaluatePosition(_firstControl, _secondControl, _thirdControl, _fourthControl, (float)index / LengthSteps);
                _distances[index] = _distances[index - 1] + Vector3.Distance(previous, position);
                previous = position;
            }
        }
    }
}
