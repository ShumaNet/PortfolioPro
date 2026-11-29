using UnityEngine;

namespace MinePrototype
{
    [DefaultExecutionOrder(-50)]
    public sealed class RailCart : MonoBehaviour
    {
        public const float HandleDistance = 2f;
        private const float DefaultSpeed = 3f;
        private const float DefaultDistance = 5f;
        private const float EndClearance = 1.5f;
        private const float InteractionRadius = 2.3f;
        private const float MinimumDistance = HandleDistance + 0.6f;
        [SerializeField] private MineRoute _route;
        [SerializeField, Min(0f)] private float _movementSpeed = DefaultSpeed;
        [SerializeField] private float _initialDistance = DefaultDistance;

        public float Distance { get; private set; }
        public bool IsAtEnd =>
            Distance >= Mathf.Max(0f, _route.Length - EndClearance);

        public bool IsAtBeginning =>
            Distance <= MinimumDistance;

        private void Start() =>
            ResetPosition();

        public void Configure(MineRoute route) =>
            _route = route;

        public void ResetPosition()
        {
            Distance = Mathf.Clamp(_initialDistance, MinimumDistance, Mathf.Max(MinimumDistance, _route.Length - EndClearance));
            ApplyPose();
        }

        public bool CanInteract(Vector3 playerPosition) =>
            Vector3.Distance(playerPosition, GetHandlePose().position) <= InteractionRadius;

        public Pose GetHandlePose() =>
            _route.Evaluate(Mathf.Max(0f, Distance - HandleDistance));

        public void Advance(float forwardInput, float duration)
        {
            Distance = Mathf.Clamp(Distance + Mathf.Clamp(forwardInput, -1f, 1f) * _movementSpeed * Mathf.Max(0f, duration),
                MinimumDistance, Mathf.Max(MinimumDistance, _route.Length - EndClearance));
            ApplyPose();
        }

        private void ApplyPose()
        {
            Pose pose = _route.Evaluate(Distance);
            transform.SetPositionAndRotation(pose.position, pose.rotation);
        }
    }
}
