
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ZombieCorpseInspection : MonoBehaviour
{
    private const float MinimumSearchInterval = 0.25f;
    private const float MaximumSearchInterval = 10f;

    [Header("Detection")]
    [SerializeField, Min(0.1f)] private float _detectionRadius = 8f;
    [SerializeField, Min(0.25f)] private float _searchInterval = 1f;
    [SerializeField] private LayerMask _corpseMask;

    [Header("Movement")]
    [SerializeField, Min(1f)] private float _maxTravelTime = 15f;

    private Zombie _zombie;
    private ZombieMovement _movement;
    private ZombiePatrol _patrol;
    private ZombieStateMachine _stateMachine;
    private ZombieVision _vision;
    private ZombieHearing _hearing;

    private Coroutine _searchRoutine;
    private Coroutine _inspectionRoutine;

    private ZombieCorpse _currentCorpse;

    private bool _isInitialized;
    private bool _isSubscribed;

    public bool IsInitialized => _isInitialized;

    public bool IsInspecting { get; private set; }

    public void Initialize()
    {
        if (_isInitialized)
        {
            Debug.LogWarning(
                "ZombieCorpseInspection: Already initialized.", this);
            return;
        }

        if (!TryGetComponent(out _zombie) ||
            !_zombie.IsInitialized)
        {
            Debug.LogError(
                "ZombieCorpseInspection: Zombie must be initialized first.",
                this);
            return;
        }

        if (!TryGetComponent(out _movement) ||
            !TryGetComponent(out _patrol) ||
            !TryGetComponent(out _stateMachine) ||
            !TryGetComponent(out _vision) ||
            !TryGetComponent(out _hearing))
        {
            Debug.LogError(
                "ZombieCorpseInspection: Required AI components are missing.",
                this);
            return;
        }

        _isInitialized = true;

        TrySubscribe();

        if (CanSearchForCorpse())
        {
            StartSearchRoutine();
        }
    }

    private void OnEnable()
    {
        TrySubscribe();

        if (_isInitialized && CanSearchForCorpse())
        {
            StartSearchRoutine();
        }
    }

    private void TrySubscribe()
    {
        if (!_isInitialized || !isActiveAndEnabled || _isSubscribed)
        {
            return;
        }

        _vision.OnPlayerDetected += HandlePlayerDetected;
        _hearing.OnSoundHeard += HandleSoundHeard;
        _stateMachine.OnStateChanged += HandleStateChanged;

        _isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (!_isSubscribed)
        {
            return;
        }

        _vision.OnPlayerDetected -= HandlePlayerDetected;
        _hearing.OnSoundHeard -= HandleSoundHeard;
        _stateMachine.OnStateChanged -= HandleStateChanged;

        _isSubscribed = false;
    }

    private bool CanSearchForCorpse()
    {
        if (!_isInitialized || !isActiveAndEnabled)
        {
            return false;
        }

        ZombieState currentState = _stateMachine.CurrentState;

        return currentState == ZombieState.Patrol ||
               currentState == ZombieState.Idle;
    }

    private void StartSearchRoutine()
    {
        if (_searchRoutine != null || IsInspecting)
        {
            return;
        }

        _searchRoutine = StartCoroutine(SearchRoutine());
    }

    private IEnumerator SearchRoutine()
    {
        while (CanSearchForCorpse())
        {
            ZombieCorpse corpse = FindNearestCorpse();

            if (corpse != null)
            {
                if (TryStartInspection(corpse))
                {
                    _searchRoutine = null;
                    yield break;
                }
            }

            yield return new WaitForSeconds(_searchInterval);
        }

        _searchRoutine = null;
    }

    private ZombieCorpse FindNearestCorpse()
    {
        Collider[] colliders = Physics.OverlapSphere(
            transform.position,
            _detectionRadius,
            _corpseMask,
            QueryTriggerInteraction.Collide);

        ZombieCorpse nearestCorpse = null;
        float nearestDistanceSquared = float.MaxValue;

        for (int i = 0; i < colliders.Length; i++)
        {
            Collider corpseCollider = colliders[i];

            if (corpseCollider == null)
            {
                continue;
            }

            ZombieCorpse corpse =
                corpseCollider.GetComponentInParent<ZombieCorpse>();

            if (corpse == null || corpse.gameObject == gameObject)
            {
                continue;
            }

            float distanceSquared =
                (corpse.transform.position - transform.position).sqrMagnitude;

            if (distanceSquared >= nearestDistanceSquared)
            {
                continue;
            }

            nearestDistanceSquared = distanceSquared;
            nearestCorpse = corpse;
        }

        return nearestCorpse;
    }

    private bool TryStartInspection(ZombieCorpse corpse)
    {
        if (corpse == null || !CanSearchForCorpse())
        {
            return false;
        }

        _currentCorpse = corpse;

        if (_searchRoutine != null)
        {
            StopCoroutine(_searchRoutine);
            _searchRoutine = null;
        }

        _patrol.StopPatrol();

        _stateMachine.ChangeState(ZombieState.InspectCorpse);

        if (!_stateMachine.IsInState(ZombieState.InspectCorpse))
        {
            _currentCorpse = null;
            return false;
        }

        IsInspecting = true;

        _inspectionRoutine = StartCoroutine(InspectionRoutine());

        return true;
    }

    private IEnumerator InspectionRoutine()
    {
        if (_currentCorpse == null)
        {
            AbortInspection();
            yield break;
        }

        bool destinationReached = false;
        float elapsedTime = 0f;

        bool movementStarted = _movement.MoveTo(
            _currentCorpse.transform.position);

        if (!movementStarted)
        {
            FinishInspection();
            yield break;
        }

        while (elapsedTime < _maxTravelTime)
        {
            if (!CanContinueInspection())
            {
                AbortInspection();
                yield break;
            }

            if (_currentCorpse == null)
            {
                FinishInspection();
                yield break;
            }

            if (_movement.HasReachedDestination)
            {
                destinationReached = true;
                break;
            }

            elapsedTime += Time.deltaTime;

            yield return null;
        }

        if (!destinationReached)
        {
            FinishInspection();
            yield break;
        }

        _movement.StopMovement();

        float inspectionDuration = _zombie.Config.CorpseInspectDuration;

        if (inspectionDuration > 0f)
        {
            yield return new WaitForSeconds(inspectionDuration);
        }

        if (!CanContinueInspection())
        {
            AbortInspection();
            yield break;
        }

        FinishInspection();
    }

    private bool CanContinueInspection()
    {
        return IsInspecting &&
               _stateMachine.IsInState(ZombieState.InspectCorpse);
    }

    private void HandlePlayerDetected(Vector3 playerPosition)
    {
        AbortInspection();
    }

    private void HandleSoundHeard(
        Vector3 soundPosition,
        float effectiveVolume,
        string soundType,
        float priority)
    {
        AbortInspection();
    }

    private void HandleStateChanged(
        ZombieState previousState,
        ZombieState newState)
    {
        if (IsInspecting &&
            newState != ZombieState.InspectCorpse)
        {
            AbortInspection();
            return;
        }

        if (newState == ZombieState.Patrol ||
            newState == ZombieState.Idle)
        {
            StartSearchRoutine();
        }
    }

    private void FinishInspection()
    {
        StopInspectionRoutine();

        _currentCorpse = null;

        if (!_stateMachine.IsInState(ZombieState.InspectCorpse))
        {
            return;
        }

        _stateMachine.ChangeState(ZombieState.Patrol);
        _patrol.StartPatrol();
    }

    private void AbortInspection()
    {
        bool wasInspecting = IsInspecting;

        StopInspectionRoutine();

        _currentCorpse = null;

        if (wasInspecting)
        {
            _movement.StopMovement();
        }
    }

    private void StopInspectionRoutine()
    {
        if (_inspectionRoutine != null)
        {
            StopCoroutine(_inspectionRoutine);
            _inspectionRoutine = null;
        }

        IsInspecting = false;
    }

    private void OnDisable()
    {
        Unsubscribe();

        if (_searchRoutine != null)
        {
            StopCoroutine(_searchRoutine);
            _searchRoutine = null;
        }

        AbortInspection();
    }

    private void OnValidate()
    {
        _detectionRadius = Mathf.Max(0.1f, _detectionRadius);

        _searchInterval = Mathf.Clamp(
            _searchInterval,
            MinimumSearchInterval,
            MaximumSearchInterval);

        _maxTravelTime = Mathf.Max(1f, _maxTravelTime);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, _detectionRadius);
    }
}
