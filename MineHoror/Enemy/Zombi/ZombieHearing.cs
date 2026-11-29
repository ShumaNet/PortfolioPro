using System;
using UnityEngine;

/* Компонент слуха зомби.
   Принимает звуковые события извне через публичный метод ReportSound.
   Не создаёт собственную систему звуков и не управляет состоянием, движением
   или патрулированием. Только оценивает слышимость, рассчитывает приоритет
   и сообщает о принятом событии подписчикам. */
[DisallowMultipleComponent]
public class ZombieHearing : MonoBehaviour
{
    [Header("Препятствия для звука")]
    [Tooltip("Слои стен и крупных препятствий, ослабляющих звук. " +
             "Мелкие декорации сюда НЕ включаются.")]
    [SerializeField] private LayerMask _obstacleMask;

    [Tooltip("Коэффициент ослабления звука при наличии препятствия между " +
             "зомби и источником. 0.5 = звук слышен вполовину тише.")]
    [SerializeField][Range(0f, 1f)] private float _obstacleAttenuation = 0.5f;

    [Header("Отладка")]
    [Tooltip("Показывать сообщения о слухе в консоли.")]
    [SerializeField] private bool _logHearing = false;

    /* Минимальная дистанция для проверки препятствия, чтобы избежать
       деления на ноль и ложных срабатываний в упор. */
    private const float MinObstacleCheckDistance = 0.001f;

    /* Событие о принятом новом звуковом событии. Передаёт позицию, громкость,
       тип и рассчитанный приоритет. */
    public event Action<Vector3, float, string, float> OnSoundHeard;

    private Zombie _zombie;
    private bool _isInitialized;

    private Vector3 _lastSoundPosition;
    private float _lastSoundVolume;
    private string _lastSoundType;
    private float _lastSoundPriority;
    private bool _hasActiveSound;

    /* Позиция последнего принятого звука. */
    public Vector3 LastSoundPosition => _lastSoundPosition;

    /* Громкость последнего принятого звука. */
    public float LastSoundVolume => _lastSoundVolume;

    /* Тип последнего принятого звука. */
    public string LastSoundType => _lastSoundType;

    /* Приоритет последнего принятого звука. */
    public float LastSoundPriority => _lastSoundPriority;

    /* True, если есть актуальная звуковая цель. */
    public bool HasActiveSound => _hasActiveSound;

    /* True, если Initialize выполнена. */
    public bool IsInitialized => _isInitialized;

    // ------------------------------------------------------------------------
    // Жизненный цикл
    // ------------------------------------------------------------------------
    private void Awake()
    {
        _zombie = GetComponent<Zombie>();

        if (_zombie == null)
        {
            LogError("На объекте отсутствует компонент Zombie. Слух невозможен.");
        }
    }

    // ------------------------------------------------------------------------
    // Инициализация
    // ------------------------------------------------------------------------
    /* Инициализирует компонент. Должна вызываться после Zombie.Initialize(config). */
    public void Initialize()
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

        _hasActiveSound = false;
        _lastSoundPriority = 0f;
        _isInitialized = true;

        Log("Инициализирован.");
    }

    // ------------------------------------------------------------------------
    // Приём звука извне
    // ------------------------------------------------------------------------
    /* Публичный метод приёма звукового события. Вызывается адаптером
       из существующей звуковой системы проекта. Проверяет слышимость,
       рассчитывает приоритет и, если звук достаточно важен, обновляет
       активную звуковую цель и вызывает OnSoundHeard. */
    public void ReportSound(Vector3 position, float volume, string soundType)
    {
        if (!_isInitialized)
        {
            LogWarning("ReportSound проигнорирован: компонент не инициализирован.");
            return;
        }

        if (volume <= 0f)
        {
            return;
        }

        if (!IsValidPosition(position))
        {
            LogWarning("ReportSound проигнорирован: некорректная позиция источника.");
            return;
        }

        float hearingRadius = _zombie.Config.HearingRadius;

        if (hearingRadius <= 0f)
        {
            LogWarning("ReportSound проигнорирован: HearingRadius <= 0.");
            return;
        }

        float distance = Vector3.Distance(transform.position, position);

        if (distance > hearingRadius)
        {
            return;
        }

        float effectiveVolume = CalculateEffectiveVolume(position, volume, distance, hearingRadius);

        if (effectiveVolume < _zombie.Config.HearingThreshold)
        {
            return;
        }

        float priority = CalculatePriority(effectiveVolume, distance, hearingRadius);

        if (!ShouldSwitchTo(priority))
        {
            return;
        }

        _lastSoundPosition = position;
        _lastSoundVolume = effectiveVolume;
        _lastSoundType = soundType;
        _lastSoundPriority = priority;
        _hasActiveSound = true;

        Log($"Принят звук '{soundType}' @ {position}, громкость {effectiveVolume:F2}, приоритет {priority:F2}.");

        OnSoundHeard?.Invoke(position, effectiveVolume, soundType, priority);
    }

    /* Очищает активную звуковую цель. Вызывается извне, когда звук
       исследован или более не актуален. */
    public void ClearActiveSound()
    {
        _hasActiveSound = false;
        _lastSoundPriority = 0f;
    }

    // ------------------------------------------------------------------------
    // Проверки входа
    // ------------------------------------------------------------------------
    /* Отсекает NaN, бесконечности и явно невалидные координаты. */
    private bool IsValidPosition(Vector3 position)
    {
        if (float.IsNaN(position.x) || float.IsNaN(position.y) || float.IsNaN(position.z))
        {
            return false;
        }

        if (float.IsInfinity(position.x) || float.IsInfinity(position.y) || float.IsInfinity(position.z))
        {
            return false;
        }

        return true;
    }

    // ------------------------------------------------------------------------
    // Расчёт
    // ------------------------------------------------------------------------
    /* Эффективная громкость с учётом расстояния, чувствительности архетипа
       и ослабления препятствиями. Позиция текущего события передаётся явно. */
    private float CalculateEffectiveVolume(Vector3 sourcePosition, float volume, float distance, float hearingRadius)
    {
        float distanceFactor = 1f - (distance / hearingRadius);
        distanceFactor = Mathf.Clamp01(distanceFactor);

        float effective = volume * distanceFactor * _zombie.Config.VolumeSensitivity;

        if (IsObstacleBetween(transform.position, sourcePosition))
        {
            effective *= _obstacleAttenuation;
        }

        return effective;
    }

    /* Проверка препятствия между зомби и источником звука. */
    private bool IsObstacleBetween(Vector3 from, Vector3 to)
    {
        Vector3 direction = to - from;
        float distance = direction.magnitude;

        if (distance <= MinObstacleCheckDistance)
        {
            return false;
        }

        return Physics.Raycast(from, direction / distance, distance, _obstacleMask, QueryTriggerInteraction.Ignore);
    }

    /* Приоритет звука: взвешенная сумма нормализованной громкости и
       нормализованной близости. Оба компонента в диапазоне [0..1].

       volumeComponent   = Clamp01(effectiveVolume) * VolumePriorityWeight
       proximityComponent = Clamp01(1 - distance / hearingRadius) * DistancePriorityWeight
       priority = volumeComponent + proximityComponent

       VolumePriorityWeight и DistancePriorityWeight задают относительную
       важность громкости и близости. Например, при VolumePriorityWeight=1
       и DistancePriorityWeight=0 учитывается только громкость. */
    private float CalculatePriority(float effectiveVolume, float distance, float hearingRadius)
    {
        float normalizedVolume = Mathf.Clamp01(effectiveVolume);
        float normalizedProximity = Mathf.Clamp01(1f - (distance / hearingRadius));

        float volumeComponent = normalizedVolume * _zombie.Config.VolumePriorityWeight;
        float proximityComponent = normalizedProximity * _zombie.Config.DistancePriorityWeight;

        return volumeComponent + proximityComponent;
    }

    /* Решает, стоит ли переключаться на новый звук.
       Если активной цели нет — да. Если новый приоритет превышает текущий
       на SoundSwitchThreshold — да. Иначе — нет. */
    private bool ShouldSwitchTo(float newPriority)
    {
        if (!_hasActiveSound)
        {
            return true;
        }

        return newPriority > _lastSoundPriority + _zombie.Config.SoundSwitchThreshold;
    }

    // ------------------------------------------------------------------------
    // Логирование
    // ------------------------------------------------------------------------
    private void Log(string message)
    {
        if (_logHearing)
        {
            Debug.Log($"[ZombieHearing:{name}] {message}", this);
        }
    }

    private void LogWarning(string message)
    {
        if (_logHearing)
        {
            Debug.LogWarning($"[ZombieHearing:{name}] {message}", this);
        }
    }

    private void LogError(string message)
    {
        Debug.LogError($"[ZombieHearing:{name}] {message}", this);
    }

    // ------------------------------------------------------------------------
    // Gizmos
    // ------------------------------------------------------------------------
    private void OnDrawGizmosSelected()
    {
        if (_zombie == null || !_zombie.IsInitialized)
        {
            return;
        }

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, _zombie.Config.HearingRadius);

        if (_hasActiveSound)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawLine(transform.position, _lastSoundPosition);
        }
    }
}