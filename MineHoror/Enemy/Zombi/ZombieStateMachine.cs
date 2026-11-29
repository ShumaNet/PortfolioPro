using System;
using UnityEngine;

/* Перечисление состояний AI зомби.
   Используется ZombieStateMachine для хранения текущего состояния
   и передачи информации подписчикам через событие OnStateChanged. */
public enum ZombieState
{
    Idle,
    Patrol,
    Investigate,
    Detection,
    Chase,
    Search,
    ReturnToTerritory,
    Attack,
    InspectCorpse,
    Dead
}

/* Компонент, отвечающий ТОЛЬКО за хранение и изменение текущего состояния зомби.
   Не содержит логики зрения, слуха, движения, патрулирования, атак или смерти.
   Решения о переходах принимают другие компоненты AI через ChangeState(). */

[DisallowMultipleComponent]
public class ZombieStateMachine : MonoBehaviour
{
    [Header("Отладка")]
    [Tooltip("Показывать сообщения о смене состояния в консоли.")]
    [SerializeField] private bool _logStateChanges = true;

    /* Событие смены состояния. Передаёт старое и новое состояния.
       Вызывается ТОЛЬКО после фактического изменения состояния. */
    public event Action<ZombieState, ZombieState> OnStateChanged;

    private ZombieState _currentState;
    private bool _isInitialized;

    /* Текущее состояние зомби. До инициализации возвращает Idle. */
    public ZombieState CurrentState => _currentState;

    /* True, если Initialize() уже выполнена. */
    public bool IsInitialized => _isInitialized;

    
    // ЖИЗНЕННЫЙ ЦИКЛ
    
    private void Awake()
    {
        // Начальное значение до инициализации. Initialize() зафиксирует Idle
        // и выставит _isInitialized = true.
        _currentState = ZombieState.Idle;
    }

   
    // ИНИЦИАЛИЗАЦИЯ
  
    /* Устанавливает начальное состояние Idle и помечает компонент инициализированным.
       Повторная инициализация не сбрасывает текущее состояние работающей системы. */
    public void Initialize()
    {
        if (_isInitialized)
        {
            LogWarning("Повторная инициализация проигнорирована: компонент уже инициализирован.");
            return;
        }

        _isInitialized = true;
        _currentState = ZombieState.Idle;

        Log($"Инициализирован. Начальное состояние: {_currentState}.");
    }

    
    // СМЕНА СОСТОЯНИЯ
    
    /* Меняет текущее состояние.
       Если запрашивается уже активное состояние — ничего не делает и не вызывает событие.
       После перехода в Dead любые дальнейшие переходы игнорируются.
       Событие OnStateChanged вызывается только после фактического изменения. */
    public void ChangeState(ZombieState newState)
    {
        if (!_isInitialized)
        {
            LogError($"ChangeState({newState}) невозможен: компонент не инициализирован.");
            return;
        }

        if (_currentState == ZombieState.Dead)
        {
            LogWarning($"ChangeState({newState}) проигнорирован: зомби мёртв, переходы запрещены.");
            return;
        }

        if (_currentState == newState)
        {
            // Уже в этом состоянии — не меняем и не шлём событие повторно.
            return;
        }

        ZombieState previousState = _currentState;
        _currentState = newState;

        Log($"Состояние: {previousState} → {newState}.");

        OnStateChanged?.Invoke(previousState, newState);
    }

    /* Проверяет, находится ли зомби в указанном состоянии. */
    public bool IsInState(ZombieState state)
    {
        return _currentState == state;
    }

    
    // ЛОГИРОВАНИЕ
    
    private void Log(string message)
    {
        if (_logStateChanges)
        {
            Debug.Log($"[ZombieStateMachine:{name}] {message}", this);
        }
    }

    private void LogWarning(string message)
    {
        if (_logStateChanges)
        {
            Debug.LogWarning($"[ZombieStateMachine:{name}] {message}", this);
        }
    }

    private void LogError(string message)
    {
        Debug.LogError($"[ZombieStateMachine:{name}] {message}", this);
    }
}