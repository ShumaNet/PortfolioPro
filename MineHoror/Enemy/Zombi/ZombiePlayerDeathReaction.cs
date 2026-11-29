
using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ZombiePlayerDeathReaction : MonoBehaviour
{
    private Zombie _zombie;
    private ZombieStateMachine _stateMachine;
    private ZombieMovement _movement;
    private ZombiePatrol _patrol;
    private ZombieAttack _attack;
    private ZombieHearing _hearing;

    private bool _isInitialized;
    private bool _hasHandledPlayerDeath;

    public bool IsInitialized => _isInitialized;
    public bool HasHandledPlayerDeath => _hasHandledPlayerDeath;

    public event Action OnPlayerDeathHandled;

    public void Initialize()
    {
        if (_isInitialized)
        {
            Debug.LogWarning(
                "ZombiePlayerDeathReaction: Already initialized.", this);
            return;
        }

        if (!TryGetComponent(out _zombie) || !_zombie.IsInitialized)
        {
            Debug.LogError(
                "ZombiePlayerDeathReaction: Zombie must be initialized first.",
                this);
            return;
        }

        if (!TryGetComponent(out _stateMachine) ||
            !_stateMachine.IsInitialized)
        {
            Debug.LogError(
                "ZombiePlayerDeathReaction: StateMachine is missing or not initialized.",
                this);
            return;
        }

        if (!TryGetComponent(out _movement) ||
            !TryGetComponent(out _patrol) ||
            !TryGetComponent(out _attack) ||
            !TryGetComponent(out _hearing))
        {
            Debug.LogError(
                "ZombiePlayerDeathReaction: Required components are missing.",
                this);
            return;
        }

        _isInitialized = true;
    }

    public void NotifyPlayerDeath()
    {
        if (!_isInitialized || _hasHandledPlayerDeath)
        {
            return;
        }

        if (_stateMachine.IsInState(ZombieState.Dead))
        {
            return;
        }

        _hasHandledPlayerDeath = true;

        StopCurrentBehavior();

        _attack.enabled = false;

        _stateMachine.ChangeState(
            ZombieState.ReturnToTerritory);

        OnPlayerDeathHandled?.Invoke();
    }

    private void StopCurrentBehavior()
    {
        _patrol.StopPatrol();
        _movement.StopMovement();
        _hearing.ClearActiveSound();
    }
}
