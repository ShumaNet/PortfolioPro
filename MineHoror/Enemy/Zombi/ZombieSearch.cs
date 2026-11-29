using System.Collections;
using UnityEngine;

/* Компонент поиска потерянного игрока.
   Реагирует на ZombieVision.OnPlayerLost, ведёт зомби к последней известной
   позиции через ZombieMovement, осматривает область SearchDuration секунд
   и переводит в ReturnToTerritory. Не реализует возврат на территорию,
   не запускает патруль, не управляет звуком, не создаёт новых состояний. */
[DisallowMultipleComponent]
public class ZombieSearch : MonoBehaviour
{
    [Header("Ограничение времени движения")]
    [Tooltip("Максимальное время движения к последней известной позиции (секунды). " +
             "Если зомби не дошёл за это время, поиск завершается.")]
    [SerializeField][Min(1f)] private float _maxTravelTime = 30f;

    [Header("Отладка")]
    [Tooltip("Показывать сообщения о поиске в консоли.")]
    [SerializeField] private bool _logSearch = true;

    private Zombie _zombie;
    private ZombieMovement _movement;
    private ZombieVision _vision;
    private ZombieStateMachine _stateMachine;

    private bool _isInitialized;
    private bool _isSubscribed;
    private bool _isSearching;
    private bool _pendingStartAfterAttack;
    private bool _pendingStartAfterDetection;
    private Coroutine _searchCoroutine;
    private Vector3 _searchPosition;

    /* True, если поиск активен. */
    public bool IsSearching => _isSearching;

    /* True, если Initialize выполнена. */
    public bool IsInitialized => _isInitialized;


    // Жизненный цикл
    private void Awake()
    {
        _zombie = GetComponent<Zombie>();
        _movement = GetComponent<ZombieMovement>();
        _vision = GetComponent<ZombieVision>();
        _stateMachine = GetComponent<ZombieStateMachine>();

        if (_zombie == null) LogError("Отсутствует Zombie.");
        if (_movement == null) LogError("Отсутствует ZombieMovement.");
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

        if (_vision != null)
        {
            _vision.OnPlayerLost += HandlePlayerLost;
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
            _vision.OnPlayerLost -= HandlePlayerLost;
            _vision.OnPlayerDetected -= HandlePlayerDetected;
        }

        if (_stateMachine != null)
        {
            _stateMachine.OnStateChanged -= HandleStateChanged;
        }

        _isSubscribed = false;
    }

    
    // Обработка событий
    
    private void HandlePlayerLost()
    {
        if (!_isInitialized)
        {
            return;
        }

        if (_stateMachine.IsInState(ZombieState.Attack))
        {
            _pendingStartAfterAttack = true;
            Log("Игрок потерян во время атаки. Поиск отложен.");
            return;
        }

        /* Потеря игрока во время Detection: не начинаем поиск сразу.
           Дождёмся выхода из Detection через HandleStateChanged. */
        if (_stateMachine.IsInState(ZombieState.Detection))
        {
            _pendingStartAfterDetection = true;
            Log("Потеря игрока во время Detection — поиск отложен.");
            return;
        }

        TryStartSearch();
    }

    private void HandlePlayerDetected(Vector3 lastKnownPosition)
    {
        _pendingStartAfterAttack = false;
        /* Игрок снова обнаружен — поиск больше не актуален. */
        _pendingStartAfterDetection = false;

        if (_isSearching)
        {
            AbortSearch();
        }
    }

    private void HandleStateChanged(ZombieState previous, ZombieState current)
    {
        if (_pendingStartAfterAttack && previous == ZombieState.Attack)
        {
            _pendingStartAfterAttack = false;

            if (_vision.IsPlayerVisible)
            {
                return;
            }

            if (CanStartSearch())
            {
                TryStartSearch();
            }

            return;
        }
    }

    
    // Запуск и завершение поиска
    
    private bool CanStartSearch()
    {
        if (_stateMachine == null)
        {
            return false;
        }

        if (_stateMachine.IsInState(ZombieState.Investigate) ||
            _stateMachine.IsInState(ZombieState.Attack) ||
            _stateMachine.IsInState(ZombieState.Dead))
        {
            return false;
        }

        if (_vision == null || !_vision.HasLastKnownPosition)
        {
            return false;
        }

        return true;
    }

    private void TryStartSearch()
    {
        if (_isSearching)
        {
            return;
        }

        if (!CanStartSearch())
        {
            Log("Поиск не начат: нет валидной позиции или запрещённое состояние.");
            return;
        }

        _searchPosition = _vision.LastKnownPosition;
        _isSearching = true;

        _stateMachine.ChangeState(ZombieState.Search);

        _searchCoroutine = StartCoroutine(SearchRoutine());
        Log($"Начат поиск в позиции {_searchPosition}.");
    }

    /* Внешнее прерывание: остановить корутину и движение, не трогая звук
       и не запуская патруль. */
    private void AbortSearch()
    {
        if (!_isSearching)
        {
            return;
        }

        StopRoutineAndFlags();
        Log("Поиск прерван.");
    }

    /* Прерывание при отключении компонента. */
    private void AbortOnDisable()
    {
        _pendingStartAfterDetection = false;

        if (!_isSearching)
        {
            return;
        }

        StopRoutineAndFlags();
        Log("Поиск остановлен при отключении компонента.");
    }

    /* Общая очистка корутины и флагов без побочных эффектов. */
    private void StopRoutineAndFlags()
    {
        _isSearching = false;

        if (_searchCoroutine != null)
        {
            StopCoroutine(_searchCoroutine);
            _searchCoroutine = null;
        }

        if (_movement != null && _movement.IsInitialized)
        {
            _movement.StopMovement();
        }
    }

    /* Естественное завершение поиска: остановить движение, перевести
       в ReturnToTerritory. Патруль не запускаем. */
    private void FinishSearch()
    {
        _isSearching = false;

        if (_searchCoroutine != null)
        {
            StopCoroutine(_searchCoroutine);
            _searchCoroutine = null;
        }

        _movement.StopMovement();
        _stateMachine.ChangeState(ZombieState.ReturnToTerritory);
        Log("Поиск завершён, переход в ReturnToTerritory.");
    }

    
    // Корутина поиска
    
    private IEnumerator SearchRoutine()
    {
        /* Начальный yield — чтобы StartCoroutine успел вернуть ссылку. */
        yield return null;

        /* Фаза 1: движение к последней известной позиции. */
        bool moved = _movement.MoveTo(_searchPosition);

        if (!moved)
        {
            LogWarning($"Не удалось начать движение к {_searchPosition}. Поиск завершён.");
            FinishSearch();
            yield break;
        }

        float travelElapsed = 0f;
        bool reached = false;

        while (_isSearching)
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

        if (!_isSearching)
        {
            yield break;
        }

        if (!reached)
        {
            LogWarning($"Превышено время движения ({_maxTravelTime} с) к {_searchPosition}. Поиск завершён.");
            FinishSearch();
            yield break;
        }

        _movement.StopMovement();

        /* Фаза 2: осмотр области вокруг последней известной позиции.
           Продолжительность — SearchDuration из конфигурации.
           Никаких случайных перемещений — только ожидание на месте. */
        float lookElapsed = 0f;
        float searchDuration = _zombie.Config.SearchDuration;

        while (_isSearching && lookElapsed < searchDuration)
        {
            lookElapsed += Time.deltaTime;
            yield return null;
        }

        if (!_isSearching)
        {
            yield break;
        }

        FinishSearch();
    }

   
    // Логирование
    
    private void Log(string message)
    {
        if (_logSearch)
        {
            Debug.Log($"[ZombieSearch:{name}] {message}", this);
        }
    }

    private void LogWarning(string message)
    {
        if (_logSearch)
        {
            Debug.LogWarning($"[ZombieSearch:{name}] {message}", this);
        }
    }

    private void LogError(string message)
    {
        Debug.LogError($"[ZombieSearch:{name}] {message}", this);
    }
}