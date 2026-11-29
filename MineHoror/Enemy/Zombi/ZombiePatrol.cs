using System.Collections;
using UnityEngine;

/* Компонент патрулирования зомби.
   Отвечает ТОЛЬКО за циклическое перемещение по заранее заданным точкам
   с ожиданием между перемещениями. Не ищет точки самостоятельно,
   не обнаруживает игрока и не принимает решений о смене поведения.

   Точки патрулирования передаются извне через Initialize(Transform[]).
   Инициализация выполняется ПОСЛЕ Zombie.Initialize(config)
   и ZombieMovement.Initialize(). */
[DisallowMultipleComponent]
public class ZombiePatrol : MonoBehaviour
{
    [Header("Отладка")]
    [Tooltip("Показывать сообщения о патрулировании в консоли.")]
    [SerializeField] private bool _logPatrol = true;

    [Header("Повторные попытки движения")]
    [Tooltip("Сколько раз пытаться отправить зомби к точке, если MoveTo вернул false.")]
    [SerializeField][Min(1)] private int _maxMoveAttempts = 3;

    [Tooltip("Пауза между повторными попытками MoveTo (секунды).")]
    [SerializeField][Min(0f)] private float _moveRetryDelay = 0.5f;

    [Header("Ограничение времени движения")]
    [Tooltip("Максимальное время движения к одной точке (секунды). " +
             "Если зомби не достиг точки за это время, патрулирование останавливается.")]
    [SerializeField][Min(1f)] private float _maxTravelTime = 60f;

    private Zombie _zombie;
    private ZombieMovement _movement;
    private Transform[] _patrolPoints;
    private float _patrolWaitTime;
    private bool _isInitialized;
    private bool _isPatrolling;
    private int _currentPointIndex = -1;
    private Coroutine _patrolCoroutine;

    /* True, если Initialize успешно выполнена и компонент готов к патрулированию. */
    public bool IsInitialized => _isInitialized;

    /* True, если патрулирование запущено и корутина активна. */
    public bool IsPatrolling => _isPatrolling;

    /* Количество точек патрулирования. Возвращает 0, если точки ещё не переданы. */
    public int PatrolPointCount => _patrolPoints != null
        ? _patrolPoints.Length
        : 0;

    
    // ЖИЗНЕННЫЙ ЦИКЛ
   
    /* Awake НЕ обращается к Zombie.Config: конфигурация может быть
       назначена позже через Zombie.Initialize(config). */
    private void Awake()
    {
        _zombie = GetComponent<Zombie>();
        _movement = GetComponent<ZombieMovement>();

        if (_zombie == null)
        {
            LogError("На объекте отсутствует компонент Zombie. Патрулирование невозможно.");
        }

        if (_movement == null)
        {
            LogError("На объекте отсутствует компонент ZombieMovement. Патрулирование невозможно.");
        }
    }

    private void OnDisable()
    {
        // При выключении объекта корутина автоматически останавливается Unity,
        // но нужно синхронизировать флаг и остановить движение.
        if (_isPatrolling)
        {
            StopPatrol();
        }
    }

    
    // ИНИЦИАЛИЗАЦИЯ
    
    /* Настраивает патрулирование на основе переданных точек.
       Должна вызываться ПОСЛЕ Zombie.Initialize(config) и
       ZombieMovement.Initialize(). Повторный вызов игнорируется. */
    public void Initialize(Transform[] patrolPoints)
    {
        if (_isInitialized)
        {
            LogWarning("Повторная инициализация проигнорирована: компонент уже инициализирован.");
            return;
        }

        if (_zombie == null)
        {
            LogError("Инициализация невозможна: отсутствует компонент Zombie.");
            return;
        }

        if (_movement == null)
        {
            LogError("Инициализация невозможна: отсутствует компонент ZombieMovement.");
            return;
        }

        if (!_zombie.IsInitialized)
        {
            LogError("Инициализация невозможна: Zombie.Initialize(config) ещё не выполнена.");
            return;
        }

        if (!_movement.IsInitialized)
        {
            LogError("Инициализация невозможна: ZombieMovement.Initialize() ещё не выполнена.");
            return;
        }

        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            LogError("Инициализация невозможна: массив точек патрулирования пуст или null.");
            return;
        }

        if (!TryCollectValidPoints(patrolPoints, out Transform[] validPoints))
        {
            LogError("Инициализация невозможна: все переданные точки null.");
            return;
        }

        _patrolPoints = validPoints;
        _patrolWaitTime = _zombie.Config.PatrolWaitTime;
        _isInitialized = true;

        Log($"Инициализирован. Точек: {_patrolPoints.Length}, PatrolWaitTime={_patrolWaitTime}, MaxTravelTime={_maxTravelTime}.");
    }

    /* Фильтрует null-элементы. Возвращает false, если валидных точек нет. */
    private bool TryCollectValidPoints(Transform[] source, out Transform[] validPoints)
    {
        int validCount = 0;
        for (int i = 0; i < source.Length; i++)
        {
            if (source[i] != null)
            {
                validCount++;
            }
        }

        if (validCount == 0)
        {
            validPoints = null;
            return false;
        }

        validPoints = new Transform[validCount];
        int writeIndex = 0;
        for (int i = 0; i < source.Length; i++)
        {
            if (source[i] != null)
            {
                validPoints[writeIndex] = source[i];
                writeIndex++;
            }
        }

        return true;
    }

    
    // ДОСТУП К ТОЧКАМ ПАТРУЛИРОВАНИЯ
    
    /* Возвращает точку патрулирования по индексу.
       Проверяет инициализацию и границы массива. При ошибке возвращает null. */
    public Transform GetPatrolPoint(int index)
    {
        if (!_isInitialized)
        {
            LogError("Невозможно получить точку: компонент не инициализирован.");
            return null;
        }

        if (index < 0 || index >= _patrolPoints.Length)
        {
            LogError($"Индекс точки вне диапазона: {index}.");
            return null;
        }

        return _patrolPoints[index];
    }

    
    // УПРАВЛЕНИЕ ПАТРУЛИРОВАНИЕМ
    
    /* Запускает цикл патрулирования. Повторный вызов игнорируется. */
    public void StartPatrol()
    {
        if (!_isInitialized)
        {
            LogError("StartPatrol невозможен: компонент не инициализирован.");
            return;
        }

        if (_isPatrolling)
        {
            LogWarning("Патрулирование уже запущено.");
            return;
        }

        _isPatrolling = true;
        _patrolCoroutine = StartCoroutine(PatrolRoutine());
        Log("Патрулирование запущено.");
    }

    /* Останавливает патрулирование и движение. */
    public void StopPatrol()
    {
        if (!_isPatrolling)
        {
            return;
        }

        _isPatrolling = false;

        if (_patrolCoroutine != null)
        {
            StopCoroutine(_patrolCoroutine);
            _patrolCoroutine = null;
        }

        _movement.StopMovement();
        Log("Патрулирование остановлено.");
    }

    
    // ЦИКЛ ПАТРУЛИРОВАНИЯ
    
    private IEnumerator PatrolRoutine()
    {
        /* Гарантируем, что корутина отдаст управление Unity до выполнения
           основной логики. Это нужно, чтобы StartCoroutine успел вернуть
           ссылку и присвоить её _patrolCoroutine, прежде чем корутина
           сможет завершиться и вызвать FinishPatrolRoutine (которая
           очистит _patrolCoroutine). */
        yield return null;

        while (_isPatrolling)
        {
            Transform target = SelectNextPoint();
            if (target == null)
            {
                LogError("Нет доступной точки патрулирования. Цикл прерван.");
                FinishPatrolRoutine();
                yield break;
            }

            // === ЗАЩИТА ОТ УНИЧТОЖЕННОЙ ТОЧКИ ПЕРЕД ДВИЖЕНИЕМ ===
            // Transform может быть уничтожен между выбором и использованием.
            // Сравнение с null в Unity учитывает уничтоженные объекты.
            if (target == null)
            {
                LogWarning("Выбранная точка патрулирования уничтожена. Цикл прерван.");
                FinishPatrolRoutine();
                yield break;
            }

            string targetName = target.name;
            Vector3 targetPosition = target.position;

            bool moved = false;
            for (int attempt = 0; attempt < _maxMoveAttempts; attempt++)
            {
                if (!_isPatrolling)
                {
                    FinishPatrolRoutine();
                    yield break;
                }

                // Точка могла быть уничтожена во время повторных попыток
                if (target == null)
                {
                    LogWarning($"Точка '{targetName}' уничтожена во время попыток движения. Цикл прерван.");
                    FinishPatrolRoutine();
                    yield break;
                }

                if (_movement.MoveTo(targetPosition))
                {
                    moved = true;
                    break;
                }

                yield return new WaitForSeconds(_moveRetryDelay);
            }

            if (!moved)
            {
                LogWarning($"Не удалось отправить зомби к точке '{targetName}' после {_maxMoveAttempts} попыток. Цикл прерван.");
                FinishPatrolRoutine();
                yield break;
            }

            // === ОЖИДАНИЕ ДОСТИЖЕНИЯ С ОГРАНИЧЕНИЕМ ПО ВРЕМЕНИ ===
            float travelElapsed = 0f;
            bool reached = false;

            while (_isPatrolling)
            {
                // === ЗАЩИТА ОТ УНИЧТОЖЕННОЙ ТОЧКИ ВО ВРЕМЯ ДВИЖЕНИЯ ===
                // Если Transform уничтожен, позиция больше не валидна,
                // и продолжать движение к ней нельзя.
                if (target == null)
                {
                    _movement.StopMovement();
                    LogWarning($"Точка '{targetName}' уничтожена во время движения. Патрулирование остановлено.");
                    FinishPatrolRoutine();
                    yield break;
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

            if (!_isPatrolling)
            {
                FinishPatrolRoutine();
                yield break;
            }

            if (!reached)
            {
                // Превышено максимальное время движения
                _movement.StopMovement();
                LogWarning($"Превышено максимальное время движения ({_maxTravelTime} с) к точке '{targetName}'. Патрулирование остановлено.");
                FinishPatrolRoutine();
                yield break;
            }

            _movement.StopMovement();

            // === ОЖИДАНИЕ В ТОЧКЕ ===
            // Если PatrolWaitTime <= 0, всё равно ждём хотя бы один кадр,
            // чтобы не допустить бесконечного цикла без yield.
            if (_patrolWaitTime > 0f)
            {
                yield return new WaitForSeconds(_patrolWaitTime);
            }
            else
            {
                yield return null;
            }
        }

        // Естественное завершение цикла (например, если _isPatrolling стал false
        // между итерациями без выхода через yield break)
        FinishPatrolRoutine();
    }

    /* Централизованно завершает патрулирование из корутины:
       сбрасывает флаг, очищает ссылку на корутину.
       НЕ вызывает StopCoroutine, так как корутина уже завершается сама. */
    private void FinishPatrolRoutine()
    {
        _isPatrolling = false;
        _patrolCoroutine = null;
        Log("Патрулирование завершено.");
    }

   
    // ВЫБОР ТОЧКИ
   
    /* Возвращает следующую точку, избегая повторного выбора текущей,
       если доступно более одной точки. */
    private Transform SelectNextPoint()
    {
        if (_patrolPoints == null || _patrolPoints.Length == 0)
        {
            return null;
        }

        if (_patrolPoints.Length == 1)
        {
            _currentPointIndex = 0;
            return _patrolPoints[0];
        }

        int nextIndex = _currentPointIndex;
        int safety = 0;

        // Ищем индекс, отличный от текущего
        while (nextIndex == _currentPointIndex && safety < _patrolPoints.Length)
        {
            nextIndex = (nextIndex + 1) % _patrolPoints.Length;
            safety++;
        }

        _currentPointIndex = nextIndex;
        return _patrolPoints[nextIndex];
    }

    
    // ЛОГИРОВАНИЕ
    
    private void Log(string message)
    {
        if (_logPatrol)
        {
            Debug.Log($"[ZombiePatrol:{name}] {message}", this);
        }
    }

    private void LogWarning(string message)
    {
        if (_logPatrol)
        {
            Debug.LogWarning($"[ZombiePatrol:{name}] {message}", this);
        }
    }

    private void LogError(string message)
    {
        Debug.LogError($"[ZombiePatrol:{name}] {message}", this);
    }
}