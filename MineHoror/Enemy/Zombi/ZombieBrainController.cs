
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class ZombieBrainController : MonoBehaviour
{
    [Header("Detection")]
    [Tooltip("Продолжительность анимации обнаружения. Должна соответствовать длине Detection-анимации.")]
    [SerializeField][Min(0f)] private float _detectionDuration = 1f;

    [Header("Debug")]
    [SerializeField] private bool _logBrain = true;

    private Zombie _zombie;
    private ZombieVision _vision;
    private ZombiePatrol _patrol;
    private ZombieStateMachine _stateMachine;
    private ZombieChase _chase;
    private ZombieAttack _attack;
    private ZombieSearch _search;

    private Transform _playerTransform;

    private bool _isInitialized;
    private bool _isSubscribed;

    private Coroutine _detectionCoroutine;

    public bool IsInitialized => _isInitialized;

    private void Awake()
    {
        _zombie = GetComponent<Zombie>();
        _vision = GetComponent<ZombieVision>();
        _patrol = GetComponent<ZombiePatrol>();
        _stateMachine = GetComponent<ZombieStateMachine>();
        _chase = GetComponent<ZombieChase>();
        _attack = GetComponent<ZombieAttack>();
        _search = GetComponent<ZombieSearch>();
    }

    private void OnEnable()
    {
        TrySubscribe();
    }

    private void OnDisable()
    {
        StopDetectionRoutine();
        Unsubscribe();
    }

    public void Initialize(Transform playerTransform)
    {
        if (_isInitialized)
        {
            LogWarning("Повторная инициализация проигнорирована.");
            return;
        }

        if (playerTransform == null)
        {
            LogError("Не передан Transform игрока.");
            return;
        }

        if (_zombie == null || !_zombie.IsInitialized ||
            _vision == null || !_vision.IsInitialized ||
            _patrol == null || !_patrol.IsInitialized ||
            _stateMachine == null || !_stateMachine.IsInitialized ||
            _chase == null || !_chase.IsInitialized ||
            _attack == null || !_attack.IsInitialized ||
            _search == null || !_search.IsInitialized)
        {
            LogError("Не все обязательные компоненты инициализированы.");
            return;
        }

        _playerTransform = playerTransform;
        _isInitialized = true;

        TrySubscribe();

        HandleCurrentState(_stateMachine.CurrentState);

        Log("Инициализирован.");
    }

    private void TrySubscribe()
    {
        if (!_isInitialized || _isSubscribed || !isActiveAndEnabled)
        {
            return;
        }

        _vision.OnPlayerDetected += HandlePlayerDetected;
        _stateMachine.OnStateChanged += HandleStateChanged;
        _chase.OnChasePathFailed += HandleChasePathFailed;

        _isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (!_isSubscribed)
        {
            return;
        }

        if (_vision != null)
        {
            _vision.OnPlayerDetected -= HandlePlayerDetected;
        }

        if (_stateMachine != null)
        {
            _stateMachine.OnStateChanged -= HandleStateChanged;
        }

        if (_chase != null)
        {
            _chase.OnChasePathFailed -= HandleChasePathFailed;
        }

        _isSubscribed = false;
    }

    private void Update()
    {
        if (!_isInitialized)
        {
            return;
        }

        if (_stateMachine.IsInState(ZombieState.Chase))
        {
            UpdateChaseDecision();
            return;
        }

        if (_stateMachine.IsInState(ZombieState.Attack))
        {
            UpdateAttackDecision();
        }
    }

    private void HandlePlayerDetected(Vector3 lastKnownPosition)
    {
        if (!_isInitialized)
        {
            return;
        }

        ZombieState currentState = _stateMachine.CurrentState;

        if (currentState == ZombieState.Dead ||
            currentState == ZombieState.Attack ||
            currentState == ZombieState.Chase ||
            currentState == ZombieState.Detection)
        {
            return;
        }

        StopDetectionRoutine();

        _stateMachine.ChangeState(ZombieState.Detection);

        _detectionCoroutine = StartCoroutine(DetectionRoutine());

        Log($"Игрок обнаружен. Последняя позиция: {lastKnownPosition}.");
    }

    private IEnumerator DetectionRoutine()
    {
        float elapsed = 0f;

        while (elapsed < _detectionDuration)
        {
            if (!_stateMachine.IsInState(ZombieState.Detection))
            {
                _detectionCoroutine = null;
                yield break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        _detectionCoroutine = null;

        if (!_stateMachine.IsInState(ZombieState.Detection))
        {
            yield break;
        }

        if (_vision.IsPlayerVisible)
        {
            _stateMachine.ChangeState(ZombieState.Chase);
            Log("Анимация обнаружения завершена. Начинается преследование.");
            yield break;
        }

        if (_vision.HasLastKnownPosition)
        {
            _stateMachine.ChangeState(ZombieState.Search);
            Log("Игрок потерян во время обнаружения. Начинается поиск.");
            yield break;
        }

        _stateMachine.ChangeState(ZombieState.ReturnToTerritory);
        Log("Последняя известная позиция устарела. Возвращение на территорию.");
    }

    private void UpdateChaseDecision()
    {
        if (_playerTransform == null)
        {
            _stateMachine.ChangeState(ZombieState.ReturnToTerritory);
            return;
        }

        if (!_vision.IsPlayerVisible)
        {
            return;
        }

        float distance = Vector3.Distance(transform.position, _playerTransform.position);

        if (distance <= _zombie.Config.AttackRange)
        {
            _stateMachine.ChangeState(ZombieState.Attack);
        }
    }

    private void UpdateAttackDecision()
    {
        if (_attack.IsAttacking || _attack.IsAttackPending)
        {
            return;
        }

        if (_vision.IsPlayerVisible)
        {
            _stateMachine.ChangeState(ZombieState.Chase);
            return;
        }

        if (_vision.HasLastKnownPosition)
        {
            _stateMachine.ChangeState(ZombieState.Search);
            return;
        }

        _stateMachine.ChangeState(ZombieState.ReturnToTerritory);
    }

    private void HandleChasePathFailed(string reason)
    {
        if (!_isInitialized ||
            !_stateMachine.IsInState(ZombieState.Chase))
        {
            return;
        }

        LogWarning($"Путь преследования недоступен: {reason}");

        if (!_vision.IsPlayerVisible && _vision.HasLastKnownPosition)
        {
            _stateMachine.ChangeState(ZombieState.Search);
            return;
        }

        _stateMachine.ChangeState(ZombieState.ReturnToTerritory);
    }

    private void HandleStateChanged(ZombieState previous, ZombieState current)
    {
        HandleCurrentState(current);

        if (current != ZombieState.Detection)
        {
            StopDetectionRoutine();
        }
    }

    private void HandleCurrentState(ZombieState current)
    {
        if (current == ZombieState.Patrol)
        {
            if (_patrol != null && _patrol.IsInitialized && !_patrol.IsPatrolling)
            {
                _patrol.StartPatrol();
            }

            return;
        }

        if (_patrol != null && _patrol.IsPatrolling)
        {
            _patrol.StopPatrol();
        }
    }

    private void StopDetectionRoutine()
    {
        if (_detectionCoroutine == null)
        {
            return;
        }

        StopCoroutine(_detectionCoroutine);
        _detectionCoroutine = null;
    }

    private void Log(string message)
    {
        if (_logBrain)
        {
            Debug.Log($"[ZombieBrainController:{name}] {message}", this);
        }
    }

    private void LogWarning(string message)
    {
        if (_logBrain)
        {
            Debug.LogWarning($"[ZombieBrainController:{name}] {message}", this);
        }
    }

    private void LogError(string message)
    {
        Debug.LogError($"[ZombieBrainController:{name}] {message}", this);
    }
}
