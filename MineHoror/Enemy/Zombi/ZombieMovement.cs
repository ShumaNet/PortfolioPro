using UnityEngine;
using UnityEngine.AI;

/* Компонент передвижения зомби на основе NavMeshAgent.
   Отвечает ТОЛЬКО за движение: получение характеристик из конфигурации,
   перемещение к точке, остановку, переключение скорости и проверку
   достижения цели.

   Не содержит логики патрулирования, преследования, поиска или боя.
   Инициализация выполняется явно через Initialize() после того,
   как Zombie.Initialize(config) уже выполнена. */
[RequireComponent(typeof(NavMeshAgent))]
[DisallowMultipleComponent]
public class ZombieMovement : MonoBehaviour
{
    [Header("Отладка")]
    [Tooltip("Показывать сообщения об инициализации и ошибках в консоли.")]
    [SerializeField] private bool _logInitialization = true;

    private NavMeshAgent _agent;
    private Zombie _zombie;
    private bool _isInitialized;
    private float _walkSpeed;
    private float _runSpeed;

    /* True, если Initialize успешно выполнена и агент настроен. */
    public bool IsInitialized => _isInitialized;

    /* True, если агент завершил расчёт пути, имеет полный путь
       (NavMeshPathStatus.PathComplete) и достиг точки назначения.
       Возвращает false, если компонент не инициализирован, агент вне NavMesh,
       путь ещё рассчитывается, пути нет, путь частичный или недействительный. */
    public bool HasReachedDestination
    {
        get
        {
            if (!_isInitialized)
            {
                return false;
            }

            if (!_agent.isOnNavMesh)
            {
                return false;
            }

            if (_agent.pathPending)
            {
                return false;
            }

            if (!_agent.hasPath)
            {
                return false;
            }

            if (_agent.pathStatus != NavMeshPathStatus.PathComplete)
            {
                return false;
            }

            return _agent.remainingDistance <= _agent.stoppingDistance;
        }
    }

    
    // ЖИЗНЕННЫЙ ЦИКЛ
   
    /* Awake НЕ обращается к Zombie.Config: при Instantiate конфигурация
       может быть назначена позже через Zombie.Initialize(config). */
    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _zombie = GetComponent<Zombie>();

        if (_zombie == null)
        {
            LogError("На объекте отсутствует компонент Zombie. Передвижение невозможно.");
        }
    }

    
    // ИНИЦИАЛИЗАЦИЯ
   
    /* Настраивает NavMeshAgent на основе конфигурации Zombie.
       Должна вызываться ПОСЛЕ Zombie.Initialize(config).
       Повторный вызов игнорируется. */
    public void Initialize()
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

        if (!_zombie.IsInitialized)
        {
            LogError("Инициализация невозможна: Zombie.Initialize(config) ещё не выполнена.");
            return;
        }

        if (_agent == null)
        {
            LogError("Инициализация невозможна: отсутствует NavMeshAgent.");
            return;
        }

        ZombieConfig config = _zombie.Config;

        _walkSpeed = config.WalkSpeed;
        _runSpeed = config.RunSpeed;

        _agent.speed = _walkSpeed;
        _agent.acceleration = config.Acceleration;
        _agent.angularSpeed = config.AngularSpeed;

        // Агент ждёт первой команды движения
        _agent.isStopped = true;

        _isInitialized = true;

        Log($"Инициализирован. WalkSpeed={_walkSpeed}, RunSpeed={_runSpeed}.");
    }

    
    // УПРАВЛЕНИЕ ДВИЖЕНИЕМ
    
    /* Задаёт точку назначения и запускает движение.
       Возвращает false, если движение невозможно запустить. */
    public bool MoveTo(Vector3 destination)
    {
        if (!_isInitialized)
        {
            LogError("MoveTo невозможен: компонент не инициализирован.");
            return false;
        }

        if (!_agent.isOnNavMesh)
        {
            LogError($"MoveTo невозможен: агент не находится на NavMesh (позиция {transform.position}).");
            return false;
        }

        if (!_agent.SetDestination(destination))
        {
            LogWarning($"MoveTo не удалось задать точку назначения {destination}.");
            return false;
        }

        _agent.isStopped = false;
        return true;
    }

    // Останавливает агента. Движение можно возобновить через MoveTo.
    public void StopMovement()
    {
        if (!_isInitialized)
        {
            LogError("StopMovement невозможен: компонент не инициализирован.");
            return;
        }

        if (!_agent.isOnNavMesh)
        {
            return;
        }

        _agent.isStopped = true;
    }

    // Переключает скорость агента между WalkSpeed и RunSpeed. 
    public void SetRunning(bool isRunning)
    {
        if (!_isInitialized)
        {
            LogError("SetRunning невозможен: компонент не инициализирован.");
            return;
        }

        _agent.speed = isRunning ? _runSpeed : _walkSpeed;
    }

    
    // ЛОГИРОВАНИЕ
    private void Log(string message)
    {
        if (_logInitialization)
        {
            Debug.Log($"[ZombieMovement:{name}] {message}", this);
        }
    }

    private void LogWarning(string message)
    {
        if (_logInitialization)
        {
            Debug.LogWarning($"[ZombieMovement:{name}] {message}", this);
        }
    }

    private void LogError(string message)
    {
        Debug.LogError($"[ZombieMovement:{name}] {message}", this);
    }
}