using System;
using UnityEngine;

/* Компонент зрения зомби.
   Отвечает ТОЛЬКО за проверку видимости игрока, расчёт прогресса обнаружения
   и хранение последней известной позиции. НЕ меняет состояние зомби —
   только сообщает о событиях через события и публичные свойства.
   Освещённость передаётся извне через SetEnvironmentLightLevel. */

[DisallowMultipleComponent]
public class ZombieVision : MonoBehaviour
{
    [Header("Слои")]
    [Tooltip("Слои стен и крупных препятствий, блокирующих зрение. " +
             "Мелкие декорации сюда НЕ включаются.")]
    [SerializeField] private LayerMask _obstacleMask;

    [Header("Параметры проверки")]
    [Tooltip("Высота точки зрения зомби над его позицией (глаза).")]
    [SerializeField][Min(0f)] private float _eyeHeight = 1.6f;

    [Tooltip("Высота точки на игроке, куда смотрит зомби (грудь/голова).")]
    [SerializeField][Min(0f)] private float _targetHeight = 1.2f;

    [Header("Отладка")]
    [Tooltip("Показывать сообщения о зрении в консоли.")]
    [SerializeField] private bool _logVision = false;

    public event Action<Vector3> OnPlayerDetected;
    public event Action OnPlayerLost;

    private Zombie _zombie;
    private Transform _playerTransform;
    private bool _isInitialized;

    private float _detectionProgress;
    private bool _hasDetectedPlayer;
    private Vector3 _lastKnownPosition;
    private bool _hasLastKnownPosition;
    private float _lastKnownPositionTimestamp;
    private float _environmentLightLevel;
    private bool _wasPlayerVisible;

    /* Текущий прогресс обнаружения от 0 до 1. */
    public float DetectionProgress => _detectionProgress;

    /* True, если игрок в данный момент виден. */
    public bool IsPlayerVisible { get; private set; }

    /* True, если прогресс обнаружения достиг 1.0. */
    public bool HasDetectedPlayer => _hasDetectedPlayer;

    /* Последняя известная позиция игрока. */
    public Vector3 LastKnownPosition => _lastKnownPosition;

    /* True, если позиция сохранена и ещё не устарела. */
    public bool HasLastKnownPosition
    {
        get
        {
            if (!_hasLastKnownPosition)
            {
                return false;
            }

            if (_zombie == null || !_zombie.IsInitialized)
            {
                return false;
            }

            float age = Time.time - _lastKnownPositionTimestamp;
            return age <= _zombie.Config.LastKnownPositionMemory;
        }
    }

    /* True, если Initialize выполнена. */
    public bool IsInitialized => _isInitialized;

    
    // Жизненный цикл
    
    private void Awake()
    {
        _zombie = GetComponent<Zombie>();

        if (_zombie == null)
        {
            LogError("На объекте отсутствует компонент Zombie. Зрение невозможно.");
        }
    }

    private void Update()
    {
        if (!_isInitialized)
        {
            return;
        }

        UpdateVision();
    }

    // Инициализация
    
    /* Инициализирует компонент. Должна вызываться после Zombie.Initialize(config).
       playerTransform — ссылка на игрока из существующей системы проекта. */
    public void Initialize(Transform playerTransform)
    {
        if (_isInitialized)
        {
            LogWarning("Повторная инициализация проигнорирована.");
            return;
        }

        if (_zombie == null)
        {
            LogError("Инициализация невозможна: отсутствует Zombie.");
            return;
        }

        if (!_zombie.IsInitialized)
        {
            LogError("Инициализация невозможна: Zombie.Initialize(config) ещё не выполнена.");
            return;
        }

        if (playerTransform == null)
        {
            LogError("Инициализация невозможна: playerTransform == null.");
            return;
        }

        _playerTransform = playerTransform;
        _detectionProgress = 0f;
        _hasDetectedPlayer = false;
        _lastKnownPosition = Vector3.zero;
        _hasLastKnownPosition = false;
        _lastKnownPositionTimestamp = 0f;
        _environmentLightLevel = 0f;
        _wasPlayerVisible = false;
        _isInitialized = true;

        Log("Инициализирован.");
    }

   
    // Внешнее управление освещённостью
   
    /* Устанавливает текущий уровень освещённости окружения [0..1].
       Вызывается извне системой освещения проекта. Значение ограничивается. */
    public void SetEnvironmentLightLevel(float lightLevel)
    {
        _environmentLightLevel = Mathf.Clamp01(lightLevel);
    }

 
    // Основная логика

    private void UpdateVision()
    {
        // Уничтоженный или отсутствующий Transform игрока трактуется как невидимость
        bool canSee = _playerTransform != null && CanSeePlayer();

        IsPlayerVisible = canSee;

        if (canSee)
        {
            HandlePlayerVisible();
        }
        else
        {
            HandlePlayerNotVisible();
        }

        _wasPlayerVisible = canSee;
    }

    /* Игрок виден: обновляем последнюю позицию и увеличиваем прогресс обнаружения. */
    private void HandlePlayerVisible()
    {
        // Обновляем позицию каждый кадр, пока игрок виден — даже до полного обнаружения
        _lastKnownPosition = _playerTransform.position;
        _lastKnownPositionTimestamp = Time.time;
        _hasLastKnownPosition = true;

        IncreaseDetection();
    }

    /* Игрок не виден: уменьшаем прогресс и при первом кадре потери видимости
       (если игрок уже был обнаружен) немедленно вызываем OnPlayerLost. */
    private void HandlePlayerNotVisible()
    {
        // Немедленная потеря: игрок был виден в прошлом кадре и уже обнаружен
        if (_wasPlayerVisible && _hasDetectedPlayer)
        {
            Log("Игрок потерян (немедленно).");
            OnPlayerLost?.Invoke();
        }

        DecreaseDetection();
    }

    /* Увеличивает прогресс обнаружения. Если DetectionTime <= 0 — мгновенное
       обнаружение. Событие OnPlayerDetected вызывается один раз до сброса
       прогресса до нуля. */
    private void IncreaseDetection()
    {
        if (_detectionProgress >= 1f)
        {
            return;
        }

        float detectionTime = _zombie.Config.DetectionTime;

        if (detectionTime <= 0f)
        {
            _detectionProgress = 1f;
        }
        else
        {
            float detectionSpeed = 1f / detectionTime;
            _detectionProgress += detectionSpeed * Time.deltaTime;
            _detectionProgress = Mathf.Clamp01(_detectionProgress);
        }

        if (_detectionProgress >= 1f && !_hasDetectedPlayer)
        {
            _hasDetectedPlayer = true;
            Log("Игрок обнаружен.");
            OnPlayerDetected?.Invoke(_lastKnownPosition);
        }
    }

    /* Уменьшает прогресс обнаружения. Сбрасывает _hasDetectedPlayer только
       при достижении нуля. Позиция НЕ обнуляется — остаётся доступной
       до истечения LastKnownPositionMemory. */
    private void DecreaseDetection()
    {
        if (_detectionProgress <= 0f)
        {
            return;
        }

        _detectionProgress -= _zombie.Config.DetectionDecayRate * Time.deltaTime;
        _detectionProgress = Mathf.Clamp01(_detectionProgress);

        if (_detectionProgress <= 0f && _hasDetectedPlayer)
        {
            _hasDetectedPlayer = false;
            Log("Прогресс обнаружения обнулён.");
        }
    }

    /* Комплексная проверка видимости: дистанция, угол, препятствия, освещённость. */
    private bool CanSeePlayer()
    {
        if (_playerTransform == null || _zombie == null || !_zombie.IsInitialized)
        {
            return false;
        }

        Vector3 eyePos = transform.position + Vector3.up * _eyeHeight;
        Vector3 targetPos = _playerTransform.position + Vector3.up * _targetHeight;
        Vector3 toTarget = targetPos - eyePos;
        float distance = toTarget.magnitude;

        if (distance <= 0.001f)
        {
            return true;
        }

        Vector3 direction = toTarget / distance;

        // 1. Угол обзора
        float halfAngle = _zombie.Config.VisionAngle * 0.5f;
        if (Vector3.Angle(transform.forward, direction) > halfAngle)
        {
            return false;
        }

        // 2. Дальность с учётом освещённости
        float effectiveRange = CalculateEffectiveVisionRange();
        if (distance > effectiveRange)
        {
            return false;
        }

        // 3. Препятствия
        if (Physics.Raycast(eyePos, direction, distance, _obstacleMask, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        return true;
    }

    /* Эффективная дальность зрения с учётом освещённости и LightSensitivity.
       Итоговый коэффициент освещённости ограничивается [0..1]. */
    private float CalculateEffectiveVisionRange()
    {
        float lightFactor = Mathf.Clamp01(_environmentLightLevel * _zombie.Config.LightSensitivity);

        return Mathf.Lerp(
            _zombie.Config.VisionRangeInDarkness,
            _zombie.Config.VisionRange,
            lightFactor);
    }

    
    // Логирование
    
    private void Log(string message)
    {
        if (_logVision)
        {
            Debug.Log($"[ZombieVision:{name}] {message}", this);
        }
    }

    private void LogWarning(string message)
    {
        if (_logVision)
        {
            Debug.LogWarning($"[ZombieVision:{name}] {message}", this);
        }
    }

    private void LogError(string message)
    {
        Debug.LogError($"[ZombieVision:{name}] {message}", this);
    }

    
    // Gizmos
    
    private void OnDrawGizmosSelected()
    {
        if (_zombie == null || !_zombie.IsInitialized)
        {
            return;
        }

        Vector3 eyePos = transform.position + Vector3.up * _eyeHeight;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(eyePos, _zombie.Config.VisionRange);

        Gizmos.color = new Color(0.3f, 0.3f, 0.5f);
        Gizmos.DrawWireSphere(eyePos, _zombie.Config.VisionRangeInDarkness);

        float halfAngle = _zombie.Config.VisionAngle * 0.5f;
        Vector3 left = Quaternion.Euler(0f, -halfAngle, 0f) * transform.forward;
        Vector3 right = Quaternion.Euler(0f, halfAngle, 0f) * transform.forward;
        Gizmos.color = Color.red;
        Gizmos.DrawRay(eyePos, left * _zombie.Config.VisionRange);
        Gizmos.DrawRay(eyePos, right * _zombie.Config.VisionRange);
    }
}