
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ZombieSpawnPointOccupancy : MonoBehaviour
{
    private readonly HashSet<Zombie> _spawnedZombies = new();

    private ZombieSpawnPoint _spawnPoint;
    private bool _isInitialized;

    public int AliveCount
    {
        get
        {
            RemoveInvalidZombies();
            return _spawnedZombies.Count;
        }
    }

    public int MaxAliveAtPoint =>
        _spawnPoint != null ? _spawnPoint.MaxAliveAtPoint : 0;

    public bool IsInitialized => _isInitialized;

    public bool HasAvailableCapacity =>
        _isInitialized && AliveCount < MaxAliveAtPoint;

    public void Initialize(ZombieSpawnPoint spawnPoint)
    {
        if (_isInitialized)
        {
            Debug.LogWarning(
                "ZombieSpawnPointOccupancy: Already initialized.", this);
            return;
        }

        if (spawnPoint == null)
        {
            Debug.LogError(
                "ZombieSpawnPointOccupancy: Spawn point is null.", this);
            return;
        }

        _spawnPoint = spawnPoint;
        _isInitialized = true;
    }

    public bool TryRegister(Zombie zombie)
    {
        if (!_isInitialized || zombie == null)
        {
            return false;
        }

        RemoveInvalidZombies();

        if (_spawnedZombies.Contains(zombie))
        {
            return false;
        }

        if (AliveCount >= MaxAliveAtPoint)
        {
            return false;
        }

        if (!zombie.IsInitialized)
        {
            Debug.LogWarning(
                "ZombieSpawnPointOccupancy: Cannot register an uninitialized zombie.",
                zombie);
            return false;
        }

        if (!zombie.TryGetComponent(
                out ZombieDamageHandler damageHandler) ||
            !damageHandler.IsInitialized ||
            damageHandler.IsDead)
        {
            return false;
        }

        _spawnedZombies.Add(zombie);
        damageHandler.OnDeath += HandleZombieDeath;

        return true;
    }

    public bool Unregister(Zombie zombie)
    {
        if (zombie == null)
        {
            return false;
        }

        if (!_spawnedZombies.Remove(zombie))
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

        return _spawnedZombies.Contains(zombie);
    }

    public void ClearOccupancy()
    {
        foreach (Zombie zombie in _spawnedZombies)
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

        _spawnedZombies.Clear();
    }

    private void HandleZombieDeath()
    {
        List<Zombie> deadZombies = new();

        foreach (Zombie zombie in _spawnedZombies)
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

    private void RemoveInvalidZombies()
    {
        _spawnedZombies.RemoveWhere(zombie => zombie == null);
    }

    private void OnDestroy()
    {
        ClearOccupancy();
    }
}
