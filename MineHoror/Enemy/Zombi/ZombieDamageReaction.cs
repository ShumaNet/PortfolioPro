
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent]
[RequireComponent(typeof(NavMeshAgent))]
public sealed class ZombieDamageReaction : MonoBehaviour
{
    [Header("Animation")]
    [SerializeField] private Animator _animator;
    [SerializeField] private string _damageTriggerName = "TakeDamage";

    private Zombie _zombie;
    private ZombieAttack _attack;
    private NavMeshAgent _agent;

    private Coroutine _reactionRoutine;

    private int _damageTriggerHash;
    private bool _hasDamageTrigger;
    private bool _isInitialized;

    private float _originalAgentSpeed;

    public bool IsInitialized => _isInitialized;
    public bool IsReacting { get; private set; }

    public void Initialize()
    {
        if (_isInitialized)
        {
            Debug.LogWarning(
                "ZombieDamageReaction: Already initialized.", this);
            return;
        }

        if (!TryGetComponent(out _zombie))
        {
            Debug.LogError(
                "ZombieDamageReaction: Zombie component is missing.", this);
            return;
        }

        if (!_zombie.IsInitialized)
        {
            Debug.LogError(
                "ZombieDamageReaction: Zombie must be initialized first.", this);
            return;
        }

        if (!TryGetComponent(out _agent))
        {
            Debug.LogError(
                "ZombieDamageReaction: NavMeshAgent is missing.", this);
            return;
        }

        if (!TryGetComponent(out _attack))
        {
            Debug.LogError(
                "ZombieDamageReaction: ZombieAttack component is missing.", this);
            return;
        }

        if (_animator == null)
        {
            TryGetComponent(out _animator);
        }

        InitializeAnimation();

        _originalAgentSpeed = _agent.speed;
        _isInitialized = true;
    }

    public void ReactToDamage(Vector3 damageSourcePosition)
    {
        if (!_isInitialized)
        {
            Debug.LogWarning(
                "ZombieDamageReaction: Cannot react before initialization.", this);
            return;
        }

        _attack.InterruptOnDamage();

        PlayDamageAnimation();

        if (_reactionRoutine != null)
        {
            StopCoroutine(_reactionRoutine);
            _reactionRoutine = null;
        }

        RestoreAgentSpeed();

        if (!_agent.enabled || !_agent.isOnNavMesh)
        {
            IsReacting = false;
            return;
        }

        _originalAgentSpeed = _agent.speed;

        _reactionRoutine = StartCoroutine(
            DamageReactionRoutine(damageSourcePosition));
    }

    private IEnumerator DamageReactionRoutine(Vector3 damageSourcePosition)
    {
        IsReacting = true;

        float reactionDuration = _zombie.Config.DamageReactionDuration;
        float knockbackDistance = _zombie.Config.KnockbackDistance;
        float slowMultiplier = Mathf.Clamp01(
            _zombie.Config.DamageSlowMultiplier);

        _agent.speed = _originalAgentSpeed * slowMultiplier;

        Vector3 knockbackDirection =
            transform.position - damageSourcePosition;

        knockbackDirection.y = 0f;

        if (knockbackDirection.sqrMagnitude > 0.001f)
        {
            knockbackDirection.Normalize();
        }
        else
        {
            knockbackDirection = -transform.forward;
        }

        if (reactionDuration > 0f && knockbackDistance > 0f)
        {
            float elapsedTime = 0f;
            float knockbackSpeed = knockbackDistance / reactionDuration;

            while (elapsedTime < reactionDuration)
            {
                if (!_agent.enabled || !_agent.isOnNavMesh)
                {
                    break;
                }

                float deltaTime = Time.deltaTime;

                Vector3 movementDelta =
                    knockbackDirection * knockbackSpeed * deltaTime;

                _agent.Move(movementDelta);

                elapsedTime += deltaTime;

                yield return null;
            }
        }
        else if (reactionDuration > 0f)
        {
            yield return new WaitForSeconds(reactionDuration);
        }

        RestoreAgentSpeed();

        IsReacting = false;
        _reactionRoutine = null;
    }

    private void InitializeAnimation()
    {
        _hasDamageTrigger = false;

        if (_animator == null)
        {
            Debug.LogWarning(
                "ZombieDamageReaction: Animator is not assigned.", this);
            return;
        }

        if (string.IsNullOrWhiteSpace(_damageTriggerName))
        {
            Debug.LogWarning(
                "ZombieDamageReaction: Damage trigger name is empty.", this);
            return;
        }

        _damageTriggerHash = Animator.StringToHash(_damageTriggerName);

        foreach (AnimatorControllerParameter parameter in _animator.parameters)
        {
            if (parameter.nameHash != _damageTriggerHash)
            {
                continue;
            }

            if (parameter.type != AnimatorControllerParameterType.Trigger)
            {
                Debug.LogError(
                    "ZombieDamageReaction: Damage parameter must be a Trigger.",
                    this);
                return;
            }

            _hasDamageTrigger = true;
            return;
        }

        Debug.LogWarning(
            $"ZombieDamageReaction: Animator trigger " +
            $"'{_damageTriggerName}' was not found.", this);
    }

    private void PlayDamageAnimation()
    {
        if (!_hasDamageTrigger || _animator == null)
        {
            return;
        }

        _animator.SetTrigger(_damageTriggerHash);
    }
    public void StopReaction()
    {
        if (!_isInitialized)
        {
            return;
        }

        if (_reactionRoutine != null)
        {
            StopCoroutine(_reactionRoutine);
            _reactionRoutine = null;
        }

        RestoreAgentSpeed();
    }
    private void RestoreAgentSpeed()
    {
        if (_agent == null || !_agent.enabled)
        {
            return;
        }

        _agent.speed = _originalAgentSpeed;
    }

    private void OnDisable()
    {
        if (_reactionRoutine != null)
        {
            StopCoroutine(_reactionRoutine);
            _reactionRoutine = null;
        }

        IsReacting = false;
        RestoreAgentSpeed();
    }
}
