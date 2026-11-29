
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(NavMeshAgent))]
[DisallowMultipleComponent]
public sealed class ZombieAnimationController : MonoBehaviour
{
    private static readonly int SpeedHash =
        Animator.StringToHash("Speed");

    private static readonly int IsRunningHash =
        Animator.StringToHash("IsRunning");

    private static readonly int DetectionHash =
        Animator.StringToHash("Detection");

    private static readonly int DeathHash =
        Animator.StringToHash("Death");

    private Zombie _zombie;
    private ZombieStateMachine _stateMachine;
    private NavMeshAgent _agent;
    private Animator _animator;

    private bool _isInitialized;
    private bool _isDead;

    public bool IsInitialized => _isInitialized;

    public void Initialize()
    {
        if (_isInitialized)
        {
            return;
        }

        if (!TryGetComponent(out _zombie) || !_zombie.IsInitialized)
        {
            Debug.LogError(
                "ZombieAnimationController: Zombie is not initialized.",
                this);
            return;
        }

        if (!TryGetComponent(out _stateMachine) ||
            !_stateMachine.IsInitialized)
        {
            Debug.LogError(
                "ZombieAnimationController: StateMachine is not initialized.",
                this);
            return;
        }

        if (!TryGetComponent(out _agent) ||
            !TryGetComponent(out _animator))
        {
            Debug.LogError(
                "ZombieAnimationController: Required components are missing.",
                this);
            return;
        }

        if (!ValidateAnimatorParameters())
        {
            return;
        }

        _stateMachine.OnStateChanged += HandleStateChanged;

        _isInitialized = true;

        UpdateMovementAnimation();
    }

    private void Update()
    {
        if (!_isInitialized || _isDead)
        {
            return;
        }

        UpdateMovementAnimation();
    }

    private void UpdateMovementAnimation()
    {
        float currentSpeed = _agent.velocity.magnitude;

        bool isRunning =
            _agent.speed > _zombie.Config.WalkSpeed + 0.01f;

        _animator.SetFloat(SpeedHash, currentSpeed);
        _animator.SetBool(IsRunningHash, isRunning);
    }

    private void HandleStateChanged(
        ZombieState previousState,
        ZombieState newState)
    {
        if (!_isInitialized || _isDead)
        {
            return;
        }

        switch (newState)
        {
            case ZombieState.Detection:
                _animator.SetTrigger(DetectionHash);
                break;

            case ZombieState.Dead:
                PlayDeathAnimation();
                break;
        }
    }

    public void PlayDeathAnimation()
    {
        if (!_isInitialized || _isDead)
        {
            return;
        }

        _isDead = true;

        _animator.SetTrigger(DeathHash);
    }

    private bool ValidateAnimatorParameters()
    {
        bool hasSpeed = HasParameter(
            SpeedHash,
            AnimatorControllerParameterType.Float);

        bool hasRunning = HasParameter(
            IsRunningHash,
            AnimatorControllerParameterType.Bool);

        bool hasDetection = HasParameter(
            DetectionHash,
            AnimatorControllerParameterType.Trigger);

        bool hasDeath = HasParameter(
            DeathHash,
            AnimatorControllerParameterType.Trigger);

        if (hasSpeed && hasRunning && hasDetection && hasDeath)
        {
            return true;
        }

        Debug.LogError(
            "ZombieAnimationController: Animator parameters are missing or have incorrect types.",
            this);

        return false;
    }

    private bool HasParameter(
        int parameterHash,
        AnimatorControllerParameterType expectedType)
    {
        foreach (AnimatorControllerParameter parameter
                 in _animator.parameters)
        {
            if (parameter.nameHash == parameterHash &&
                parameter.type == expectedType)
            {
                return true;
            }
        }

        return false;
    }

    private void OnDestroy()
    {
        if (_stateMachine != null)
        {
            _stateMachine.OnStateChanged -= HandleStateChanged;
        }
    }
}
