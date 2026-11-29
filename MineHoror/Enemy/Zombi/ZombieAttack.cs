using System;
using System.Collections;
using UnityEngine;

/* Компонент атаки зомби.
   Реагирует на переход ZombieStateMachine в ZombieState.Attack, проигрывает
   анимацию удара с настраиваемой скоростью, наносит ОДИН удар через
   Animation Event. Кулдаун отсчитывается от начала атаки; запрос на атаку
   во время кулдауна сохраняется и запускается только если зомби всё ещё
   в состоянии Attack, не мёртв и предыдущая атака завершена.
   Animator ОБЯЗАТЕЛЕН — без него Initialize завершается ошибкой.
   Начатая атака НЕ прерывается обычной сменой состояния — только смертью
   или внешним вызовом InterruptOnDamage при CanInterruptAttackOnDamage == true. */
[DisallowMultipleComponent]
public class ZombieAttack : MonoBehaviour
{
    [Header("Точка удара")]
    [Tooltip("Смещение центра зоны удара относительно позиции зомби по направлению вперёд (метры).")]
    [SerializeField][Min(0f)] private float _strikeForwardOffset = 0.8f;

    [Header("Слои")]
    [Tooltip("Слой игрока. Удар проверяет только объекты на этом слое.")]
    [SerializeField] private LayerMask _playerMask;

    [Tooltip("Слои стен и крупных препятствий, блокирующих удар. " +
             "Мелкий декор сюда НЕ включается.")]
    [SerializeField] private LayerMask _obstacleMask;

    [Header("Анимация")]
    [Tooltip("Имя триггера атаки в Animator. Должно совпадать с параметром в контроллере.")]
    [SerializeField] private string _attackTriggerName = "Attack";

    [Tooltip("Полное имя состояния анимации атаки, например 'Base Layer.Attack'. " +
             "Используется через fullPathHash. Если не задано — атака не запускается.")]
    [SerializeField] private string _attackStateName = "Base Layer.Attack";

    [Tooltip("Максимальное время ожидания запуска состояния атаки после SetTrigger (секунды). " +
             "Если Animator не вошёл в состояние атаки за это время, атака завершается промахом.")]
    [SerializeField][Min(0.1f)] private float _animationStartTimeout = 1f;

    [Header("Отладка")]
    [Tooltip("Показывать сообщения об атаке в консоли.")]
    [SerializeField] private bool _logAttack = true;

    public event Action<float> OnAttackHit;
    public event Action OnAttackMissed;

    private Zombie _zombie;
    private ZombieMovement _movement;
    private ZombieStateMachine _stateMachine;
    private Animator _animator;

    private bool _isInitialized;
    private bool _isSubscribed;
    private bool _isAttacking;
    public bool IsAttackPending => _attackPending || _pendingAttackCoroutine != null;
    private bool _hasDealtDamageThisAttack;
    private bool _attackPending;
    private float _nextAttackTime;
    private float _originalAnimatorSpeed = 1f;
    private Coroutine _attackCoroutine;
    private Coroutine _pendingAttackCoroutine;
    private Transform _playerTransform;
    private int _attackStateHash;
    private int _attackTriggerHash;

    public bool IsAttacking => _isAttacking;
    public bool IsInitialized => _isInitialized;

    // ------------------------------------------------------------------------
    // Жизненный цикл
    // ------------------------------------------------------------------------
    private void Awake()
    {
        _zombie = GetComponent<Zombie>();
        _movement = GetComponent<ZombieMovement>();
        _stateMachine = GetComponent<ZombieStateMachine>();
        _animator = GetComponentInChildren<Animator>();

        if (_zombie == null) LogError("Отсутствует Zombie.");
        if (_movement == null) LogError("Отсутствует ZombieMovement.");
        if (_stateMachine == null) LogError("Отсутствует ZombieStateMachine.");

        _attackStateHash = string.IsNullOrEmpty(_attackStateName)
            ? 0
            : Animator.StringToHash(_attackStateName);

        _attackTriggerHash = string.IsNullOrEmpty(_attackTriggerName)
            ? 0
            : Animator.StringToHash(_attackTriggerName);
    }

    private void OnEnable()
    {
        TrySubscribe();
    }

    private void OnDisable()
    {
        CancelPendingAttack();
        AbortAttack();
        Unsubscribe();
    }

    // ------------------------------------------------------------------------
    // Инициализация
    // ------------------------------------------------------------------------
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

        /* Animator обязателен. Без него атака не может проиграть анимацию
           и не получит Animation Event для нанесения урона. */
        if (_animator == null)
        {
            LogError("Инициализация невозможна: отсутствует Animator. Компонент атаки требует Animator.");
            return;
        }

        if (!ValidateTriggerParameter())
        {
            LogError("Инициализация невозможна: параметр-триггер атаки отсутствует или имеет неверный тип.");
            return;
        }

        if (_attackStateHash == 0)
        {
            LogError("Инициализация невозможна: имя состояния атаки не задано.");
            return;
        }

        _playerTransform = playerTransform;
        _isInitialized = true;
        TrySubscribe();

        if (isActiveAndEnabled && _stateMachine.IsInState(ZombieState.Attack) && !_isAttacking)
        {
            Log("Зомби уже в Attack при инициализации — запускаем атаку.");
            RequestAttack();
        }

        Log("Инициализирован.");
    }

    // ------------------------------------------------------------------------
    // Подписки
    // ------------------------------------------------------------------------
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

    // ------------------------------------------------------------------------
    // Обработка смены состояния
    // ------------------------------------------------------------------------
    private void HandleStateChanged(ZombieState previous, ZombieState current)
    {
        if (current == ZombieState.Attack)
        {
            RequestAttack();
            return;
        }

        if (previous == ZombieState.Attack && _attackPending)
        {
            CancelPendingAttack();
        }

        if (current == ZombieState.Dead)
        {
            CancelPendingAttack();

            if (_isAttacking)
            {
                AbortAttack();
            }
        }
    }

    // ------------------------------------------------------------------------
    // Публичное прерывание по урону
    // ------------------------------------------------------------------------
    public void InterruptOnDamage()
    {
        if (!_isInitialized)
        {
            return;
        }

        if (!_isAttacking)
        {
            return;
        }

        if (!_zombie.Config.CanInterruptAttackOnDamage)
        {
            Log("Получение урона не прерывает атаку по настройкам архетипа.");
            return;
        }

        Log("Атака прервана получением урона.");
        AbortAttack();
    }

    // ------------------------------------------------------------------------
    // Запрос атаки с учётом кулдауна
    // ------------------------------------------------------------------------
    private void RequestAttack()
    {
        if (!_isInitialized)
        {
            return;
        }

        if (_stateMachine.IsInState(ZombieState.Dead))
        {
            return;
        }

        if (_isAttacking)
        {
            return;
        }

        if (Time.time < _nextAttackTime)
        {
            if (!_attackPending && _pendingAttackCoroutine == null)
            {
                _attackPending = true;
                Log($"Атака отложена до истечения кулдауна ({_nextAttackTime - Time.time:F2} с).");
                _pendingAttackCoroutine = StartCoroutine(WaitForCooldownThenAttack());
            }

            return;
        }

        BeginAttack();
    }

    /* Ожидает одновременного выполнения: кулдаун истёк, предыдущая атака
       завершена, зомби всё ещё в Attack и не мёртв. Если зомби вышел из Attack
       или умер — запрос отменяется. */
    private IEnumerator WaitForCooldownThenAttack()
    {
        while (_attackPending)
        {
            if (_stateMachine.IsInState(ZombieState.Dead))
            {
                CancelPendingAttack();
                yield break;
            }

            if (!_stateMachine.IsInState(ZombieState.Attack))
            {
                CancelPendingAttack();
                yield break;
            }

            bool cooldownElapsed = Time.time >= _nextAttackTime;
            bool previousAttackFinished = !_isAttacking;

            if (cooldownElapsed && previousAttackFinished)
            {
                _attackPending = false;
                _pendingAttackCoroutine = null;
                BeginAttack();
                yield break;
            }

            yield return null;
        }
    }

    private void CancelPendingAttack()
    {
        _attackPending = false;

        if (_pendingAttackCoroutine != null)
        {
            StopCoroutine(_pendingAttackCoroutine);
            _pendingAttackCoroutine = null;
        }
    }

    // ------------------------------------------------------------------------
    // Запуск и завершение атаки
    // ------------------------------------------------------------------------
    private void BeginAttack()
    {
        if (_isAttacking)
        {
            return;
        }

        if (_playerTransform == null)
        {
            LogWarning("Атака невозможна: ссылка на игрока отсутствует.");
            return;
        }

        if (_animator == null)
        {
            LogError("Атака невозможна: отсутствует Animator.");
            return;
        }

        if (!ValidateTriggerParameter())
        {
            LogError("Атака невозможна: параметр-триггер отсутствует или имеет неверный тип.");
            return;
        }

        if (_attackStateHash == 0)
        {
            LogError("Атака невозможна: имя состояния атаки не задано.");
            return;
        }

        _isAttacking = true;
        _hasDealtDamageThisAttack = false;
        _nextAttackTime = Time.time + _zombie.Config.AttackCooldown;

        _movement.StopMovement();

        _originalAnimatorSpeed = _animator.speed;
        _animator.speed = SanitizeAnimatorSpeed(_zombie.Config.AttackAnimationSpeed);
        _animator.SetTrigger(_attackTriggerHash);

        _attackCoroutine = StartCoroutine(AttackRoutine());
        Log("Атака начата.");
    }

    private bool ValidateTriggerParameter()
    {
        if (_animator == null)
        {
            return false;
        }

        if (_attackTriggerHash == 0)
        {
            return false;
        }

        AnimatorControllerParameter[] parameters = _animator.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            AnimatorControllerParameter parameter = parameters[i];

            if (parameter.nameHash != _attackTriggerHash)
            {
                continue;
            }

            return parameter.type == AnimatorControllerParameterType.Trigger;
        }

        return false;
    }

    private float SanitizeAnimatorSpeed(float speed)
    {
        if (float.IsNaN(speed) || float.IsInfinity(speed) || speed <= 0f)
        {
            return 1f;
        }

        return speed;
    }

    private void AbortAttack()
    {
        if (!_isAttacking)
        {
            return;
        }

        StopRoutineAndFlags();
        Log("Атака прервана.");
    }

    private void StopRoutineAndFlags()
    {
        _isAttacking = false;
        _hasDealtDamageThisAttack = false;

        if (_attackCoroutine != null)
        {
            StopCoroutine(_attackCoroutine);
            _attackCoroutine = null;
        }

        if (_movement != null && _movement.IsInitialized)
        {
            _movement.StopMovement();
        }

        RestoreAnimatorSpeed();
    }

    /* Восстанавливает ИСХОДНУЮ скорость Animator без санитизации.
       Значение 0, сохранённое до атаки, должно быть восстановлено как 0. */
    private void RestoreAnimatorSpeed()
    {
        if (_animator == null)
        {
            return;
        }

        _animator.speed = _originalAnimatorSpeed;
    }

    // ------------------------------------------------------------------------
    // Корутина атаки
    // ------------------------------------------------------------------------
    private IEnumerator AttackRoutine()
    {
        yield return null;

        float startElapsed = 0f;
        bool enteredAttackState = false;

        while (_isAttacking && startElapsed < _animationStartTimeout)
        {
            if (IsInAttackState())
            {
                enteredAttackState = true;
                break;
            }

            startElapsed += Time.deltaTime;
            yield return null;
        }

        if (!_isAttacking)
        {
            yield break;
        }

        if (!enteredAttackState)
        {
            LogWarning($"Animator не вошёл в состояние атаки за {_animationStartTimeout} с. Атака завершена.");
            FinishAttack();
            yield break;
        }

        while (_isAttacking)
        {
            if (_animator.IsInTransition(0))
            {
                yield return null;
                continue;
            }

            AnimatorStateInfo stateInfo = _animator.GetCurrentAnimatorStateInfo(0);

            if (IsInAttackState())
            {
                if (stateInfo.normalizedTime >= 1f)
                {
                    break;
                }

                yield return null;
                continue;
            }

            Log("Animator вышел из состояния атаки без перехода. Завершение.");
            break;
        }

        if (!_isAttacking)
        {
            yield break;
        }

        FinishAttack();
    }

    private bool IsInAttackState()
    {
        if (_animator == null || _attackStateHash == 0)
        {
            return false;
        }

        AnimatorStateInfo currentState = _animator.GetCurrentAnimatorStateInfo(0);
        return currentState.fullPathHash == _attackStateHash;
    }

    private void FinishAttack()
    {
        _isAttacking = false;
        _hasDealtDamageThisAttack = false;

        if (_attackCoroutine != null)
        {
            StopCoroutine(_attackCoroutine);
            _attackCoroutine = null;
        }

        RestoreAnimatorSpeed();
        Log("Атака завершена.");
    }

    // ------------------------------------------------------------------------
    // Нанесение урона через Animation Event
    // ------------------------------------------------------------------------
    public void AnimationEvent_DealDamage()
    {
        if (!_isAttacking)
        {
            return;
        }

        if (_hasDealtDamageThisAttack)
        {
            return;
        }

        _hasDealtDamageThisAttack = true;

        if (_playerTransform == null)
        {
            Log("Промах: ссылка на игрока отсутствует.");
            OnAttackMissed?.Invoke();
            return;
        }

        float distanceToPlayer = Vector3.Distance(transform.position, _playerTransform.position);
        if (distanceToPlayer > _zombie.Config.AttackRange)
        {
            Log($"Промах: игрок вне радиуса атаки ({distanceToPlayer:F2} > {_zombie.Config.AttackRange}).");
            OnAttackMissed?.Invoke();
            return;
        }

        Vector3 strikeCenter = transform.position + transform.forward * _strikeForwardOffset;
        Collider[] hits = Physics.OverlapSphere(strikeCenter, _zombie.Config.AttackRange, _playerMask, QueryTriggerInteraction.Ignore);

        if (hits == null || hits.Length == 0)
        {
            Log("Промах: в зоне удара нет игрока.");
            OnAttackMissed?.Invoke();
            return;
        }

        bool playerInZone = false;
        for (int i = 0; i < hits.Length; i++)
        {
            Collider hit = hits[i];

            if (hit == null)
            {
                continue;
            }

            if (IsPlayerCollider(hit.transform))
            {
                playerInZone = true;
                break;
            }
        }

        if (!playerInZone)
        {
            Log("Промах: в зоне удара нет игрока.");
            OnAttackMissed?.Invoke();
            return;
        }

        Vector3 eyePos = transform.position + Vector3.up * 1.0f;
        Vector3 targetPos = _playerTransform.position + Vector3.up * 1.0f;
        Vector3 rayDirection = targetPos - eyePos;
        float rayDistance = rayDirection.magnitude;

        if (rayDistance > 0.001f)
        {
            if (Physics.Raycast(eyePos, rayDirection / rayDistance, rayDistance, _obstacleMask, QueryTriggerInteraction.Ignore))
            {
                Log("Промах: между зомби и игроком препятствие.");
                OnAttackMissed?.Invoke();
                return;
            }
        }

        float damage = _zombie.Config.Damage;
        Log($"Попадание. Урон: {damage}.");
        OnAttackHit?.Invoke(damage);
    }

    private bool IsPlayerCollider(Transform colliderTransform)
    {
        if (colliderTransform == null || _playerTransform == null)
        {
            return false;
        }

        if (colliderTransform == _playerTransform)
        {
            return true;
        }

        if (colliderTransform.IsChildOf(_playerTransform))
        {
            return true;
        }

        if (_playerTransform.IsChildOf(colliderTransform))
        {
            return true;
        }

        return false;
    }

    // ------------------------------------------------------------------------
    // Логирование
    // ------------------------------------------------------------------------
    private void Log(string message)
    {
        if (_logAttack)
        {
            Debug.Log($"[ZombieAttack:{name}] {message}", this);
        }
    }

    private void LogWarning(string message)
    {
        if (_logAttack)
        {
            Debug.LogWarning($"[ZombieAttack:{name}] {message}", this);
        }
    }

    private void LogError(string message)
    {
        Debug.LogError($"[ZombieAttack:{name}] {message}", this);
    }

    // ------------------------------------------------------------------------
    // Gizmos
    // ------------------------------------------------------------------------
    private void OnDrawGizmosSelected()
    {
        if (_zombie == null || !_zombie.IsInitialized)
        {
            return;
        }

        Vector3 strikeCenter = transform.position + transform.forward * _strikeForwardOffset;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(strikeCenter, _zombie.Config.AttackRange);
        Gizmos.DrawLine(transform.position, strikeCenter);
    }
}