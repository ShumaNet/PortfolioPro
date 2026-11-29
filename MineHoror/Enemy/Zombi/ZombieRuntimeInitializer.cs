
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ZombieRuntimeInitializer : MonoBehaviour
{
    private Zombie _zombie;
    private ZombieMovement _movement;
    private ZombieStateMachine _stateMachine;
    private ZombiePatrol _patrol;
    private ZombieVision _vision;
    private ZombieHearing _hearing;
    private ZombieInvestigation _investigation;
    private ZombieSearch _search;
    private ZombieReturnToTerritory _returnToTerritory;
    private ZombieChase _chase;
    private ZombieAttack _attack;

    private ZombieDamageReaction _damageReaction;
    private ZombieCorpse _corpse;
    private ZombieCorpseInspection _corpseInspection;
    private ZombieGroupAlert _groupAlert;
    private ZombieDoorInteraction _doorInteraction;
    private ZombieSoundEmitter _soundEmitter;
    private ZombieDamageHandler _damageHandler;
    private ZombieAnimationController _animationController;
    private ZombieEnvironmentSensor _environmentSensor;
    private ZombiePlayerDeathReaction _playerDeathReaction;

    private bool _isInitialized;
    private bool _hasAttemptedInitialization;

    public bool IsInitialized => _isInitialized;

    private void Awake()
    {
        CacheComponents();
    }

    public bool Initialize(
        Transform playerTransform,
        Transform[] patrolPoints)
    {
        if (_isInitialized || _hasAttemptedInitialization)
        {
            Debug.LogError(
                "ZombieRuntimeInitializer: Initialization already attempted.",
                this);
            return false;
        }

        if (_zombie == null || !_zombie.IsInitialized)
        {
            Debug.LogError(
                "ZombieRuntimeInitializer: Zombie must be initialized first.",
                this);
            return false;
        }

        if (playerTransform == null)
        {
            Debug.LogError(
                "ZombieRuntimeInitializer: Player transform is missing.",
                this);
            return false;
        }

        if (!ValidateRequiredComponents())
        {
            return false;
        }

        _hasAttemptedInitialization = true;

        // 1. Core systems.
        _stateMachine.Initialize();

        if (!_stateMachine.IsInitialized)
        {
            return InitializationFailed("StateMachine");
        }

        _movement.Initialize();

        if (!_movement.IsInitialized)
        {
            return InitializationFailed("Movement");
        }

        // 2. Territory and perception.
        _patrol.Initialize(patrolPoints);

        if (!_patrol.IsInitialized)
        {
            return InitializationFailed("Patrol");
        }

        _vision.Initialize(playerTransform);

        if (!_vision.IsInitialized)
        {
            return InitializationFailed("Vision");
        }

        _hearing.Initialize();

        if (!_hearing.IsInitialized)
        {
            return InitializationFailed("Hearing");
        }

        // 3. AI behavior.
        _investigation.Initialize();

        if (!_investigation.IsInitialized)
        {
            return InitializationFailed("Investigation");
        }

        _search.Initialize();

        if (!_search.IsInitialized)
        {
            return InitializationFailed("Search");
        }

        _returnToTerritory.Initialize();

        if (!_returnToTerritory.IsInitialized)
        {
            return InitializationFailed("ReturnToTerritory");
        }

        _chase.Initialize(playerTransform);

        if (!_chase.IsInitialized)
        {
            return InitializationFailed("Chase");
        }

        _attack.Initialize(playerTransform);

        if (!_attack.IsInitialized)
        {
            return InitializationFailed("Attack");
        }

        // 4. Damage and corpse systems.
        _damageReaction.Initialize();

        if (!_damageReaction.IsInitialized)
        {
            return InitializationFailed("DamageReaction");
        }

        _corpse.Initialize(playerTransform);

        if (!_corpse.IsInitialized)
        {
            return InitializationFailed("Corpse");
        }

        _corpseInspection.Initialize();

        if (!_corpseInspection.IsInitialized)
        {
            return InitializationFailed("CorpseInspection");
        }

        // 5. Optional behavior.
        if (_groupAlert != null)
        {
            _groupAlert.Initialize();

            if (!_groupAlert.IsInitialized)
            {
                return InitializationFailed("GroupAlert");
            }
        }

        if (_doorInteraction != null)
        {
            _doorInteraction.Initialize();

            if (!_doorInteraction.IsInitialized)
            {
                return InitializationFailed("DoorInteraction");
            }
        }

        // 6. Sound and health.
        _soundEmitter.Initialize();

        if (!_soundEmitter.IsInitialized)
        {
            return InitializationFailed("SoundEmitter");
        }

        _damageHandler.Initialize();

        if (!_damageHandler.IsInitialized)
        {
            return InitializationFailed("DamageHandler");
        }

        // 7. Animation and environment.
        _animationController.Initialize();

        if (!_animationController.IsInitialized)
        {
            return InitializationFailed("AnimationController");
        }

        _environmentSensor.Initialize();

        if (!_environmentSensor.IsInitialized)
        {
            return InitializationFailed("EnvironmentSensor");
        }

        // 8. Player death reaction.
        _playerDeathReaction.Initialize();

        if (!_playerDeathReaction.IsInitialized)
        {
            return InitializationFailed("PlayerDeathReaction");
        }

        ZombieBrainController brain = GetComponent<ZombieBrainController>();

        if (brain == null)
        {
            Debug.LogError("Отсутствует ZombieBrainController.", this);
        }

        brain.Initialize(playerTransform);

        if (!brain.IsInitialized)
        {
            Debug.LogError("ZombieBrainController не удалось инициализировать.", this);
        }


        _isInitialized = true;

        return true;
    }

    private void CacheComponents()
    {
        TryGetComponent(out _zombie);
        TryGetComponent(out _movement);
        TryGetComponent(out _stateMachine);
        TryGetComponent(out _patrol);
        TryGetComponent(out _vision);
        TryGetComponent(out _hearing);
        TryGetComponent(out _investigation);
        TryGetComponent(out _search);
        TryGetComponent(out _returnToTerritory);
        TryGetComponent(out _chase);
        TryGetComponent(out _attack);

        TryGetComponent(out _damageReaction);
        TryGetComponent(out _corpse);
        TryGetComponent(out _corpseInspection);
        TryGetComponent(out _groupAlert);
        TryGetComponent(out _doorInteraction);
        TryGetComponent(out _soundEmitter);
        TryGetComponent(out _damageHandler);
        TryGetComponent(out _animationController);
        TryGetComponent(out _environmentSensor);
        TryGetComponent(out _playerDeathReaction);
    }

    private bool ValidateRequiredComponents()
    {
        if (_movement == null ||
            _stateMachine == null ||
            _patrol == null ||
            _vision == null ||
            _hearing == null ||
            _investigation == null ||
            _search == null ||
            _returnToTerritory == null ||
            _chase == null ||
            _attack == null ||
            _damageReaction == null ||
            _corpse == null ||
            _corpseInspection == null ||
            _soundEmitter == null ||
            _damageHandler == null ||
            _animationController == null ||
            _environmentSensor == null ||
            _playerDeathReaction == null)
        {
            Debug.LogError(
                "ZombieRuntimeInitializer: Required components are missing.",
                this);
            return false;
        }

        return true;
    }

    private bool InitializationFailed(string componentName)
    {
        Debug.LogError(
            $"ZombieRuntimeInitializer: {componentName} initialization failed. Zombie must be destroyed.",
            this);

        return false;
    }
}
