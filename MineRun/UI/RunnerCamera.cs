using UnityEngine;

public class RunnerCamera : MonoBehaviour
{
    [Header("🎯 Цель")]
    [SerializeField] private Transform _player;

    [Header("📋 Позиция в меню")]
    [SerializeField] private Vector3 _menuOffset = new Vector3(0, 2.5f, -4f);
    [SerializeField] private Vector3 _menuLookOffset = new Vector3(0, 1.5f, 0);
    [SerializeField] private float _menuFOV = 55f;

    [Header("🎮 Позиция в игре")]
    [SerializeField] private Vector3 _gameOffset = new Vector3(0, 3.5f, -8f);
    [SerializeField] private Vector3 _gameLookOffset = new Vector3(0, 1.5f, 4f);
    [SerializeField] private float _gameFOV = 70f;

    [Header("🔄 Плавность перехода")]
    [SerializeField] private float _transitionDuration = 1.5f;
    [SerializeField] private AnimationCurve _transitionCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("🏃 Следование за игроком")]
    [SerializeField] private float _positionSmoothTime = 0.1f;
    [SerializeField] private float _rotationSmoothTime = 0.15f;
    [SerializeField] private float _maxFollowSpeed = 30f;

    [Header("🔮 Упреждение")]
    [SerializeField] private float _lookAheadDistance = 6f;
    [SerializeField] private float _lookAheadSmoothTime = 0.3f;

    [Header("🧱 Коллизии")]
    [SerializeField] private LayerMask _obstacleLayers = -1;
    [SerializeField] private float _collisionRadius = 0.4f;
    [SerializeField] private float _obstaclePadding = 0.3f;
    [SerializeField] private float _minDistanceToPlayer = 2f;
    [SerializeField] private float _maxDistanceToPlayer = 15f;
    [SerializeField] private int _maxCollisionIterations = 4;

    [Header("🏔️ Адаптация высоты")]
    [SerializeField] private bool _enableHeightAdaptation = true;
    [SerializeField] private float _heightAdaptSpeed = 5f;
    [SerializeField] private float _ceilingCheckDistance = 3f;
    [SerializeField] private float _ceilingPadding = 0.5f;
    [SerializeField] private float _minCameraHeight = 1.5f;

    [Header("🔍 Детекция туннелей")]
    [SerializeField] private bool _enableTunnelDetection = true;
    [SerializeField] private float _tunnelCheckDistance = 8f;
    [SerializeField] private float _tunnelCheckRadius = 2f;
    [SerializeField] private int _tunnelRayCount = 8;
    [SerializeField] private float _tunnelHeightRatio = 0.6f;

    [Header("👁️ Динамический FOV")]
    [SerializeField] private bool _enableDynamicFOV = true;
    [SerializeField] private float _speedFOV = 75f;
    [SerializeField] private float _maxSpeedForFOV = 30f;
    [SerializeField] private float _fovSmoothSpeed = 5f;
    [SerializeField] private float _tunnelFOV = 60f;

    [Header("🐛 Отладка")]
    [SerializeField] private bool _showDebugInfo = false;

    // Приватные поля
    private Camera _camera;
    private Vector3 _currentOffset;
    private Vector3 _currentLookOffset;
    private float _currentFOV;
    private bool _isGameStarted;
    private float _transitionProgress;
    private Vector3 _positionVelocity;
    private Vector3 _smoothPosition;
    private Vector3 _rotationVelocity;
    private Vector3 _previousPlayerPosition;
    private Vector3 _playerVelocity;
    private float _lookAheadVelocity;
    private float _currentLookAhead;
    private RaycastHit[] _raycastBuffer;
    private bool _isInTunnel;
    private float _currentTargetHeight;
    private float _targetFOV;

    private void Awake()
    {
        _camera = GetComponent<Camera>();
        if (_camera == null)
        {
            Debug.LogError("[RunnerCamera] Нет компонента Camera на объекте!");
            enabled = false;
            return;
        }

        _raycastBuffer = new RaycastHit[16];

        // Инициализация меню
        _currentOffset = _menuOffset;
        _currentLookOffset = _menuLookOffset;
        _currentFOV = _menuFOV;
        _targetFOV = _menuFOV;
        _currentTargetHeight = _gameOffset.y;

        // Подписываемся на события старта
        SubscribeToStartEvents();

        // Начальная позиция
        if (_player != null)
        {
            _smoothPosition = _player.position + _menuOffset;
            transform.position = _smoothPosition;
            _previousPlayerPosition = _player.position;

            Vector3 lookTarget = _player.position + _menuLookOffset;
            transform.LookAt(lookTarget);
        }
    }

    private void SubscribeToStartEvents()
    {
        var starters = FindObjectsOfType<StartoftheRace>();
        foreach (var starter in starters)
        {
            starter.StartingRace += OnGameStarted;
        }
    }

    private bool OnGameStarted()
    {
        _isGameStarted = true;
        _transitionProgress = 0f;
        _targetFOV = _gameFOV;

        // ДОБАВЬ ЭТО:
        _smoothPosition = _player.position + _menuOffset;
        return true;// Сбрасываем чтобы SmoothDamp начал с правильной позиции
    }

    private void LateUpdate()
    {
        if (_player == null) return;

        // Если игра не началась - камера в меню
        if (!_isGameStarted)
        {
            transform.position = _player.position + _menuOffset;
            Vector3 lookTarget = _player.position + _menuLookOffset;
            transform.LookAt(lookTarget);
            return;
        }

        // ИГРА ИДЁТ - тупо следуем за игроком с игровым оффсетом
        Vector3 targetPos = _player.position + _gameOffset;
        transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * 5f);

        Vector3 lookAt = _player.position + _gameLookOffset;
        transform.LookAt(lookAt);
    }

    private void UpdateTransition()
    {
        if (!_isGameStarted) return;

        _transitionProgress += Time.deltaTime / _transitionDuration;
        _transitionProgress = Mathf.Min(1f, _transitionProgress);

        float t = _transitionCurve.Evaluate(_transitionProgress);

        _currentOffset = Vector3.Lerp(_menuOffset, _gameOffset, t);
        _currentLookOffset = Vector3.Lerp(_menuLookOffset, _gameLookOffset, t);
        _currentFOV = Mathf.Lerp(_menuFOV, _gameFOV, t);
    }

    private void CalculatePlayerVelocity()
    {
        Vector3 currentPos = _player.position;
        _playerVelocity = (currentPos - _previousPlayerPosition) / Time.deltaTime;
    }

    private void UpdateLookAhead()
    {
        if (!_isGameStarted)
        {
            _currentLookAhead = 0;
            return;
        }

        float speed = _playerVelocity.magnitude;
        float targetLookAhead = _lookAheadDistance * Mathf.Clamp01(speed / _maxSpeedForFOV);

        _currentLookAhead = Mathf.SmoothDamp(
            _currentLookAhead,
            targetLookAhead,
            ref _lookAheadVelocity,
            _lookAheadSmoothTime);
    }

    private Vector3 CalculateDesiredPosition()
    {
        Vector3 playerPos = _player.position;

        // Если игра не началась - просто позиция с меню оффсетом
        if (!_isGameStarted)
            return playerPos + _menuOffset;

        // Упреждение
        Vector3 lookAhead = _player.forward * _currentLookAhead;

        // Позиция с оффсетом
        Vector3 worldOffset = _player.TransformDirection(_currentOffset);
        Vector3 desiredPos = playerPos + lookAhead + worldOffset;

        // Ограничиваем дистанцию
        float distance = Vector3.Distance(desiredPos, playerPos);
        if (distance > _maxDistanceToPlayer)
        {
            Vector3 direction = (desiredPos - playerPos).normalized;
            desiredPos = playerPos + direction * _maxDistanceToPlayer;
        }
        if (distance < _minDistanceToPlayer)
        {
            Vector3 direction = (desiredPos - playerPos).normalized;
            desiredPos = playerPos + direction * _minDistanceToPlayer;
        }

        return desiredPos;
    }

    private Vector3 AdaptHeight(Vector3 desiredPosition)
    {
        Vector3 checkFrom = desiredPosition + Vector3.up * 0.5f;

        if (Physics.Raycast(checkFrom, Vector3.up, out RaycastHit hit,
            _ceilingCheckDistance, _obstacleLayers))
        {
            float maxHeight = hit.point.y - _ceilingPadding;
            if (desiredPosition.y > maxHeight)
            {
                desiredPosition.y = Mathf.Lerp(
                    desiredPosition.y,
                    Mathf.Max(maxHeight, _player.position.y + _minCameraHeight),
                    Time.deltaTime * _heightAdaptSpeed);
            }
        }

        return desiredPosition;
    }

    private Vector3 ResolveCollisions(Vector3 desiredPosition)
    {
        Vector3 playerPos = _player.position;
        Vector3 cameraPos = transform.position;

        for (int i = 0; i < _maxCollisionIterations; i++)
        {
            Vector3 toCamera = cameraPos - playerPos;
            float distance = toCamera.magnitude;

            if (distance < 0.01f) break;

            Vector3 direction = toCamera.normalized;

            if (Physics.SphereCast(playerPos, _collisionRadius, direction,
                out RaycastHit hit, distance, _obstacleLayers))
            {
                float safeDistance = hit.distance - _obstaclePadding;
                safeDistance = Mathf.Max(safeDistance, _minDistanceToPlayer);

                cameraPos = playerPos + direction * safeDistance;

                if (_showDebugInfo)
                {
                    Debug.DrawLine(playerPos, hit.point, Color.red, 0.1f);
                    Debug.DrawRay(hit.point, hit.normal * 0.5f, Color.white, 0.1f);
                }
            }
            else
            {
                break;
            }
        }

        // Проверяем потолок над камерой
        if (Physics.SphereCast(cameraPos, _collisionRadius, Vector3.up,
            out RaycastHit ceilingHit, _ceilingCheckDistance, _obstacleLayers))
        {
            float correction = _ceilingCheckDistance - ceilingHit.distance + _obstaclePadding;
            cameraPos.y -= correction;
        }

        return cameraPos;
    }

    private void DetectTunnel()
    {
        Vector3 checkOrigin = _player.position + Vector3.up * 1f;
        int ceilingHits = 0;
        int wallHits = 0;
        float totalCeilingHeight = 0f;

        for (int i = 0; i < _tunnelRayCount; i++)
        {
            float angle = (i / (float)_tunnelRayCount) * 360f;
            Quaternion rotation = Quaternion.AngleAxis(angle, _player.forward) *
                                 Quaternion.AngleAxis(45f, _player.right);
            Vector3 direction = rotation * Vector3.up;

            if (Physics.SphereCast(checkOrigin, _tunnelCheckRadius * 0.5f, direction,
                out RaycastHit hit, _tunnelCheckDistance, _obstacleLayers))
            {
                float dotUp = Vector3.Dot(hit.normal, Vector3.up);

                if (dotUp < -0.6f)
                {
                    ceilingHits++;
                    totalCeilingHeight += hit.distance;
                }
                else if (Mathf.Abs(dotUp) < 0.4f)
                {
                    wallHits++;
                }
            }
        }

        _isInTunnel = ceilingHits > _tunnelRayCount * 0.25f && wallHits > _tunnelRayCount * 0.15f;

        if (_isInTunnel && ceilingHits > 0)
        {
            float avgCeilingHeight = totalCeilingHeight / ceilingHits;
            _currentTargetHeight = Mathf.Max(avgCeilingHeight * _tunnelHeightRatio, _minCameraHeight);
            _currentOffset.y = Mathf.Lerp(_currentOffset.y, _currentTargetHeight, Time.deltaTime * 3f);
        }
    }

    private void RotateTowardsPlayer()
    {
        Vector3 lookTarget = _player.position + _currentLookOffset;

        if (_isGameStarted)
        {
            lookTarget += _player.forward * (_currentLookAhead * 0.5f);
        }

        Vector3 lookDirection = (lookTarget - transform.position).normalized;

        if (lookDirection == Vector3.zero) return;

        Quaternion targetRotation = Quaternion.LookRotation(lookDirection);

        // Сглаживаем поворот
        Vector3 currentEuler = transform.rotation.eulerAngles;
        Vector3 targetEuler = targetRotation.eulerAngles;

        // Корректируем углы
        Vector3 delta = targetEuler - currentEuler;
        if (delta.x > 180) delta.x -= 360;
        if (delta.x < -180) delta.x += 360;
        if (delta.y > 180) delta.y -= 360;
        if (delta.y < -180) delta.y += 360;

        Vector3 smoothEuler = Vector3.SmoothDamp(
            currentEuler,
            currentEuler + delta,
            ref _rotationVelocity,
            _rotationSmoothTime);

        transform.rotation = Quaternion.Euler(smoothEuler);
    }

    private void UpdateFOV()
    {
        float targetFOV = _targetFOV;

        // Динамический FOV от скорости
        if (_isGameStarted)
        {
            float speedFactor = Mathf.Clamp01(_playerVelocity.magnitude / _maxSpeedForFOV);
            targetFOV = Mathf.Lerp(_targetFOV, _speedFOV, speedFactor);

            // В туннеле сужаем
            if (_isInTunnel)
            {
                targetFOV = Mathf.Lerp(targetFOV, _tunnelFOV, 0.5f);
            }
        }

        _currentFOV = Mathf.Lerp(_currentFOV, targetFOV, Time.deltaTime * _fovSmoothSpeed);
        _camera.fieldOfView = _currentFOV;
    }

    // Публичные методы для внешнего управления
    public void StartGame()
    {
        OnGameStarted();
    }

    public void ReturnToMenu()
    {
        _isGameStarted = false;
        _transitionProgress = 0f;
        _targetFOV = _menuFOV;
        _currentOffset = _menuOffset;
        _currentLookOffset = _menuLookOffset;
    }

    public void SetPlayer(Transform newPlayer)
    {
        _player = newPlayer;
        if (newPlayer != null)
        {
            _previousPlayerPosition = newPlayer.position;
            _smoothPosition = newPlayer.position + _currentOffset;
            transform.position = _smoothPosition;
        }
    }

    private void OnDestroy()
    {
        var starters = FindObjectsOfType<StartoftheRace>();
        foreach (var starter in starters)
        {
            starter.StartingRace -= OnGameStarted;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (_player == null) return;

        // Меню позиция
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(_player.position + _menuOffset, 0.3f);
        Gizmos.DrawLine(_player.position, _player.position + _menuOffset);
        Gizmos.DrawWireSphere(_player.position + _menuLookOffset, 0.2f);

        // Игровая позиция
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(_player.position + _gameOffset, 0.3f);
        Gizmos.DrawLine(_player.position, _player.position + _gameOffset);
        Gizmos.DrawWireSphere(_player.position + _gameLookOffset, 0.2f);

        // Зона проверки туннеля
        if (_showDebugInfo)
        {
            Gizmos.color = new Color(1, 1, 0, 0.3f);
            Gizmos.DrawWireSphere(_player.position + Vector3.up, _tunnelCheckRadius);
        }
    }
}