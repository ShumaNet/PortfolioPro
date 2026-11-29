
using UnityEngine;

public enum ZombieArchetypeSelectionMode
{
    Specific,
    Random
}

public enum ZombieSpawnCountMode
{
    Fixed,
    Random
}

public enum ZombieSpawnMode
{
    Single,
    Group
}

[DisallowMultipleComponent]
public sealed class ZombieSpawnPoint : MonoBehaviour
{
    [Header("General")]
    [SerializeField] private bool _isEnabled = true;

    [Header("Archetype")]
    [SerializeField] private ZombieArchetypeSelectionMode _archetypeSelectionMode;
    [SerializeField] private ZombieArchetype _specificArchetype;
    [SerializeField] private bool _allowTracker = true;
    [SerializeField] private bool _allowHeavy = true;
    [SerializeField] private bool _allowHunter = true;

    [Header("Archetype Weights")]
    [SerializeField, Min(0f)] private float _trackerWeight = 1f;
    [SerializeField, Min(0f)] private float _heavyWeight = 1f;
    [SerializeField, Min(0f)] private float _hunterWeight = 1f;

    [Header("Spawn Count")]
    [SerializeField] private ZombieSpawnCountMode _spawnCountMode;
    [SerializeField, Min(1)] private int _minSpawnCount = 1;
    [SerializeField, Min(1)] private int _maxSpawnCount = 1;

    [Header("Spawn Group")]
    [SerializeField] private ZombieSpawnMode _spawnMode;
    [SerializeField, Min(1)] private int _maxGroupSize = 3;

    [Header("Spawn Timing")]
    [SerializeField, Min(0f)] private float _minSpawnDelay = 1f;
    [SerializeField, Min(0f)] private float _maxSpawnDelay = 3f;

    [Header("Spawn Position")]
    [SerializeField, Min(0f)] private float _spawnRadius = 1f;

    [Header("Limits")]
    [SerializeField, Min(1)] private int _maxAliveAtPoint = 3;

    [Header("Territory")]
    [SerializeField] private Transform[] _patrolPoints;

    public bool IsEnabled => _isEnabled;

    public ZombieArchetypeSelectionMode ArchetypeSelectionMode =>
        _archetypeSelectionMode;

    public ZombieArchetype SpecificArchetype => _specificArchetype;

    public ZombieSpawnMode SpawnMode => _spawnMode;

    public int MaxGroupSize => _maxGroupSize;

    public int MaxAliveAtPoint => _maxAliveAtPoint;

    public float SpawnRadius => _spawnRadius;

    public int PatrolPointCount =>
        _patrolPoints != null ? _patrolPoints.Length : 0;

    public Transform GetPatrolPoint(int index)
    {
        if (_patrolPoints == null || index < 0 || index >= _patrolPoints.Length)
        {
            return null;
        }

        return _patrolPoints[index];
    }

    public int GetSpawnCount()
    {
        if (_spawnCountMode == ZombieSpawnCountMode.Fixed)
        {
            return _minSpawnCount;
        }

        return Random.Range(_minSpawnCount, _maxSpawnCount + 1);
    }

    public float GetSpawnDelay()
    {
        return Random.Range(_minSpawnDelay, _maxSpawnDelay);
    }

    public bool TryGetRandomArchetype(out ZombieArchetype archetype)
    {
        archetype = default;

        float totalWeight = 0f;

        if (_allowTracker)
        {
            totalWeight += _trackerWeight;
        }

        if (_allowHeavy)
        {
            totalWeight += _heavyWeight;
        }

        if (_allowHunter)
        {
            totalWeight += _hunterWeight;
        }

        if (totalWeight <= 0f)
        {
            return false;
        }

        float randomValue = Random.Range(0f, totalWeight);

        if (_allowTracker)
        {
            randomValue -= _trackerWeight;

            if (randomValue < 0f)
            {
                archetype = ZombieArchetype.Tracker;
                return true;
            }
        }

        if (_allowHeavy)
        {
            randomValue -= _heavyWeight;

            if (randomValue < 0f)
            {
                archetype = ZombieArchetype.Heavy;
                return true;
            }
        }

        if (_allowHunter)
        {
            archetype = ZombieArchetype.Hunter;
            return true;
        }

        return false;
    }

    public bool HasValidArchetypeSelection()
    {
        if (_archetypeSelectionMode == ZombieArchetypeSelectionMode.Specific)
        {
            return true;
        }

        bool hasTracker = _allowTracker && _trackerWeight > 0f;
        bool hasHeavy = _allowHeavy && _heavyWeight > 0f;
        bool hasHunter = _allowHunter && _hunterWeight > 0f;

        return hasTracker || hasHeavy || hasHunter;
    }

    private void OnValidate()
    {
        _minSpawnCount = Mathf.Max(1, _minSpawnCount);
        _maxSpawnCount = Mathf.Max(_minSpawnCount, _maxSpawnCount);

        _maxGroupSize = Mathf.Max(1, _maxGroupSize);
        _maxAliveAtPoint = Mathf.Max(1, _maxAliveAtPoint);

        _minSpawnDelay = Mathf.Max(0f, _minSpawnDelay);
        _maxSpawnDelay = Mathf.Max(_minSpawnDelay, _maxSpawnDelay);

        _spawnRadius = Mathf.Max(0f, _spawnRadius);

        _trackerWeight = Mathf.Max(0f, _trackerWeight);
        _heavyWeight = Mathf.Max(0f, _heavyWeight);
        _hunterWeight = Mathf.Max(0f, _hunterWeight);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = _isEnabled ? Color.green : Color.red;
        Gizmos.DrawWireSphere(transform.position, 0.35f);

        if (_patrolPoints == null)
        {
            return;
        }

        Gizmos.color = Color.cyan;

        for (int i = 0; i < _patrolPoints.Length; i++)
        {
            Transform patrolPoint = _patrolPoints[i];

            if (patrolPoint == null)
            {
                continue;
            }

            Gizmos.DrawSphere(patrolPoint.position, 0.12f);
            Gizmos.DrawLine(transform.position, patrolPoint.position);
        }
    }
}
