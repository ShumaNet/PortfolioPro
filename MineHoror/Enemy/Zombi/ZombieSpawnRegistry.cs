
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ZombieSpawnRegistry : MonoBehaviour
{
    [Header("Global Limit")]
    [SerializeField, Min(1)]
    private int _maxAliveZombies = 20;

    private readonly HashSet<Zombie> _activeZombies = new();

    public int ActiveCount => _activeZombies.Count;
    public int MaxAliveZombies => _maxAliveZombies;

    public bool IsAtCapacity =>
        ActiveCount >= _maxAliveZombies;

    public bool TryRegister(Zombie zombie)
    {
        if (zombie == null)
        {
            return false;
        }

        if (!zombie.IsInitialized)
        {
            Debug.LogWarning(
                "ZombieSpawnRegistry: Cannot register an uninitialized zombie.",
                zombie);
            return false;
        }

        if (_activeZombies.Contains(zombie))
        {
            return false;
        }

        if (IsAtCapacity)
        {
            return false;
        }

        if (!zombie.TryGetComponent(
                out ZombieDamageHandler damageHandler) ||
            !damageHandler.IsInitialized)
        {
            Debug.LogError(
                "ZombieSpawnRegistry: ZombieDamageHandler is missing or not initialized.",
                zombie);
            return false;
        }

        if (damageHandler.IsDead)
        {
            return false;
        }

        _activeZombies.Add(zombie);
        damageHandler.OnDeath += HandleZombieDeath;

        return true;
    }

    public bool Unregister(Zombie zombie)
    {
        if (zombie == null)
        {
            return false;
        }

        if (!_activeZombies.Remove(zombie))
        {
            return false;
        }

        if (zombie.TryGetComponent(
                out ZombieDamageHandler damageHandler))
        {
            damageHandler.OnDeath -= HandleZombieDeath;
        }

        return true;
    }

    public bool IsRegistered(Zombie zombie)
    {
        if (zombie == null)
        {
            return false;
        }

        return _activeZombies.Contains(zombie);
    }

    public void ClearRegistry()
    {
        foreach (Zombie zombie in _activeZombies)
        {
            if (zombie == null)
            {
                continue;
            }

            if (zombie.TryGetComponent(
                    out ZombieDamageHandler damageHandler))
            {
                damageHandler.OnDeath -= HandleZombieDeath;
            }
        }

        _activeZombies.Clear();
    }

    private void HandleZombieDeath()
    {
        List<Zombie> deadZombies = new();

        foreach (Zombie zombie in _activeZombies)
        {
            if (zombie == null)
            {
                deadZombies.Add(zombie);
                continue;
            }

            if (zombie.TryGetComponent(
                    out ZombieDamageHandler damageHandler) &&
                damageHandler.IsDead)
            {
                deadZombies.Add(zombie);
            }
        }

        foreach (Zombie zombie in deadZombies)
        {
            Unregister(zombie);
        }
    }

    private void LateUpdate()
    {
        RemoveDestroyedZombies();
    }

    private void RemoveDestroyedZombies()
    {
        _activeZombies.RemoveWhere(zombie => zombie == null);
    }

    private void OnDestroy()
    {
        ClearRegistry();
    }

    private void OnValidate()
    {
        _maxAliveZombies = Mathf.Max(1, _maxAliveZombies);
    }
}
