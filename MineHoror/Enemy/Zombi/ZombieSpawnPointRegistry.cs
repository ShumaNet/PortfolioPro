
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ZombieSpawnPointRegistry : MonoBehaviour
{
    private readonly List<ZombieSpawnPoint> _spawnPoints = new();

    private readonly HashSet<ZombieSpawnPoint> _registeredPoints = new();

    private readonly Dictionary<Transform, List<ZombieSpawnPoint>>
        _modulePoints = new();

    public int RegisteredPointCount => _spawnPoints.Count;

    public IReadOnlyList<ZombieSpawnPoint> SpawnPoints => _spawnPoints;

    public void RegisterModule(Transform moduleRoot)
    {
        if (moduleRoot == null)
        {
            Debug.LogWarning(
                "ZombieSpawnPointRegistry: Module root is null.", this);
            return;
        }

        if (_modulePoints.ContainsKey(moduleRoot))
        {
            Debug.LogWarning(
                "ZombieSpawnPointRegistry: Module is already registered.",
                moduleRoot);
            return;
        }

        ZombieSpawnPoint[] foundPoints =
            moduleRoot.GetComponentsInChildren<ZombieSpawnPoint>(true);

        List<ZombieSpawnPoint> modulePoints = new();

        foreach (ZombieSpawnPoint spawnPoint in foundPoints)
        {
            if (spawnPoint == null || !_registeredPoints.Add(spawnPoint))
            {
                continue;
            }

            _spawnPoints.Add(spawnPoint);
            modulePoints.Add(spawnPoint);
        }

        _modulePoints.Add(moduleRoot, modulePoints);
    }

    public void UnregisterModule(Transform moduleRoot)
    {
        if (moduleRoot == null)
        {
            return;
        }

        if (!_modulePoints.TryGetValue(
                moduleRoot,
                out List<ZombieSpawnPoint> modulePoints))
        {
            return;
        }

        foreach (ZombieSpawnPoint spawnPoint in modulePoints)
        {
            if (spawnPoint == null)
            {
                continue;
            }

            _registeredPoints.Remove(spawnPoint);
            _spawnPoints.Remove(spawnPoint);
        }

        _modulePoints.Remove(moduleRoot);
    }

    public bool RegisterSpawnPoint(ZombieSpawnPoint spawnPoint)
    {
        if (spawnPoint == null)
        {
            return false;
        }

        if (!_registeredPoints.Add(spawnPoint))
        {
            return false;
        }

        _spawnPoints.Add(spawnPoint);

        return true;
    }

    public bool UnregisterSpawnPoint(ZombieSpawnPoint spawnPoint)
    {
        if (spawnPoint == null)
        {
            return false;
        }

        if (!_registeredPoints.Remove(spawnPoint))
        {
            return false;
        }

        _spawnPoints.Remove(spawnPoint);

        return true;
    }

    public bool TryGetRandomSpawnPoint(
        out ZombieSpawnPoint selectedPoint)
    {
        selectedPoint = null;

        RemoveInvalidPoints();

        List<ZombieSpawnPoint> availablePoints = new();

        foreach (ZombieSpawnPoint spawnPoint in _spawnPoints)
        {
            if (spawnPoint == null || !spawnPoint.IsEnabled)
            {
                continue;
            }

            availablePoints.Add(spawnPoint);
        }

        if (availablePoints.Count == 0)
        {
            return false;
        }

        int randomIndex = Random.Range(0, availablePoints.Count);

        selectedPoint = availablePoints[randomIndex];

        return true;
    }

    public void ClearRegistry()
    {
        _spawnPoints.Clear();
        _registeredPoints.Clear();
        _modulePoints.Clear();
    }

    private void RemoveInvalidPoints()
    {
        _spawnPoints.RemoveAll(spawnPoint => spawnPoint == null);

        _registeredPoints.RemoveWhere(spawnPoint => spawnPoint == null);

        List<Transform> invalidModules = new();

        foreach (KeyValuePair<Transform, List<ZombieSpawnPoint>> entry
                 in _modulePoints)
        {
            if (entry.Key == null)
            {
                invalidModules.Add(entry.Key);
            }
        }

        foreach (Transform moduleRoot in invalidModules)
        {
            _modulePoints.Remove(moduleRoot);
        }
    }

    private void OnDestroy()
    {
        ClearRegistry();
    }
}
