using System.Collections;
using UnityEngine;

/* Компонент исследования звуков.
   Отвечает ТОЛЬКО за реакцию на услышанные звуки: переход в Investigate,
   движение к источнику через ZombieMovement, осмотр места и возврат
   к патрулированию. Не создаёт звуки, не управляет зрением, преследованием,
   атаками или групповым оповещением. Навигация — только через ZombieMovement. */
[DisallowMultipleComponent]
public class ZombieInvestigation : MonoBehaviour
{
    [Header("Осмотр места")]
    [Tooltip("Сколько секунд зомби осматривает место после прибытия к источнику звука.")]
    [SerializeField][Min(0f)] private float _investigationLookDuration = 3f;

    [Header("Ограничение времени движения")]
    [Tooltip("Максимальное время движения к источнику звука (секунды). " +
             "Если зомби не дошёл за это время, исследование прерывается.")]
    [SerializeField][Min(1f)] private float _maxTravelTime = 30f;

    [Header("Отладка")]
    [Tooltip("Показывать сообщения об исследовании в консоли.")]
    [SerializeField] private bool _logInvestigation = true;

    private Zombie _zombie;
    private ZombieMovement _movement;
    private ZombiePatrol _patrol;
    private ZombieHearing _hearing;
    private ZombieVision _vision;
    private ZombieStateMachine _stateMachine;

    private bool _isInitialized;
    private bool _isSubscribed;
    private bool _isInvestigating;
    private bool _isAbortedByExternal;
    private Coroutine _investigationCoroutine;
    private Vector3 _currentTargetPosition;
    private bool _hasPendingTarget;

    /* True, если исследование активно. */
    public bool IsInvestigating => _isInvestigating;

    /* True, если Initialize выполнена. */
    public bool IsInitialized => _isInitialized;

    
    // Жизненный цикл
    
    private void Awake()
    {
        _zombie = GetComponent<Zombie>();
        _movement = GetComponent<ZombieMovement>();
        _patrol = GetComponent<ZombiePatrol>();
        _hearing = GetComponent<ZombieHearing>();
        _vision = GetComponent<ZombieVision>();
        _stateMachine = GetComponent<ZombieStateMachine>();

        if (_zombie == null) LogError("Отсутствует Zombie.");
        if (_movement == null) LogError("Отсутствует ZombieMovement.");
        if (_patrol == null) LogError("Отсутствует ZombiePatrol.");
        if (_hearing == null) LogError("Отсутствует ZombieHearing.");
        if (_vision == null) LogError("Отсутствует ZombieVision.");
        if (_stateMachine == null) LogError("Отсутствует ZombieStateMachine.");
    }

    private void OnEnable()
    {
        /* Инициализация может произойти позже OnEnable. Подписка выполняется
           в Initialize() и здесь — идемпотентно через флаг _isSubscribed. */
        TrySubscribe();
    }

    private void OnDisable()
    {
        /* При отключении компонента — безопасно остановить исследование
           БЕЗ перевода в Patrol и БЕЗ очистки звуковой цели. */
        AbortOnDisable();
        Unsubscribe();
    }

    
    // Инициализация
    
    /* Вызывается после Zombie.Initialize(config) и после инициализации
       остальных компонентов. Повторный вызов игнорируется. */
    public void Initialize()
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

        if (_patrol == null || !_patrol.IsInitialized)
        {
            LogError("Инициализация невозможна: ZombiePatrol.Initialize() ещё не выполнена.");
            return;
        }

        if (_hearing == null || !_hearing.IsInitialized)
        {
            LogError("Инициализация невозможна: ZombieHearing.Initialize() ещё не выполнена.");
            return;
        }

        if (_vision == null || !_vision.IsInitialized)
        {
            LogError("Инициализация невозможна: ZombieVision.Initialize() ещё не выполнена.");
            return;
        }

        if (_stateMachine == null || !_stateMachine.IsInitialized)
        {
            LogError("Инициализация невозможна: ZombieStateMachine.Initialize() ещё не выполнена.");
            return;
        }

        _isInitialized = true;
        TrySubscribe();

        Log("Инициализирован.");
    }

    
    // Подписки
    
    private void TrySubscribe()
    {
        if (!_isInitialized || _isSubscribed)
        {
            return;
        }

        if (_hearing != null)
        {
            _hearing.OnSoundHeard += HandleSoundHeard;
        }

        if (_vision != null)
        {
            _vision.OnPlayerDetected += HandlePlayerDetected;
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

        if (_hearing != null)
        {
            _hearing.OnSoundHeard -= HandleSoundHeard;
        }

        if (_vision != null)
        {
            _vision.OnPlayerDetected -= HandlePlayerDetected;
        }

        if (_stateMachine != null)
        {
            _stateMachine.OnStateChanged -= HandleStateChanged;
        }

        _isSubscribed = false;
    }

    
    // Публичный API
    
    /* Ручной запуск исследования. В обычной работе вызывается из HandleSoundHeard.
       Публичный метод сам проверяет запрещённые состояния, не полагаясь
       на проверки снаружи. */
    public void StartInvestigation(Vector3 position)
    {
        if (!_isInitialized)
        {
            LogWarning("StartInvestigation проигнорирован: компонент не инициализирован.");
            return;
        }

        if (!CanStartInvestigation())
        {
            LogWarning("StartInvestigation проигнорирован: зомби в запрещённом состоянии.");
            return;
        }

        if (_isInvestigating)
        {
            /* Уже исследуем — обновляем цель, не запускаем вторую корутину.
               Корутина увидит _hasPendingTarget и переключится на новую цель
               как при движении, так и при осмотре. */
            _currentTargetPosition = position;
            _hasPendingTarget = true;
            Log($"Обновлена цель исследования: {position}.");
            return;
        }

        _currentTargetPosition = position;
        _isInvestigating = true;
        _isAbortedByExternal = false;
        _hasPendingTarget = false;

        _stateMachine.ChangeState(ZombieState.Investigate);

        if (_patrol.IsPatrolling)
        {
            _patrol.StopPatrol();
        }

        _investigationCoroutine = StartCoroutine(InvestigationRoutine());
        Log($"Начато исследование позиции {position}.");
    }

    /* Останавливает исследование без возврата в Patrol и без очистки
       звуковой цели. Используется для внешнего прерывания. */
    public void StopInvestigation()
    {
        if (!_isInvestigating)
        {
            return;
        }

        AbortByExternal();
    }

    /* Проверяет, разрешён ли запуск исследования в текущем состоянии. */
    private bool CanStartInvestigation()
    {
        if (_stateMachine == null)
        {
            return false;
        }

        if (_stateMachine.IsInState(ZombieState.Chase) ||
            _stateMachine.IsInState(ZombieState.Detection) ||
            _stateMachine.IsInState(ZombieState.Attack) ||
            _stateMachine.IsInState(ZombieState.Dead))
        {
            return false;
        }

        return true;
    }

    
    // Обработка событий
    
    private void HandleSoundHeard(Vector3 position, float volume, string soundType, float priority)
    {
        if (!_isInitialized)
        {
            return;
        }

        /* Дополнительная проверка здесь не нужна: StartInvestigation сам
           проверит состояние. Но оставляем раннее отсечение, чтобы не
           дёргать публичный метод в бою. */
        if (!CanStartInvestigation())
        {
            return;
        }

        StartInvestigation(position);
    }

    private void HandlePlayerDetected(Vector3 lastKnownPosition)
    {
        if (_isInvestigating)
        {
            AbortByExternal();
        }
    }

    private void HandleStateChanged(ZombieState previous, ZombieState current)
    {
        if (!_isInvestigating)
        {
            return;
        }

        if (current == ZombieState.Chase ||
            current == ZombieState.Detection ||
            current == ZombieState.Attack ||
            current == ZombieState.Dead)
        {
            AbortByExternal();
        }
    }

    /* Внешнее прерывание: остановить корутину, но НЕ очищать звук
       и НЕ возвращать в Patrol — управление уже у другой системы. */
    private void AbortByExternal()
    {
        if (!_isInvestigating)
        {
            return;
        }

        _isAbortedByExternal = true;
        StopRoutineAndFlags();
        Log("Исследование прервано внешней системой.");
    }

    /* Прерывание при отключении компонента. Не трогает Patrol и звук. */
    private void AbortOnDisable()
    {
        if (!_isInvestigating)
        {
            return;
        }

        _isAbortedByExternal = true;
        StopRoutineAndFlags();
        Log("Исследование остановлено при отключении компонента.");
    }

    /* Общая очистка корутины и флагов без побочных эффектов на Patrol/звук. */
    private void StopRoutineAndFlags()
    {
        _isInvestigating = false;
        _hasPendingTarget = false;

        if (_investigationCoroutine != null)
        {
            StopCoroutine(_investigationCoroutine);
            _investigationCoroutine = null;
        }

        if (_movement != null && _movement.IsInitialized)
        {
            _movement.StopMovement();
        }
    }

    
    // Корутина исследования
    
    private IEnumerator InvestigationRoutine()
    {
        /* Начальный yield — чтобы StartCoroutine успел вернуть ссылку до
           возможного завершения корутины. */
        yield return null;

        while (_isInvestigating)
        {
            Vector3 target = _currentTargetPosition;
            _hasPendingTarget = false;

            bool moved = _movement.MoveTo(target);
            if (!moved)
            {
                /* Если уже поступила новая цель — не завершаем, а пробуем новую. */
                if (_hasPendingTarget)
                {
                    Log($"Не удалось начать движение к {target}, но есть новая цель — переключаемся.");
                    continue;
                }

                LogWarning($"Не удалось отправить зомби к {target}. Исследование прервано.");
                FinishInvestigation();
                yield break;
            }

            /* Движение с ограничением времени.
               Проверяем _hasPendingTarget на каждом кадре — если пришёл новый звук,
               прерываем ожидание старой точки и уходим на новую итерацию. */
            float travelElapsed = 0f;
            bool reached = false;
            bool redirected = false;

            while (_isInvestigating)
            {
                if (_hasPendingTarget)
                {
                    _movement.StopMovement();
                    redirected = true;
                    break;
                }

                if (_movement.HasReachedDestination)
                {
                    reached = true;
                    break;
                }

                travelElapsed += Time.deltaTime;
                if (travelElapsed >= _maxTravelTime)
                {
                    break;
                }

                yield return null;
            }

            if (!_isInvestigating)
            {
                yield break;
            }

            if (redirected)
            {
                /* Новая цель получена — продолжаем ту же корутину с новой позицией. */
                continue;
            }

            if (!reached)
            {
                /* Превышено время движения. Если есть новая цель — пробуем её. */
                if (_hasPendingTarget)
                {
                    Log($"Превышено время движения к {target}, но есть новая цель — переключаемся.");
                    continue;
                }

                LogWarning($"Превышено время движения ({_maxTravelTime} с) к {target}. Исследование прервано.");
                FinishInvestigation();
                yield break;
            }

            _movement.StopMovement();

            /* Осмотр места. Новый звук во время осмотра — обновляем цель. */
            float lookElapsed = 0f;
            while (lookElapsed < _investigationLookDuration && _isInvestigating && !_hasPendingTarget)
            {
                lookElapsed += Time.deltaTime;
                yield return null;
            }

            if (!_isInvestigating)
            {
                yield break;
            }

            if (!_hasPendingTarget)
            {
                /* Осмотр завершён, новых звуков нет — выходим из цикла. */
                break;
            }
        }

        if (_isInvestigating)
        {
            FinishInvestigation();
        }
    }

    /* Завершает исследование естественным путём: очищает звуковую цель,
       возвращает к патрулированию, переводит в Patrol.
       При внешнем прерывании не трогает Patrol и звук. */
    private void FinishInvestigation()
    {
        _isInvestigating = false;
        _hasPendingTarget = false;

        if (_investigationCoroutine != null)
        {
            StopCoroutine(_investigationCoroutine);
            _investigationCoroutine = null;
        }

        _movement.StopMovement();

        if (!_isAbortedByExternal)
        {
            _hearing.ClearActiveSound();
            _stateMachine.ChangeState(ZombieState.Patrol);
            _patrol.StartPatrol();
        }

        _isAbortedByExternal = false;
        Log("Исследование завершено.");
    }

   
    // Логирование
    
    private void Log(string message)
    {
        if (_logInvestigation)
        {
            Debug.Log($"[ZombieInvestigation:{name}] {message}", this);
        }
    }

    private void LogWarning(string message)
    {
        if (_logInvestigation)
        {
            Debug.LogWarning($"[ZombieInvestigation:{name}] {message}", this);
        }
    }

    private void LogError(string message)
    {
        Debug.LogError($"[ZombieInvestigation:{name}] {message}", this);
    }
}