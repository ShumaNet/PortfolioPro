
using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ZombieEnvironmentSensor : MonoBehaviour
{
    [Header("Environment")]
    [SerializeField, Range(0f, 1f)]
    private float _initialLightLevel = 1f;

    private Zombie _zombie;
    private ZombieVision _vision;

    private float _currentLightLevel;
    private bool _isInitialized;

    public float CurrentLightLevel => _currentLightLevel;
    public bool IsInitialized => _isInitialized;

    public event Action<float> OnLightLevelChanged;

    public void Initialize()
    {
        if (_isInitialized)
        {
            Debug.LogWarning(
                "ZombieEnvironmentSensor: Already initialized.", this);
            return;
        }

        if (!TryGetComponent(out _zombie) || !_zombie.IsInitialized)
        {
            Debug.LogError(
                "ZombieEnvironmentSensor: Zombie must be initialized first.",
                this);
            return;
        }

        if (!TryGetComponent(out _vision) || !_vision.IsInitialized)
        {
            Debug.LogError(
                "ZombieEnvironmentSensor: ZombieVision is missing or not initialized.",
                this);
            return;
        }

        _isInitialized = true;

        SetEnvironmentLightLevel(_initialLightLevel);
    }

    public void SetEnvironmentLightLevel(float lightLevel)
    {
        if (!_isInitialized)
        {
            return;
        }

        if (float.IsNaN(lightLevel) || float.IsInfinity(lightLevel))
        {
            Debug.LogWarning(
                "ZombieEnvironmentSensor: Invalid light level received.",
                this);
            return;
        }

        float normalizedLevel = Mathf.Clamp01(lightLevel);

        if (Mathf.Approximately(_currentLightLevel, normalizedLevel))
        {
            return;
        }

        _currentLightLevel = normalizedLevel;

        _vision.SetEnvironmentLightLevel(_currentLightLevel);

        OnLightLevelChanged?.Invoke(_currentLightLevel);
    }
}
