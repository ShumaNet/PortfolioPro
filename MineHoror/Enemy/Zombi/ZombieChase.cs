using System;
using System.Collections;
using UnityEngine;

/* Компонент преследования игрока.
   Активируется при переходе ZombieStateMachine в Chase. Каждый кадр
   передаёт актуальную позицию игрока в ZombieMovement.MoveTo(), включает
   бег, а при выходе из Chase — останавливает движение и выключает бег.
   Не обнаруживает игрока, не меняет состояние, не управляет атакой. */
[DisallowMultipleComponent]
public class ZombieChase : MonoBehaviour
{
    [Header("Повторные попытки движения")]
    [Tooltip("Пауза между повторными попытками MoveTo, если он вернул false (секунды).")]
    [SerializeField][Min(0f)] private float _moveRetryInterval = 0.25f;

    [Header("Таймаут преследования")]
    [Tooltip("Максимальное время безуспешного преследования без прогресса (секунды). " +
             "При превышении вызывается OnChasePathFailed и движение останавливается.")]
    [SerializeField][Min(1f)] private float _maxChaseTimeout = 15f;

    [Header("Порог прогресса")]
    [Tooltip("Насколько должно сократиться расстояние до игрока, чтобы считать, что зомби продвигается. " +
             "Используется для сброса таймера преследования (метры).")]
    [SerializeField][Min(0f)] private float _progressDistanceEpsilon = 0.5f;

    [Header("Отладка")]
    [Tooltip("Показывать сообщения о преследовании в консоли.")]
    [SerializeField] private bool _logChase = true;

    /* Событие о неудачном преследовании. Передаёт причину (для отладки/логики).
       Состояние НЕ меняется — решение принимает внешняя система. */
    public event Action<string> OnChasePathFailed;

    private Zombie _zombie;
    private ZombieMovement _movement;
    private ZombieStateMachine _stateMachine;

    private Transform _playerTransform;
    private bool _isInitialized;
    private bool _isSubscribed;
    private bool _isChasing;
    private Coroutine _chaseCoroutine;

    private float _timeSinceLastProgress;
    private float _distanceAtLastProgress;

    /* True, если преследование активно. */
    public bool IsChasing => _isChasing;

    /* True, если Initialize выполнена. */
    public bool IsInitialized => _isInitialized;

    
    // Жизненный цикл
    
    private void Awake()
    {
        _zombie = GetComponent<Zombie>();
        _movement = GetComponent<ZombieMovement>();
        _stateMachine = GetComponent<ZombieStateMachine>();

        if (_zombie == null) LogError("Отсутствует Zombie.");
        if (_movement == null) LogError("Отсутствует ZombieMovement.");
        if (_stateMachine == null) LogError("Отсутствует ZombieStateMachine.");
    }

    private void OnEnable()
    {
        TrySubscribe();

        /* Если компонент уже инициализирован и зомби в Chase — запускаем. */
        if (_isInitialized && _stateMachine != null && _stateMachine.IsInState(ZombieState.Chase) && !_isChasing)
        {
            Log("Включение: зомби в Chase — запускаем преследование.");
            BeginChase();
        }
    }

    private void OnDisable()
    {
        AbortChase();
        Unsubscribe();
    }

 
    // Инициализация
   
    /* Вызывается после Zombie.Initialize(config), ZombieMovement.Initialize()
       и ZombieStateMachine.Initialize(). */
    public void Initialize(Transform playerTransform)
    {
        if (_isInitialized)
        {
            LogWarning("Повторная инициализация проигнорирована.");
            return;
        }

        if (_zombie == null || !_zombie.IsInitialized)
        {
            LogError("Инициализация невозможна: Zombie.Initialize(config) ещё не выполнена.");
            return;
        }

        if (_movement == null || !_movement.IsInitialized)
        {
            LogError("Инициализация невозможна: ZombieMovement.Initialize() ещё не выполнена.");
            return;
        }

        if (_stateMachine == null || !_stateMachine.IsInitialized)
        {
            LogError("Инициализация невозможна: ZombieStateMachine.Initialize() ещё не выполнена.");
            return;
        }

        if (playerTransform == null)
        {
            LogError("Инициализация невозможна: playerTransform == null.");
            return;
        }

        _playerTransform = playerTransform;
        _isInitialized = true;
        TrySubscribe();

        /* Если зомби уже в Chase к моменту инициализации и компонент активен —
           запускаем сразу. Если компонент неактивен, OnEnable сделает это позже. */
        if (isActiveAndEnabled && _stateMachine.IsInState(ZombieState.Chase) && !_isChasing)
        {
            Log("Зомби уже в Chase при инициализации — запускаем преследование.");
            BeginChase();
        }

        Log("Инициализирован.");
    }

    
    // Подписки
    
    private void TrySubscribe()
    {
        if (!_isInitialized || _isSubscribed)
        {
            return;
        }

        /* Не подписываемся, пока компонент отключён. OnEnable вызовет повторно. */
        if (!isActiveAndEnabled)
        {
            return;
        }

        if (_stateMachine != null)
        {
            _stateMachine.OnStateChanged += HandleStateChanged;
        }

        _isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (!_isSubscribed)
        {
            return;
        }

        if (_stateMachine != null)
        {
            _stateMachine.OnStateChanged -= HandleStateChanged;
        }

        _isSubscribed = false;
    }

   
    // Обработка смены состояния
   
    private void HandleStateChanged(ZombieState previous, ZombieState current)
    {
        if (current == ZombieState.Chase)
        {
            if (!_isChasing)
            {
                BeginChase();
            }

            return;
        }

        if (!_isChasing)
        {
            return;
        }

        /* Любое другое состояние прекращает преследование. */
        AbortChase();
    }

    
    // Запуск и остановка преследования
    private void BeginChase()
    {
        if (_isChasing)
        {
            return;
        }

        if (_playerTransform == null)
        {
            LogWarning("Преследование невозможно: ссылка на игрока отсутствует.");
            OnChasePathFailed?.Invoke("PlayerTransform is null");
            return;
        }

        _isChasing = true;
        _timeSinceLastProgress = 0f;
        _distanceAtLastProgress = Vector3.Distance(transform.position, _playerTransform.position);

        _movement.SetRunning(true);
        _chaseCoroutine = StartCoroutine(ChaseRoutine());
        Log("Преследование начато.");
    }

    /* Внешнее/внутреннее прекращение преследования. Не меняет состояние. */
    private void AbortChase()
    {
        if (!_isChasing)
        {
            return;
        }

        StopRoutineAndFlags();
        Log("Преследование прекращено.");
    }

    private void StopRoutineAndFlags()
    {
        _isChasing = false;

        if (_chaseCoroutine != null)
        {
            StopCoroutine(_chaseCoroutine);
            _chaseCoroutine = null;
        }

        if (_movement != null && _movement.IsInitialized)
        {
            _movement.StopMovement();
            _movement.SetRunning(false);
        }
    }

    /* Публичное уведомление о провале пути. Движение останавливается,
       событие вызывается, состояние НЕ меняется. */
    private void FailChase(string reason)
    {
        LogWarning($"Преследование провалено: {reason}.");
        StopRoutineAndFlags();
        OnChasePathFailed?.Invoke(reason);
    }

   
    // Корутина преследования
    
    private IEnumerator ChaseRoutine()
    {
        /* Начальный yield — чтобы StartCoroutine успел вернуть ссылку. */
        yield return null;

        float retryTimer = 0f;

        while (_isChasing)
        {
            /* Безопасная проверка игрока: уничтоженный Transform == null. */
            if (_playerTransform == null)
            {
                FailChase("PlayerTransform destroyed");
                yield break;
            }

            Vector3 targetPosition = _playerTransform.position;
            bool moved = _movement.MoveTo(targetPosition);

            /* Таймер безуспешного преследования растёт НЕЗАВИСИМО от результата MoveTo. */
            _timeSinceLastProgress += Time.deltaTime;

            /* Оценка реального прогресса — только против зафиксированного расстояния. */
            float currentDistance = Vector3.Distance(transform.position, targetPosition);
            if (currentDistance < _distanceAtLastProgress - _progressDistanceEpsilon)
            {
                _timeSinceLastProgress = 0f;
                _distanceAtLastProgress = currentDistance;
            }

            if (_timeSinceLastProgress >= _maxChaseTimeout)
            {
                FailChase($"No progress for {_maxChaseTimeout} s");
                yield break;
            }

            /* Повторные попытки MoveTo с интервалом. */
            if (!moved)
            {
                retryTimer += Time.deltaTime;

                if (retryTimer < _moveRetryInterval)
                {
                    yield return null;
                    continue;
                }

                retryTimer = 0f;
            }
            else
            {
                retryTimer = 0f;
            }

            yield return null;
        }
    }

    
    // Логирование
    
    private void Log(string message)
    {
        if (_logChase)
        {
            Debug.Log($"[ZombieChase:{name}] {message}", this);
        }
    }

    private void LogWarning(string message)
    {
        if (_logChase)
        {
            Debug.LogWarning($"[ZombieChase:{name}] {message}", this);
        }
    }

    private void LogError(string message)
    {
        Debug.LogError($"[ZombieChase:{name}] {message}", this);
    }
}