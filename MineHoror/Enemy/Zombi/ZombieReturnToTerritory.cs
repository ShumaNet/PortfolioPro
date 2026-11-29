using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/* Компонент возвращения зомби на свою территорию патрулирования.
   Реагирует на переход в ZombieState.ReturnToTerritory, перебирает точки
   территории через ZombiePatrol.PatrolPointCount/GetPatrolPoint, ведёт зомби
   к ближайшей доступной точке через ZombieMovement, при неудаче пробует
   следующую. Патруль запускается только после реально достигнутой точки. */
[DisallowMultipleComponent]
public class ZombieReturnToTerritory : MonoBehaviour
{
    [Header("Ограничение времени движения")]
    [Tooltip("Максимальное время движения к одной точке территории (секунды). " +
             "Если зомби не дошёл за это время, пробуется следующая точка.")]
    [SerializeField][Min(1f)] private float _maxTravelTime = 30f;

    [Header("Отладка")]
    [Tooltip("Показывать сообщения о возвращении в консоли.")]
    [SerializeField] private bool _logReturn = true;

    private Zombie _zombie;
    private ZombieMovement _movement;
    private ZombiePatrol _patrol;
    private ZombieVision _vision;
    private ZombieStateMachine _stateMachine;

    private bool _isInitialized;
    private bool _isSubscribed;
    private bool _isReturning;
    private Coroutine _returnCoroutine;

    /* True, если возвращение активно. */
    public bool IsReturning => _isReturning;

    /* True, если Initialize выполнена. */
    public bool IsInitialized => _isInitialized;

   
    // Жизненный цикл
  
    private void Awake()
    {
        _zombie = GetComponent<Zombie>();
        _movement = GetComponent<ZombieMovement>();
        _patrol = GetComponent<ZombiePatrol>();
        _vision = GetComponent<ZombieVision>();
        _stateMachine = GetComponent<ZombieStateMachine>();

        if (_zombie == null) LogError("Отсутствует Zombie.");
        if (_movement == null) LogError("Отсутствует ZombieMovement.");
        if (_patrol == null) LogError("Отсутствует ZombiePatrol.");
        if (_vision == null) LogError("Отсутствует ZombieVision.");
        if (_stateMachine == null) LogError("Отсутствует ZombieStateMachine.");
    }

    private void OnEnable()
    {
        TrySubscribe();
    }

    private void OnDisable()
    {
        AbortOnDisable();
        Unsubscribe();
    }

  
    // Инициализация
   
    /* Вызывается после Zombie.Initialize(config) и инициализации зависимостей. */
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

        /* Если зомби уже в ReturnToTerritory к моменту инициализации —
           запускаем возвращение немедленно, не ждём повторного события. */
        if (_stateMachine.IsInState(ZombieState.ReturnToTerritory) && !_isReturning)
        {
            Log("Зомби уже в ReturnToTerritory при инициализации — запускаем возвращение.");
            BeginReturn();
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

        if (!isActiveAndEnabled)
        {
            return;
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

   
    // Обработка событий
   
    private void HandlePlayerDetected(Vector3 lastKnownPosition)
    {
        if (_isReturning)
        {
            AbortReturn();
        }
    }

    private void HandleStateChanged(ZombieState previous, ZombieState current)
    {
        if (current == ZombieState.ReturnToTerritory && !_isReturning)
        {
            BeginReturn();
            return;
        }

        if (!_isReturning)
        {
            return;
        }

        if (current != ZombieState.ReturnToTerritory)
        {
            AbortReturn();
        }
    }


    // Запуск возвращения

    private void BeginReturn()
    {
        if (_isReturning)
        {
            return;
        }

        List<Vector3> targets = CollectSortedPatrolPoints();

        if (targets.Count == 0)
        {
            LogWarning("Нет доступных точек территории. Возвращение отменено.");
            FinishWithoutPatrol();
            return;
        }

        _isReturning = true;
        _returnCoroutine = StartCoroutine(ReturnRoutine(targets));
        Log($"Начато возвращение. Точек для попытки: {targets.Count}.");
    }

    /* Собирает валидные точки территории из ZombiePatrol через публичные
       PatrolPointCount/GetPatrolPoint, сортирует по расстоянию от зомби
       (ближайшие первыми). Возвращает список без null/уничтоженных точек. */
    private List<Vector3> CollectSortedPatrolPoints()
    {
        List<Vector3> result = new List<Vector3>();

        if (_patrol == null)
        {
            return result;
        }

        int count = _patrol.PatrolPointCount;

        for (int i = 0; i < count; i++)
        {
            Transform point = _patrol.GetPatrolPoint(i);

            if (point == null)
            {
                continue;
            }

            result.Add(point.position);
        }

        Vector3 currentPosition = transform.position;

        result.Sort((Vector3 a, Vector3 b) =>
        {
            float distA = (a - currentPosition).sqrMagnitude;
            float distB = (b - currentPosition).sqrMagnitude;
            return distA.CompareTo(distB);
        });

        return result;
    }

   
    // Завершение и прерывание
   
    /* Прерывание внешней системой: остановить корутину и движение,
       патруль НЕ запускать, звук не трогать. */
    private void AbortReturn()
    {
        if (!_isReturning)
        {
            return;
        }

        StopRoutineAndFlags();
        Log("Возвращение прервано.");
    }

    /* Прерывание при отключении компонента. */
    private void AbortOnDisable()
    {
        if (!_isReturning)
        {
            return;
        }

        StopRoutineAndFlags();
        Log("Возвращение остановлено при отключении компонента.");
    }

    private void StopRoutineAndFlags()
    {
        _isReturning = false;

        if (_returnCoroutine != null)
        {
            StopCoroutine(_returnCoroutine);
            _returnCoroutine = null;
        }

        if (_movement != null && _movement.IsInitialized)
        {
            _movement.StopMovement();
        }
    }

    /* Успешное завершение: точка достигнута, переходим в Patrol
       и запускаем ZombiePatrol.StartPatrol(). */
    private void FinishReturn()
    {
        _isReturning = false;

        if (_returnCoroutine != null)
        {
            StopCoroutine(_returnCoroutine);
            _returnCoroutine = null;
        }

        _movement.StopMovement();

        _stateMachine.ChangeState(ZombieState.Patrol);
        _patrol.StartPatrol();
        Log("Возвращение завершено, переход в Patrol.");
    }

    /* Неудачное возвращение: ни одна точка не подошла или все попытки
       провалились. Останавливаем движение, НЕ переводим в Patrol,
       НЕ запускаем патруль. Состояние остаётся ReturnToTerritory —
       внешняя система решит, что делать дальше. */
    private void FinishWithoutPatrol()
    {
        _isReturning = false;

        if (_returnCoroutine != null)
        {
            StopCoroutine(_returnCoroutine);
            _returnCoroutine = null;
        }

        _movement.StopMovement();
        LogWarning("Возвращение завершилось без достижения точки территории.");
    }

   
    // Корутина возвращения
    
    private IEnumerator ReturnRoutine(List<Vector3> targets)
    {
        /* Начальный yield — чтобы StartCoroutine успел вернуть ссылку. */
        yield return null;

        for (int i = 0; i < targets.Count; i++)
        {
            if (!_isReturning)
            {
                yield break;
            }

            Vector3 target = targets[i];

            if (!_movement.MoveTo(target))
            {
                LogWarning($"MoveTo({target}) вернул false — пробуем следующую точку.");
                continue;
            }

            float travelElapsed = 0f;
            bool reached = false;

            while (_isReturning)
            {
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

            if (!_isReturning)
            {
                yield break;
            }

            if (reached)
            {
                FinishReturn();
                yield break;
            }

            _movement.StopMovement();
            LogWarning($"Точка {target} не достигнута за {_maxTravelTime} с — пробуем следующую.");
        }

        /* Все точки перебраны, ни одна не достигнута. */
        FinishWithoutPatrol();
    }

    
    // Логирование
    
    private void Log(string message)
    {
        if (_logReturn)
        {
            Debug.Log($"[ZombieReturnToTerritory:{name}] {message}", this);
        }
    }

    private void LogWarning(string message)
    {
        if (_logReturn)
        {
            Debug.LogWarning($"[ZombieReturnToTerritory:{name}] {message}", this);
        }
    }

    private void LogError(string message)
    {
        Debug.LogError($"[ZombieReturnToTerritory:{name}] {message}", this);
    }
}