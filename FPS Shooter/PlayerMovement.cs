using UnityEngine;

namespace FpsShooter.Player
{
    /// <summary>
    /// Движение игрока от первого лица на CharacterController.
    /// Горизонтальная и вертикальная составляющие разделены, чтобы гравитация
    /// и прыжок не конфликтовали. Скорость обзора и разгона зависит от deltaTime.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMovement : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkingSpeed = 7.5f;
        [SerializeField] private float runningSpeed = 12f;
        [SerializeField] private float acceleration = 10f;   // было aciliration, росло вечно
        [SerializeField] private float jumpSpeed = 8f;
        [SerializeField] private float gravity = 20f;

        [Header("Look")]
        [SerializeField] private Camera playerCamera;
        [SerializeField] private float lookSpeed = 2f;
        [SerializeField] private float lookXLimit = 45f;

        private CharacterController _controller;
        private Vector3 _moveDirection;
        private float _rotationX;
        private float _verticalVelocity;

        /// <summary>Внешний флаг: можно ли управлять игроком (пауза, меню, катсцена).</summary>
        public bool CanMove { get; set; } = true;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
        }

        private void Start()
        {
            SetCursorLocked(true);
        }

        private void OnDisable()
        {
            // При выходе из игры/сцены возвращаем курсор, иначе он «залипнет» скрытым.
            SetCursorLocked(false);
        }

        private void Update()
        {
            if (!CanMove)
            {
                // Всё равно применяем гравитацию, чтобы персонаж не завис в воздухе.
                ApplyGravityOnly();
                return;
            }

            HandleMovement();
            HandleLook();
        }

        private void HandleMovement()
        {
            var input = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
            var isRunning = Input.GetKey(KeyCode.LeftShift);
            var targetSpeed = isRunning ? runningSpeed : walkingSpeed;

            // Разгон к целевой скорости, а не бесконечный рост.
            var horizontal = transform.right * input.x + transform.forward * input.y;
            var desired = horizontal.normalized * targetSpeed * Mathf.Clamp01(input.magnitude);
            _moveDirection = Vector3.MoveTowards(_moveDirection, desired, acceleration * Time.deltaTime);

            // Вертикаль считаем отдельно.
            if (_controller.isGrounded)
            {
                _verticalVelocity = -1f; // прижимаем к земле, чтобы isGrounded был стабильным
                if (Input.GetButtonDown("Jump"))
                    _verticalVelocity = jumpSpeed;
            }
            else
            {
                _verticalVelocity -= gravity * Time.deltaTime;
            }

            var motion = new Vector3(_moveDirection.x, _verticalVelocity, _moveDirection.z);
            _controller.Move(motion * Time.deltaTime);
        }

        private void ApplyGravityOnly()
        {
            if (_controller.isGrounded) return;
            _verticalVelocity -= gravity * Time.deltaTime;
            _controller.Move(Vector3.up * _verticalVelocity * Time.deltaTime);
        }

        private void HandleLook()
        {
            // deltaTime обязателен: иначе скорость обзора зависит от FPS.
            _rotationX += -Input.GetAxis("Mouse Y") * lookSpeed;
            _rotationX = Mathf.Clamp(_rotationX, -lookXLimit, lookXLimit);
            playerCamera.transform.localRotation = Quaternion.Euler(_rotationX, 0f, 0f);

            var yaw = Input.GetAxis("Mouse X") * lookSpeed;
            transform.Rotate(Vector3.up, yaw, Space.Self);
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
