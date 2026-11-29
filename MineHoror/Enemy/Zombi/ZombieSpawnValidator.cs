
using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent]
public sealed class ZombieSpawnValidator : MonoBehaviour
{
    [Header("NavMesh")]
    [SerializeField, Min(0.01f)]
    private float _navMeshSampleDistance = 1f;

    [SerializeField]
    private int _navMeshAreaMask = NavMesh.AllAreas;

    [Header("Position")]
    [SerializeField, Min(0f)]
    private float _maxOffsetFromSpawnPoint = 1.5f;

    [SerializeField, Min(0.01f)]
    private float _spawnCheckRadius = 0.4f;

    [SerializeField]
    private LayerMask _obstacleMask;

    public bool TryGetValidSpawnPosition(
        ZombieSpawnPoint spawnPoint,
        out Vector3 spawnPosition)
    {
        spawnPosition = Vector3.zero;

        if (spawnPoint == null || !spawnPoint.IsEnabled)
        {
            return false;
        }

        Vector3 origin = spawnPoint.transform.position;

        Vector2 randomOffset = Random.insideUnitCircle *
                               spawnPoint.SpawnRadius;

        Vector3 candidatePosition = origin + new Vector3(
            randomOffset.x,
            0f,
            randomOffset.y);

        float maxAllowedOffset = Mathf.Min(
            _maxOffsetFromSpawnPoint,
            spawnPoint.SpawnRadius);

        if (Vector3.Distance(origin, candidatePosition) >
            maxAllowedOffset)
        {
            return false;
        }

        if (!NavMesh.SamplePosition(
                candidatePosition,
                out NavMeshHit hit,
                _navMeshSampleDistance,
                _navMeshAreaMask))
        {
            return false;
        }

        if (Vector3.Distance(origin, hit.position) >
            maxAllowedOffset)
        {
            return false;
        }

        if (Physics.CheckSphere(
                hit.position,
                _spawnCheckRadius,
                _obstacleMask,
                QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        spawnPosition = hit.position;

        return true;
    }

    private void OnValidate()
    {
        _navMeshSampleDistance = Mathf.Max(
            0.01f,
            _navMeshSampleDistance);

        _maxOffsetFromSpawnPoint = Mathf.Max(
            0f,
            _maxOffsetFromSpawnPoint);

        _spawnCheckRadius = Mathf.Max(
            0.01f,
            _spawnCheckRadius);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;

        Gizmos.DrawWireSphere(
            transform.position,
            _maxOffsetFromSpawnPoint);
    }
}
