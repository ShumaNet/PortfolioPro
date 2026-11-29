using UnityEngine;

/*
 Основной компонент зомби.
 Связывает конфигурацию архетипа с будущими AI-подсистемами.
 Не содержит логики AI, навигации, анимаций или боя.

 Инициализация выполняется ЯВНО через <see cref="Initialize"/>.
 Компонент не полагается на Awake() или Start() для получения конфигурации,
 потому что при Instantiate конфигурация может быть передана позже. И нам это еботня не нужна  */

public class Zombie : MonoBehaviour
{
    [Header("Отладка")]
    [Tooltip("Показывать сообщения об инициализации и ошибках в консоли.")]
    [SerializeField] private bool _logInitialization = true;

    private ZombieConfig _config;
    private bool _isInitialized;

    
    /// Конфигурация архетипа. Доступна только после успешной инициализации.
    /// При обращении до инициализации выбрасывает InvalidOperationException.
    public ZombieConfig Config
    {
        get
        {
            if (!_isInitialized)
            {
                throw new System.InvalidOperationException(
                    $"[Zombie] Попытка обратиться к Config до инициализации на объекте '{name}'. " +
                    "Вызовите Initialize(ZombieConfig) перед использованием конфигурации.");
            }

            return _config;
        }
    }

    
    /// True, если Initialize успешно выполнена и конфигурация назначена.
    public bool IsInitialized => _isInitialized;

    
    /* Инициализирует зомби переданной конфигурацией.
     Безопасно вызывать повторно — повторная инициализация игнорируется.
     <param name="config">Конфигурация архетипа. Не может быть null.</param> */
    public void Initialize(ZombieConfig config)
    {
        if (_isInitialized)
        {
            LogWarning("Повторная инициализация проигнорирована: компонент уже инициализирован.");
            return;
        }

        if (config == null)
        {
            LogError("Инициализация невозможна: передан null вместо ZombieConfig.");
            return;
        }

        _config = config;
        _isInitialized = true;

        Log($"Инициализирован с архетипом '{_config.Archetype}'.");
    }

    
    // ЛОГИРОВАНИЕ
    private void Log(string message)
    {
        if (_logInitialization)
        {
            Debug.Log($"[Zombie:{name}] {message}", this);
        }
    }

    private void LogWarning(string message)
    {
        if (_logInitialization)
        {
            Debug.LogWarning($"[Zombie:{name}] {message}", this);
        }
    }

    private void LogError(string message)
    {
        Debug.LogError($"[Zombie:{name}] {message}", this);
    }
}