using UnityEngine;

public enum ZombieArchetype // Поведение напримую зависит от архетипа, поэтому он хранится в конфигурации.
{
    Tracker,
    Heavy,
    Hunter
}

[CreateAssetMenu(fileName = "ZombieConfig", menuName = "Zombie AI/Zombie Config")]
public class ZombieConfig : ScriptableObject
{
    [Header("Общие параметры")]
    [SerializeField] private ZombieArchetype _archetype = ZombieArchetype.Tracker;
    [SerializeField][Min(1f)] private float _maxHealth = 100f;
    [SerializeField][Min(0f)] private float _walkSpeed = 2f;
    [SerializeField][Min(0f)] private float _runSpeed = 5f;
    [SerializeField][Min(0f)] private float _acceleration = 8f;
    [SerializeField][Min(0f)] private float _angularSpeed = 120f;

    /* ========================================================================
     ЗРЕНИЕ
    ========================================================================
    // МОДЕЛЬ ВЗАИМОДЕЙСТВИЯ ПАРАМЕТРОВ ЗРЕНИЯ:
    //
    // 1. VisionRange — максимальная дистанция обнаружения при полной освещённости.
    // 2. VisionRangeInDarkness — дистанция обнаружения при нулевой освещённости.
    // 3. LightSensitivity — множитель, определяющий, насколько сильно освещённость
    //    сцены влияет на итоговую дистанцию.
    //
    // Формула, которую будет использовать система зрения (здесь НЕ реализуется):
    //   итоговаяДистанция = Lerp(VisionRangeInDarkness, VisionRange, освещённость * LightSensitivity)
    // Где освещённость — нормализованное значение [0..1] в точке игрока.
    // При LightSensitivity = 1 освещённость используется линейно.
    // При LightSensitivity < 1 зомби слабее реагирует на свет (сумеречное зрение).
    // При LightSensitivity > 1 даже слабый свет быстро приближает дистанцию к VisionRange.
    // OnValidate гарантирует, что VisionRangeInDarkness <= VisionRange. */ 

    [Header("Зрение")]
    [Tooltip("Максимальная дистанция обнаружения при полной освещённости.")]
    [SerializeField][Min(0f)] private float _visionRange = 15f;

    [Tooltip("Дистанция обнаружения при нулевой освещённости. Не может превышать VisionRange.")]
    [SerializeField][Min(0f)] private float _visionRangeInDarkness = 6f;

    [Tooltip("Полный угол обзора в градусах (не половина).")]
    [SerializeField][Range(10f, 360f)] private float _visionAngle = 120f;

    [Tooltip("Сколько секунд нужно непрерывно видеть игрока для обнаружения.")]
    [SerializeField][Min(0.01f)] private float _detectionTime = 1.5f;

    [Tooltip("Насколько сильно освещённость влияет на дистанцию обнаружения. " +
             "См. комментарий над группой 'Зрение' для формулы.")]
    [SerializeField][Range(0f, 2f)] private float _lightSensitivity = 1f;

    [Tooltip("Скорость сброса прогресса обнаружения, когда игрок скрылся (единиц в секунду). " +
             "Прогресс обнаружения измеряется от 0 до 1. Значение 2 означает, что " +
             "полный прогресс (1.0) сбросится за 0.5 секунды; значение 0.5 — за 2 секунды. " +
             "Значение 0 означает, что прогресс не сбрасывается.")]
    [SerializeField][Min(0f)] private float _detectionDecayRate = 2f;

    [Tooltip("Сколько секунд зомби помнит последнюю позицию игрока после потери визуального контакта. " +
             "Это НЕЗАВИСИМЫЙ параметр от SearchDuration: память о точке и длительность активного поиска " +
             "не связаны. По истечении этого времени точка считается устаревшей; что делать дальше " +
             "(продолжать поиск, вернуться на территорию и т.п.) решает система поиска, а не этот параметр.")]
    [SerializeField][Min(0f)] private float _lastKnownPositionMemory = 8f;


    // СЛУХ
    // Debug: В будущем можно добавить отдельные параметры для разных типов звуков (шаги, выстрелы, крики и т.д.), но пока один общий радиус слышимости.
    //Еще можно добавить параметр "время реакции на звук", но пока зомби реагирует мгновенно, если звук слышен.
    //Я бы добавил параметр "минимальная громкость звука", ниже которой зомби не реагирует, чтобы можно было сделать тихие шаги или шепот. Но пока оставим один общий порог слышимости.
    //Я бы добавил ГС чат в саму игру для игроков, чтобы они могли общаться и зомби реагировали на их голоса. Но пока оставим только реакцию на звуки в мире. Потому что ЧТо? Правильно у нас еще нихуя нет.

    [Header("Слух")]
    [Tooltip("Максимальный радиус слышимости.")]
    [SerializeField][Min(0f)] private float _hearingRadius = 20f;

    [Tooltip("Множитель восприятия громкости. Выше = лучше слышит тихие звуки.")]
    [SerializeField][Min(0f)] private float _volumeSensitivity = 1f;

    [Tooltip("Минимальная воспринимаемая громкость, чтобы зомби среагировал.")]
    [SerializeField][Range(0f, 1f)] private float _hearingThreshold = 0.2f;

    [Tooltip("Новый звук должен быть настолько приоритетнее текущей цели, чтобы зомби переключился.")]
    [SerializeField][Min(0f)] private float _soundSwitchThreshold = 0.3f;

    [Tooltip("Вес расстояния при расчёте приоритета звука. Выше = ближние звуки важнее.")]
    [SerializeField][Min(0f)] private float _distancePriorityWeight = 1f;

    [Tooltip("Вес громкости при расчёте приоритета звука.")]
    [SerializeField][Min(0f)] private float _volumePriorityWeight = 1f;

    /* 
     ПОВЕДЕНИЕ
   

     РАЗДЕЛЕНИЕ ПАМЯТИ И ПОИСКА:
    -  LastKnownPositionMemory (в группе "Зрение") — сколько секунд зомби
      помнит точку, где последний раз видел игрока.
    -  SearchDuration (ниже) — сколько секунд зомби активно ищет игрока после потери из виду.
    - Эти параметры НЕЗАВИСИМЫ. Один может быть больше другого. Поведение
      после истечения памяти или поиска определяется системой поиска,
      а не конфигурацией. Автоматическая валидация соотношения не применяется. */
    
    [Header("Поведение")]
    [Tooltip("Сколько секунд зомби активно ищет игрока после потери из виду. " +
             "Независим от LastKnownPositionMemory: это длительность поиска, а не память о точке. " +
             "Что делать после истечения — решает система поиска.")]
    [SerializeField][Min(0f)] private float _searchDuration = 10f;

    [Tooltip("Сколько секунд зомби ждёт в точке патруля перед выбором следующей.")]
    [SerializeField][Min(0f)] private float _patrolWaitTime = 2f;

    [Tooltip("Может ли зомби покидать свою территорию для исследования звуков. " +
             "Территория задаётся отдельным компонентом или точкой размещения зомби.")]
    [SerializeField] private bool _canLeaveTerritoryForInvestigation = true;

    [Tooltip("Может ли зомби участвовать в групповом оповещении (передавать и принимать).")]
    [SerializeField] private bool _canParticipateInGroupAlert = true;

    [Tooltip("Сколько секунд зомби осматривает тело погибшего сородича.")]
    [SerializeField][Min(0f)] private float _corpseInspectDuration = 3f;

    // ========================================================================
    // ГРУППОВОЕ ОПОВЕЩЕНИЕ
    // ========================================================================
    [Header("Групповое оповещение")]
    [Tooltip("Радиус, в пределах которого зомби может передавать и принимать " +
             "групповые оповещения. Индивидуален для архетипа, т.к. отражает " +
             "особенности восприятия и социальности.")]
    [SerializeField][Min(0f)] private float _groupAlertRadius = 15f;

    // ========================================================================
    // БОЕВАЯ СИСТЕМА
    // ========================================================================
    [Header("Боевая система")]
    [Tooltip("Радиус, в котором зомби может начать атаку.")]
    [SerializeField][Min(0f)] private float _attackRange = 1.8f;

    [Tooltip("Урон за одну успешную атаку.")]
    [SerializeField][Min(0f)] private float _damage = 10f;

    [Tooltip("Время восстановления после завершения атаки (секунды).")]
    [SerializeField][Min(0f)] private float _attackCooldown = 2f;

    [Tooltip("Множитель скорости проигрывания анимации атаки. 1 = нормальная скорость.")]
    [SerializeField][Range(0.1f, 3f)] private float _attackAnimationSpeed = 1f;

    [Tooltip("Может ли получение урона прервать текущую атаку. " +
             "Отвечает ТОЛЬКО за атаку. Устойчивость к прерыванию других действий см. в ActionInterruptResistance.")]
    [SerializeField] private bool _canInterruptAttackOnDamage = false;

    /*
     РЕАКЦИЯ НА УРОН ДЛЯ NAVMESHAGENT:
     Зомби не использует Rigidbody и не отбрасывается физически.
     Вместо этого при получении урона:
       1. На короткое время (DamageReactionDuration) агент замедляется
          до DamageSlowMultiplier от текущей скорости.
       2. Агент делает шаг назад на KnockbackDistance (через SetDestination,
          а не через физическую силу).
     Это совместимо с NavMesh и не ломает pathfinding. */

    [Header("Реакция на урон")]
    [Tooltip("Дистанция шага назад при получении урона (через NavMeshAgent.SetDestination, " +
             "не физическое отбрасывание).")]
    [SerializeField][Min(0f)] private float _knockbackDistance = 1.5f;

    [Tooltip("Длительность реакции на урон (визуальная анимация, замедление, шаг назад).")]
    [SerializeField][Min(0f)] private float _damageReactionDuration = 0.5f;

    [Tooltip("Множитель скорости во время реакции на урон. 0.7 = 70% от обычной.")]
    [SerializeField][Range(0f, 1f)] private float _damageSlowMultiplier = 0.7f;

    [Tooltip("Устойчивость к прерыванию НЕ-атакующих действий (патруль, исследование, поиск). " +
             "1 = не прерывается, 0 = прерывается всегда. " +
             "Для прерывания атаки используйте CanInterruptAttackOnDamage.")]
    [SerializeField][Range(0f, 1f)] private float _actionInterruptResistance = 0.3f;

    // ========================================================================
    // ВЗАИМОДЕЙСТВИЕ С ДВЕРЯМИ
    // ========================================================================
    [Header("Взаимодействие с дверями")]
    [Tooltip("Может ли зомби открывать двери при преследовании и патрулировании.")]
    [SerializeField] private bool _canOpenDoors = true;

    [Tooltip("Сколько секунд зомби тратит на открытие одной двери. " +
             "Разные архетипы открывают двери с разной скоростью.")]
    [SerializeField][Min(0f)] private float _doorOpenDuration = 1.0f;

    
    // ПУБЛИЧНЫЕ СВОЙСТВА (только чтение)
    
    public ZombieArchetype Archetype => _archetype;
    public float MaxHealth => _maxHealth;
    public float WalkSpeed => _walkSpeed;
    public float RunSpeed => _runSpeed;
    public float Acceleration => _acceleration;
    public float AngularSpeed => _angularSpeed;

    // Зрение
    public float VisionRange => _visionRange;
    public float VisionRangeInDarkness => _visionRangeInDarkness;
    public float VisionAngle => _visionAngle;
    public float DetectionTime => _detectionTime;
    public float LightSensitivity => _lightSensitivity;
    public float DetectionDecayRate => _detectionDecayRate;
    public float LastKnownPositionMemory => _lastKnownPositionMemory;

    // Слух
    public float HearingRadius => _hearingRadius;
    public float VolumeSensitivity => _volumeSensitivity;
    public float HearingThreshold => _hearingThreshold;
    public float SoundSwitchThreshold => _soundSwitchThreshold;
    public float DistancePriorityWeight => _distancePriorityWeight;
    public float VolumePriorityWeight => _volumePriorityWeight;

    // Поведение
    public float SearchDuration => _searchDuration;
    public float PatrolWaitTime => _patrolWaitTime;
    public bool CanLeaveTerritoryForInvestigation => _canLeaveTerritoryForInvestigation;
    public bool CanParticipateInGroupAlert => _canParticipateInGroupAlert;
    public float CorpseInspectDuration => _corpseInspectDuration;

    // Групповое оповещение
    public float GroupAlertRadius => _groupAlertRadius;

    // Боевая система
    public float AttackRange => _attackRange;
    public float Damage => _damage;
    public float AttackCooldown => _attackCooldown;
    public float AttackAnimationSpeed => _attackAnimationSpeed;
    public bool CanInterruptAttackOnDamage => _canInterruptAttackOnDamage;

    // Реакция на урон
    public float KnockbackDistance => _knockbackDistance;
    public float DamageReactionDuration => _damageReactionDuration;
    public float DamageSlowMultiplier => _damageSlowMultiplier;
    public float ActionInterruptResistance => _actionInterruptResistance;

    // Двери
    public bool CanOpenDoors => _canOpenDoors;
    public float DoorOpenDuration => _doorOpenDuration;

    
    // ВАЛИДАЦИЯ
   
    // Валидация НЕ связывает LastKnownPositionMemory и SearchDuration:
    // это независимые параметры, и система поиска сама решает, как реагировать на истечение любого из них.
    private void OnValidate()
    {
        // Бег не должен быть медленнее ходьбы
        if (_runSpeed < _walkSpeed)
        {
            _runSpeed = _walkSpeed;
        }

        // Дальность в темноте не должна превышать обычную
        if (_visionRangeInDarkness > _visionRange)
        {
            _visionRangeInDarkness = _visionRange;
        }

        // Замедление от урона не должно ускорять зомби
        if (_damageSlowMultiplier > 1f)
        {
            _damageSlowMultiplier = 1f;
        }
    }
}