using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MinePrototype
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PrototypePlayer : MonoBehaviour
    {
        private const float WalkSpeed = 4f;
        private const float SprintSpeed = 6f;
        private const float Gravity = -20f;
        private const float GroundVelocity = -2f;
        private const float JumpVelocity = 6f;
        private const float PointerSensitivity = 0.09f;
        private const float StickSensitivity = 120f;
        private const float PitchLimit = 80f;
        private const float SpawnDistance = 2.5f;
        private const float MinimumSpawnDistance = 0.6f;
        private const float FallHeight = -30f;
        private const float FeetClearance = 0.08f;
        [SerializeField] private InputActionAsset _inputTemplate;
        [SerializeField] private Camera _camera;
        [SerializeField] private RailCart _cart;
        [SerializeField] private MineRoute _route;
        private InputActionAsset _input;
        private InputAction _move;
        private InputAction _look;
        private InputAction _interact;
        private InputAction _sprint;
        private InputAction _jump;
        private InputAction _cancel;
        private InputAction _attack;
        private InputAction _dropLoot;
        private PlayerLoot _loot;
        private bool _contextPressConsumed;
        private CharacterController _controller;
        private float _pitch;
        private float _verticalVelocity;
        private float _handleYaw;

        public event Action Teleported;

        public bool IsPush { get; private set; }
        public Vector3 HorizontalVelocity { get; private set; }
        public float HorizontalDistance { get; private set; }

        public CharacterController Controller =>
            _controller;

        public bool IsGrounded =>
            _controller.enabled && _controller.isGrounded;

        public bool IsPaused =>
            Cursor.lockState != CursorLockMode.Locked;

        public bool WantsSprint =>
            IsPush == false && _sprint.IsPressed();

        public float WalkingSpeed =>
            WalkSpeed;

        public float SprintingSpeed =>
            SprintSpeed;

        public bool CanUseCartHandle =>
            IsPush == false && _cart.CanInteract(transform.position) && (_loot == null || _loot.HasItem == false)
                && LootInteraction.IsVisible(_camera.transform.position, _cart.GetHandlePose().position + Vector3.up, _cart.transform, transform);

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _input = Instantiate(_inputTemplate);
            _move = _input.FindAction("Player/Move", true);
            _look = _input.FindAction("Player/Look", true);
            _interact = _input.FindAction("Player/Interact", true);
            _sprint = _input.FindAction("Player/Sprint", true);
            _jump = _input.FindAction("Player/Jump", true);
            _cancel = _input.FindAction("UI/Cancel", true);
            _attack = _input.FindAction("Player/Attack", true);
            _dropLoot = _input.FindAction("Player/DropLoot", true);
            _loot = GetComponent<PlayerLoot>();
        }

        private void OnEnable()
        {
            _input.Enable();
            CaptureCursor();
        }

        private void Start() =>
            Respawn();

        private void OnDisable()
        {
            ReleaseCart();
            _input.Disable();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnDestroy()
        {
            if (_input != null)
                Destroy(_input);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus == false && _controller != null)
                ReleaseCart();
        }

        private void Update()
        {
            if (_cancel.WasPressedThisFrame())
            {
                ReleaseCart();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (_attack.WasPressedThisFrame())
                    CaptureCursor();

                return;
            }

            ApplyGameplayInput();
        }

        public void Configure(InputActionAsset input, Camera camera, RailCart cart, MineRoute route)
        {
            _inputTemplate = input;
            _camera = camera;
            _cart = cart;
            _route = route;
        }

        public void Respawn()
        {
            ReleaseCart();
            float spawnDistance = Mathf.Clamp(_cart.Distance - RailCart.HandleDistance, MinimumSpawnDistance, SpawnDistance);
            Pose pose = _route.Evaluate(spawnDistance);
            _controller.enabled = false;
            transform.SetPositionAndRotation(pose.position + FeetClearance * Vector3.up,
                Quaternion.Euler(0f, pose.rotation.eulerAngles.y, 0f));
            _controller.enabled = true;
            _verticalVelocity = 0f;
            ResetMotion();
            Teleported?.Invoke();
        }

        public void TakeCart()
        {
            if (TryGetComponent(out PlayerLoot loot) && loot.HasItem)
                return;

            if (CanUseCartHandle == false)
                return;

            IsPush = true;
            _controller.enabled = false;
            _handleYaw = _cart.GetHandlePose().rotation.eulerAngles.y;
            PushCart(0f);
        }

        public void ReleaseCart()
        {
            IsPush = false;

            if (_controller != null)
                _controller.enabled = true;

            _verticalVelocity = GroundVelocity;
            ResetMotion();
        }

        public string GetControls()
        {
            string interaction = _interact.GetBindingDisplayString(InputBinding.MaskByGroup("Keyboard&Mouse"));

            return $"WASD: walk | Mouse: look | Shift: sprint | Space: jump\n{interaction}: item / load | Q: drop | Hold {interaction}: cart handle | W / S: push\nGamepad: Y item, hold Y cart, LB drop. Esc: cursor; click to resume.";
        }

        private void ApplyGameplayInput()
        {
            ApplyLook();
            _loot?.RefreshTarget();

            bool dropped = _dropLoot.WasPressedThisFrame();

            if (dropped)
                _loot?.Drop();

            if (_interact.WasPressedThisFrame())
            {
                _contextPressConsumed = dropped;

                if (_contextPressConsumed == false && IsPush == false && _loot != null && _loot.HasContextAction)
                {
                    _contextPressConsumed = true;
                    _loot.Use();
                }
            }

            if (_interact.WasPerformedThisFrame() && _contextPressConsumed == false)
            {
                if (IsPush)
                    ReleaseCart();
                else if (_cart.CanInteract(transform.position))
                    TakeCart();
            }

            if (_interact.WasReleasedThisFrame())
                _contextPressConsumed = false;

            Vector2 movement = _move.ReadValue<Vector2>();

            if (IsPush)
                PushCart(movement.y);
            else
                Walk(movement);

            if (transform.position.y < _route.transform.position.y + FallHeight)
                Respawn();
        }

        private void CaptureCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void ApplyLook()
        {
            Vector2 look = _look.ReadValue<Vector2>();
            float sensitivity = _look.activeControl?.device is Gamepad ? StickSensitivity * Time.deltaTime : PointerSensitivity;
            _pitch = Mathf.Clamp(_pitch - look.y * sensitivity, -PitchLimit, PitchLimit);
            transform.Rotate(0f, look.x * sensitivity, 0f);
            _camera.transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        private void Walk(Vector2 movement)
        {
            if (_controller.isGrounded && _verticalVelocity < 0f)
                _verticalVelocity = GroundVelocity;

            if (_controller.isGrounded && _jump.WasPressedThisFrame())
                _verticalVelocity = JumpVelocity;

            _verticalVelocity += Gravity * Time.deltaTime;
            float speed = _sprint.IsPressed() ? SprintSpeed : WalkSpeed;
            Vector3 direction = transform.TransformDirection(new Vector3(movement.x, 0f, movement.y));
            Vector3 previousPosition = transform.position;
            _controller.Move(Time.deltaTime * (speed * Vector3.ClampMagnitude(direction, 1f) + _verticalVelocity * Vector3.up));
            Vector3 displacement = Vector3.ProjectOnPlane(transform.position - previousPosition, Vector3.up);
            HorizontalDistance = displacement.magnitude;
            HorizontalVelocity = Time.deltaTime > 0f ? displacement / Time.deltaTime : Vector3.zero;
        }

        private void PushCart(float forwardInput)
        {
            ResetMotion();
            _cart.Advance(forwardInput, Time.deltaTime);
            Pose pose = _cart.GetHandlePose();
            float yaw = pose.rotation.eulerAngles.y;
            float delta = Mathf.DeltaAngle(_handleYaw, yaw);
            _handleYaw = yaw;
            transform.SetPositionAndRotation(pose.position + FeetClearance * Vector3.up,
                Quaternion.Euler(0f, transform.eulerAngles.y + delta, 0f));
        }

        private void ResetMotion()
        {
            HorizontalVelocity = Vector3.zero;
            HorizontalDistance = 0f;
        }
    }
}
