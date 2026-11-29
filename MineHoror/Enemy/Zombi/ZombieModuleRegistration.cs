
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ZombieModuleRegistration : MonoBehaviour
{
    private ZombieSpawnPointRegistry _registry;

    private bool _isRegistered;

    public bool IsRegistered => _isRegistered;

    public void Initialize(ZombieSpawnPointRegistry registry)
    {
        if (registry == null)
        {
            Debug.LogError(
                "ZombieModuleRegistration: Registry is null.", this);
            return;
        }

        if (_isRegistered)
        {
            UnregisterModule();
        }

        _registry = registry;

        if (isActiveAndEnabled)
        {
            RegisterModule();
        }
    }

    private void OnEnable()
    {
        RegisterModule();
    }

    private void OnDisable()
    {
        UnregisterModule();
    }

    private void RegisterModule()
    {
        if (_registry == null || _isRegistered)
        {
            return;
        }

        _registry.RegisterModule(transform);
        _isRegistered = true;
    }

    private void UnregisterModule()
    {
        if (_registry == null || !_isRegistered)
        {
            return;
        }

        _registry.UnregisterModule(transform);
        _isRegistered = false;
    }

    private void OnDestroy()
    {
        UnregisterModule();
        _registry = null;
    }
}
