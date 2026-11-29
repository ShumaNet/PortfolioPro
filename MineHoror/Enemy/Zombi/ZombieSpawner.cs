
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ZombieSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Zombie _zombiePrefab;
    [SerializeField] private ZombieConfig[] _configs;
    [SerializeField] private Transform _playerTransform;

    [Header("Registries")]
    [SerializeField] private ZombieSpawnPointRegistry _spawnPointRegistry;
    [SerializeField] private ZombieSpawnRegistry _spawnRegistry;
    [SerializeField] private ZombieSpawnValidator _spawnValidator;

    [Header("Spawning")]
    [SerializeField, Min(1)] private int _maxPositionAttempts = 5;

    private Coroutine _spawnRoutine;

    private bool _isSpawning;

    public bool IsSpawning => _isSpawning;

    public void SpawnAll()
    {
        if (_isSpawning)
        {
            Debug.LogWarning(
                "ZombieSpawner: Spawning is already running.", this);
            return;
        }

        if (!ValidateReferences())
        {
            return;
        }

        if (_spawnPointRegistry.RegisteredPointCount == 0)
        {
            Debug.LogWarning(
                "ZombieSpawner: No registered spawn points found.", this);
            return;
        }

        _spawnRoutine = StartCoroutine(SpawnRoutine());
    }

    public void StopSpawning()
    {
        if (_spawnRoutine != null)
        {
            StopCoroutine(_spawnRoutine);
            _spawnRoutine = null;
        }

        _isSpawning = false;
    }

    private IEnumerator SpawnRoutine()
    {
        _isSpawning = true;

        for (int i = 0;
             i < _spawnPointRegistry.SpawnPoints.Count;
             i++)
        {
            ZombieSpawnPoint spawnPoint =
                _spawnPointRegistry.SpawnPoints[i];

            if (spawnPoint == null || !spawnPoint.IsEnabled)
            {
                continue;
            }

            if (!spawnPoint.HasValidArchetypeSelection())
            {
                Debug.LogWarning(
                    "ZombieSpawner: Spawn point has invalid archetype settings.",
                    spawnPoint);
                continue;
            }

            ZombieSpawnPointOccupancy occupancy =
                GetOrInitializeOccupancy(spawnPoint);

            if (occupancy == null)
            {
                continue;
            }

            int requestedCount = GetRequestedSpawnCount(spawnPoint);

            for (int j = 0; j < requestedCount; j++)
            {
                if (_spawnRegistry.IsAtCapacity)
                {
                    Debug.Log(
                        "ZombieSpawner: Global zombie limit reached.", this);
                    break;
                }

                if (!spawnPoint.IsEnabled ||
                    !occupancy.HasAvailableCapacity)
                {
                    break;
                }

                TrySpawnZombie(spawnPoint, occupancy);

                float delay = spawnPoint.GetSpawnDelay();

                if (delay > 0f)
                {
                    yield return new WaitForSeconds(delay);
                }
                else
                {
                    yield return null;
                }
            }

            if (_spawnRegistry.IsAtCapacity)
            {
                break;
            }
        }

        _isSpawning = false;
        _spawnRoutine = null;
    }

    private int GetRequestedSpawnCount(ZombieSpawnPoint spawnPoint)
    {
        if (spawnPoint.SpawnMode == ZombieSpawnMode.Single)
        {
            return 1;
        }

        return Mathf.Min(
            spawnPoint.GetSpawnCount(),
            spawnPoint.MaxGroupSize);
    }

    private void TrySpawnZombie(
        ZombieSpawnPoint spawnPoint,
        ZombieSpawnPointOccupancy occupancy)
    {
        if (!spawnPoint.TryGetRandomArchetype(
                out ZombieArchetype archetype))
        {
            Debug.LogWarning(
                "ZombieSpawner: Could not select zombie archetype.",
                spawnPoint);
            return;
        }

        ZombieConfig config = GetConfig(archetype);

        if (config == null)
        {
            Debug.LogError(
                $"ZombieSpawner: Config for {archetype} was not found.",
                this);
            return;
        }

        if (!TryGetSpawnPosition(
                spawnPoint,
                out Vector3 spawnPosition))
        {
            Debug.LogWarning(
                "ZombieSpawner: Could not find a valid spawn position.",
                spawnPoint);
            return;
        }

        Zombie zombie = Instantiate(
            _zombiePrefab,
            spawnPosition,
            spawnPoint.transform.rotation);

        if (zombie == null)
        {
            return;
        }

        if (!TryInitializeZombie(
                zombie,
                config,
                spawnPoint))
        {
            Destroy(zombie.gameObject);
            return;
        }

        if (!_spawnRegistry.TryRegister(zombie))
        {
            Destroy(zombie.gameObject);
            return;
        }

        if (!occupancy.TryRegister(zombie))
        {
            _spawnRegistry.Unregister(zombie);
            Destroy(zombie.gameObject);
            return;
        }

        StartZombiePatrol(zombie);
    }

    private bool TryInitializeZombie(
        Zombie zombie,
        ZombieConfig config,
        ZombieSpawnPoint spawnPoint)
    {
        zombie.Initialize(config);

        if (!zombie.IsInitialized)
        {
            Debug.LogError(
                "ZombieSpawner: Zombie initialization failed.", zombie);
            return false;
        }

        if (!zombie.TryGetComponent(
                out ZombieRuntimeInitializer initializer))
        {
            Debug.LogError(
                "ZombieSpawner: RuntimeInitializer is missing.", zombie);
            return false;
        }

        Transform[] patrolPoints = GetPatrolPoints(spawnPoint);

        return initializer.Initialize(
            _playerTransform,
            patrolPoints);
    }

    private Transform[] GetPatrolPoints(ZombieSpawnPoint spawnPoint)
    {
        int pointCount = spawnPoint.PatrolPointCount;

        Transform[] patrolPoints = new Transform[pointCount];

        for (int i = 0; i < pointCount; i++)
        {
            patrolPoints[i] = spawnPoint.GetPatrolPoint(i);
        }

        return patrolPoints;
    }

    private void StartZombiePatrol(Zombie zombie)
    {
        if (!zombie.TryGetComponent(
                out ZombieStateMachine stateMachine))
        {
            return;
        }

        if (!zombie.TryGetComponent(
                out ZombiePatrol patrol))
        {
            return;
        }

        stateMachine.ChangeState(ZombieState.Patrol);
        patrol.StartPatrol();
    }

    private ZombieConfig GetConfig(ZombieArchetype archetype)
    {
        if (_configs == null)
        {
            return null;
        }

        foreach (ZombieConfig config in _configs)
        {
            if (config == null)
            {
                continue;
            }

            if (config.Archetype == archetype)
            {
                return config;
            }
        }

        return null;
    }

    private bool TryGetSpawnPosition(
        ZombieSpawnPoint spawnPoint,
        out Vector3 spawnPosition)
    {
        spawnPosition = Vector3.zero;

        for (int i = 0; i < _maxPositionAttempts; i++)
        {
            if (_spawnValidator.TryGetValidSpawnPosition(
                    spawnPoint,
                    out spawnPosition))
            {
                return true;
            }
        }

        return false;
    }

    private ZombieSpawnPointOccupancy GetOrInitializeOccupancy(
        ZombieSpawnPoint spawnPoint)
    {
        ZombieSpawnPointOccupancy occupancy =
            spawnPoint.GetComponent<ZombieSpawnPointOccupancy>();

        if (occupancy == null)
        {
            occupancy =
                spawnPoint.gameObject.AddComponent<ZombieSpawnPointOccupancy>();
        }

        if (!occupancy.IsInitialized)
        {
            occupancy.Initialize(spawnPoint);
        }

        if (!occupancy.IsInitialized)
        {
            Debug.LogError(
                "ZombieSpawner: Spawn point occupancy initialization failed.",
                spawnPoint);
            return null;
        }

        return occupancy;
    }

    private bool ValidateReferences()
    {
        if (_zombiePrefab == null ||
            _spawnPointRegistry == null ||
            _spawnRegistry == null ||
            _spawnValidator == null ||
            _playerTransform == null)
        {
            Debug.LogError(
                "ZombieSpawner: One or more required references are missing.",
                this);
            return false;
        }

        if (_configs == null || _configs.Length == 0)
        {
            Debug.LogError(
                "ZombieSpawner: No ZombieConfig assets assigned.", this);
            return false;
        }

        return true;
    }

    private void OnDisable()
    {
        StopSpawning();
    }

    private void OnValidate()
    {
        _maxPositionAttempts = Mathf.Max(1, _maxPositionAttempts);
    }
}
