using UnityEngine;

namespace MinePrototype
{
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public sealed class FirstPersonCameraEffects : MonoBehaviour
    {
        private const float FullCycle = Mathf.PI * 2f;
        [SerializeField] private PrototypePlayer _motor;
        [SerializeField] private Camera _camera;
        [SerializeField] private bool _enableHeadBob = true;
        [SerializeField] private Vector2 _walkAmplitude = new(0.012f, 0.026f);
        [SerializeField] private Vector2 _sprintAmplitude = new(0.02f, 0.042f);
        [SerializeField, Min(0.1f)] private float _walkStrideLength = 3.8f;
        [SerializeField, Min(0.1f)] private float _sprintStrideLength = 4.6f;
        [SerializeField, Min(0.01f)] private float _stepFadeTime = 0.14f;
        [SerializeField, Min(0.01f)] private float _gaitSmoothTime = 0.12f;
        [SerializeField, Min(0f)] private float _minimumMovementSpeed = 0.1f;
        [SerializeField] private bool _enableIdleBreathing = true;
        [SerializeField] private Vector2 _idleAmplitude = new(0.0012f, 0.0024f);
        [SerializeField, Range(0.05f, 1f)] private float _breathingFrequency = 0.22f;
        [SerializeField, Min(0.01f)] private float _breathingFadeTime = 0.35f;
        [SerializeField, Range(30f, 110f)] private float _baseFieldOfView = 75f;
        [SerializeField, Range(0f, 10f)] private float _sprintFieldOfViewIncrease = 4f;
        [SerializeField, Min(0.01f)] private float _fieldOfViewSmoothTime = 0.2f;
        [SerializeField, Min(0f)] private float _cameraClearance = 0.02f;
        private float _phase;
        private float _sprintWeight;
        private float _sprintVelocity;
        private float _stepWeight;
        private float _stepVelocity;
        private float _breathingPhase;
        private float _breathingWeight;
        private float _breathingVelocity;
        private float _fieldOfViewVelocity;
        private Vector3 _baseLocalPosition;

        public Vector3 StepOffset { get; private set; }
        public Vector3 BreathingOffset { get; private set; }

        private void Awake() =>
            _baseLocalPosition = _camera.transform.localPosition;

        private void OnEnable()
        {
            _motor.Teleported += ResetEffects;
            ResetEffects();
        }

        private void OnDisable()
        {
            _motor.Teleported -= ResetEffects;
            ResetEffects();
        }

        private void LateUpdate()
        {
            if (_motor.IsPaused)
                return;

            UpdateEffects(Time.deltaTime);
        }

        public void Configure(PrototypePlayer motor, Camera camera)
        {
            _motor = motor;
            _camera = camera;
        }

        public void ResetEffects()
        {
            _phase = 0f;
            _sprintWeight = 0f;
            _sprintVelocity = 0f;
            _stepWeight = 0f;
            _stepVelocity = 0f;
            _breathingPhase = 0f;
            _breathingWeight = 0f;
            _breathingVelocity = 0f;
            _fieldOfViewVelocity = 0f;
            StepOffset = Vector3.zero;
            BreathingOffset = Vector3.zero;
            _camera.transform.localPosition = _baseLocalPosition;
            _camera.fieldOfView = _baseFieldOfView;
        }

        private void UpdateEffects(float deltaTime)
        {
            float speed = _motor.HorizontalVelocity.magnitude;
            bool isMoving = _motor.IsGrounded && speed > _minimumMovementSpeed;
            float sprint = isMoving && _motor.WantsSprint ? Mathf.InverseLerp(_motor.WalkingSpeed, _motor.SprintingSpeed, speed) : 0f;
            _sprintWeight = Mathf.SmoothDamp(_sprintWeight, sprint, ref _sprintVelocity, _gaitSmoothTime, Mathf.Infinity, deltaTime);
            Vector2 amplitude = Vector2.Lerp(_walkAmplitude, _sprintAmplitude, _sprintWeight);
            float stride = Mathf.Lerp(_walkStrideLength, _sprintStrideLength, _sprintWeight);
            float stepStrength = 0f;

            if (isMoving)
            {
                _phase = Mathf.Repeat(_phase + _motor.HorizontalDistance * FullCycle / stride, FullCycle);
                float nominalSpeed = Mathf.Lerp(_motor.WalkingSpeed, _motor.SprintingSpeed, _sprintWeight);
                stepStrength = _enableHeadBob ? Mathf.Clamp01(speed / Mathf.Max(nominalSpeed, _minimumMovementSpeed)) : 0f;
            }

            _stepWeight = Mathf.SmoothDamp(_stepWeight, stepStrength, ref _stepVelocity, _stepFadeTime, Mathf.Infinity, deltaTime);
            StepOffset = CameraMotionMath.EvaluateStepOffset(_phase, amplitude, _stepWeight);
            float breathingStrength = _enableIdleBreathing && _motor.IsGrounded && isMoving == false ? 1f : 0f;
            _breathingWeight = Mathf.SmoothDamp(_breathingWeight, breathingStrength, ref _breathingVelocity, _breathingFadeTime, Mathf.Infinity, deltaTime);
            _breathingPhase = Mathf.Repeat(_breathingPhase + FullCycle * _breathingFrequency * deltaTime, FullCycle);
            BreathingOffset = CameraMotionMath.EvaluateBreathingOffset(_breathingPhase, _idleAmplitude, _breathingWeight);
            Vector3 offset = StepOffset + BreathingOffset;
            float maximumEyeHeight = _motor.Controller.height - _camera.nearClipPlane - _cameraClearance;
            float eyeHeight = Mathf.Min(_baseLocalPosition.y, maximumEyeHeight - Mathf.Max(0f, offset.y));
            _camera.transform.localPosition = new Vector3(_baseLocalPosition.x, eyeHeight, _baseLocalPosition.z) + offset;
            float targetFieldOfView = _baseFieldOfView + _sprintFieldOfViewIncrease * sprint;
            _camera.fieldOfView = Mathf.SmoothDamp(_camera.fieldOfView, targetFieldOfView, ref _fieldOfViewVelocity, _fieldOfViewSmoothTime, Mathf.Infinity, deltaTime);
        }
    }
}
