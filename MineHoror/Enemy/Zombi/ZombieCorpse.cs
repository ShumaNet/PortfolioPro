
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ZombieCorpse : MonoBehaviour
{
    [Header("Player")]
    [SerializeField, Min(0f)] private float _disappearDistance = 20f;

    [Header("Sinking")]
    [SerializeField, Min(0f)] private float _sinkDepth = 3f;
    [SerializeField, Min(0.01f)] private float _sinkDuration = 2f;

    [Header("Corpse Trace")]
    [SerializeField] private GameObject _corpseTracePrefab;

    private Transform _playerTransform;
    private Coroutine _lifecycleRoutine;

    private bool _isInitialized;
    private bool _isLifecycleStarted;

    public bool IsInitialized => _isInitialized;
    public bool IsLifecycleStarted => _isLifecycleStarted;

    public void Initialize(Transform playerTransform)
    {
        if (_isInitialized)
        {
            Debug.LogWarning(
                "ZombieCorpse: Already initialized.", this);
            return;
        }

        if (playerTransform == null)
        {
            Debug.LogError(
                "ZombieCorpse: Player Transform is missing.", this);
            return;
        }

        _playerTransform = playerTransform;
        _isInitialized = true;
    }

    public void BeginCorpseLifecycle()
    {
        if (!_isInitialized)
        {
            Debug.LogError(
                "ZombieCorpse: Initialize must be called first.", this);
            return;
        }

        if (_isLifecycleStarted)
        {
            return;
        }

        _isLifecycleStarted = true;
        _lifecycleRoutine = StartCoroutine(CorpseLifecycleRoutine());
    }

    private IEnumerator CorpseLifecycleRoutine()
    {
        while (_playerTransform != null)
        {
            float distanceSquared =
                (transform.position - _playerTransform.position).sqrMagnitude;

            if (distanceSquared >= _disappearDistance * _disappearDistance)
            {
                break;
            }

            yield return null;
        }

        if (_playerTransform == null)
        {
            Debug.LogWarning(
                "ZombieCorpse: Player Transform was destroyed. Corpse will remain.",
                this);

            _lifecycleRoutine = null;
            yield break;
        }

        CreateCorpseTrace();

        yield return SinkCorpseRoutine();

        Destroy(gameObject);
    }

    private void CreateCorpseTrace()
    {
        if (_corpseTracePrefab == null)
        {
            Debug.LogWarning(
                "ZombieCorpse: Corpse trace prefab is not assigned.", this);
            return;
        }

        Instantiate(
            _corpseTracePrefab,
            transform.position,
            transform.rotation);
    }

    private IEnumerator SinkCorpseRoutine()
    {
        Vector3 startPosition = transform.position;
        Vector3 targetPosition =
            startPosition + Vector3.down * _sinkDepth;

        float elapsedTime = 0f;

        while (elapsedTime < _sinkDuration)
        {
            elapsedTime += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsedTime / _sinkDuration);

            transform.position = Vector3.Lerp(
                startPosition,
                targetPosition,
                progress);

            yield return null;
        }

        transform.position = targetPosition;
    }

    private void OnDisable()
    {
        if (_lifecycleRoutine != null)
        {
            StopCoroutine(_lifecycleRoutine);
            _lifecycleRoutine = null;
        }
    }

    private void OnValidate()
    {
        _disappearDistance = Mathf.Max(0f, _disappearDistance);
        _sinkDepth = Mathf.Max(0f, _sinkDepth);
        _sinkDuration = Mathf.Max(0.01f, _sinkDuration);
    }
}
