
using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ZombieDamageHandler : MonoBehaviour
{
    private Zombie _zombie;
    private ZombieStateMachine _stateMachine;
    private ZombieDamageReaction _damageReaction;
    private ZombieSoundEmitter _soundEmitter;
    private ZombieCorpse _corpse;

    private float _currentHealth;

    private bool _isInitialized;
    private bool _isDead;

    public float CurrentHealth => _currentHealth;

    public float MaxHealth =>
        _isInitialized ? _zombie.Config.MaxHealth : 0f;

    public bool IsDead => _isDead;
    public bool IsInitialized => _isInitialized;

    public event Action<float, float> OnHealthChanged;
    public event Action<float> OnDamageReceived;
    public event Action OnDeath;

    public void Initialize()
    {
        if (_isInitialized)
        {
            Debug.LogWarning(
                "ZombieDamageHandler: Already initialized.", this);
            return;
        }

        if (!TryGetComponent(out _zombie) || !_zombie.IsInitialized)
        {
            Debug.LogError(
                "ZombieDamageHandler: Zombie must be initialized first.",
                this);
            return;
        }

        if (!TryGetComponent(out _stateMachine) ||
            !_stateMachine.IsInitialized)
        {
            Debug.LogError(
                "ZombieDamageHandler: StateMachine is missing or not initialized.",
                this);
            return;
        }

        float maxHealth = _zombie.Config.MaxHealth;

        if (maxHealth <= 0f ||
            float.IsNaN(maxHealth) ||
            float.IsInfinity(maxHealth))
        {
            Debug.LogError(
                "ZombieDamageHandler: MaxHealth must be greater than zero.",
                this);
            return;
        }

        TryGetComponent(out _damageReaction);
        TryGetComponent(out _soundEmitter);
        TryGetComponent(out _corpse);

        _currentHealth = maxHealth;
        _isInitialized = true;

        OnHealthChanged?.Invoke(_currentHealth, maxHealth);
    }

    public bool TakeDamage(
        float damage,
        Vector3 damageSourcePosition)
    {
        if (!_isInitialized || _isDead)
        {
            return false;
        }

        if (damage <= 0f ||
            float.IsNaN(damage) ||
            float.IsInfinity(damage))
        {
            return false;
        }

        _currentHealth = Mathf.Max(0f, _currentHealth - damage);

        OnHealthChanged?.Invoke(_currentHealth, MaxHealth);
        OnDamageReceived?.Invoke(damage);

        if (_currentHealth <= 0f)
        {
            Die();
            return true;
        }

        _damageReaction?.ReactToDamage(damageSourcePosition);
        _soundEmitter?.PlayPainSound();

        return true;
    }

    public void Die()
    {
        Die(false);
    }

    public void Die(bool isQuietKill)
    {
        if (!_isInitialized || _isDead)
        {
            return;
        }

        _isDead = true;
        _currentHealth = 0f;

        _damageReaction?.StopReaction();

        _stateMachine.ChangeState(ZombieState.Dead);

        OnHealthChanged?.Invoke(_currentHealth, MaxHealth);

        _soundEmitter?.PlayDeathSound(isQuietKill);
        _corpse?.BeginCorpseLifecycle();

        OnDeath?.Invoke();
    }
}
