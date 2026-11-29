
using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ZombieGroupAlert : MonoBehaviour
{
    [Header("Detection")]
    [SerializeField, Min(0f)] private float _lineOfSightHeight = 1f;

    [Header("Obstacles")]
    [SerializeField] private LayerMask _obstacleMask;

    private Zombie _zombie;
    private ZombieVision _vision;

    private bool _isInitialized;
    private bool _isSubscribed;

    public bool IsInitialized => _isInitialized;

    public event Action<Vector3> OnGroupAlertReceived;

    public void Initialize()
    {
        if (_isInitialized)
        {
            Debug.LogWarning(
                "ZombieGroupAlert: Already initialized.", this);
            return;
        }

        if (!TryGetComponent(out _zombie) ||
            !_zombie.IsInitialized)
        {
            Debug.LogError(
                "ZombieGroupAlert: Zombie must be initialized first.", this);
            return;
        }

        if (!TryGetComponent(out _vision) ||
            !_vision.IsInitialized)
        {
            Debug.LogError(
                "ZombieGroupAlert: ZombieVision must be initialized first.",
                this);
            return;
        }

        _isInitialized = true;

        TrySubscribe();
    }

    private void OnEnable()
    {
        TrySubscribe();
    }

    private void TrySubscribe()
    {
        if (!_isInitialized ||
            !isActiveAndEnabled ||
            _isSubscribed)
        {
            return;
        }

        _vision.OnPlayerDetected += HandlePlayerDetected;

        _isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (!_isSubscribed)
        {
            return;
        }

        _vision.OnPlayerDetected -= HandlePlayerDetected;

        _isSubscribed = false;
    }

    private void HandlePlayerDetected(Vector3 playerPosition)
    {
        if (!CanSendAlert())
        {
            return;
        }

        ZombieGroupAlert[] nearbyZombies =
            FindObjectsByType<ZombieGroupAlert>(
                FindObjectsSortMode.None);

        float alertRadius = _zombie.Config.GroupAlertRadius;
        float alertRadiusSquared = alertRadius * alertRadius;

        Vector3 senderPosition = GetAlertPosition();

        for (int i = 0; i < nearbyZombies.Length; i++)
        {
            ZombieGroupAlert receiver = nearbyZombies[i];

            if (receiver == null || receiver == this)
            {
                continue;
            }

            if (!receiver.CanReceiveAlert())
            {
                continue;
            }

            Vector3 receiverPosition = receiver.GetAlertPosition();

            float distanceSquared =
                (receiverPosition - senderPosition).sqrMagnitude;

            if (distanceSquared > alertRadiusSquared)
            {
                continue;
            }

            if (!HasClearLineOfSight(senderPosition, receiverPosition))
            {
                continue;
            }

            receiver.ReceiveAlert(playerPosition);
        }
    }

    private bool CanSendAlert()
    {
        return _isInitialized &&
               _zombie != null &&
               _zombie.IsInitialized &&
               _zombie.Config.CanParticipateInGroupAlert;
    }

    private bool CanReceiveAlert()
    {
        return isActiveAndEnabled &&
               _isInitialized &&
               _zombie != null &&
               _zombie.IsInitialized &&
               _zombie.Config.CanParticipateInGroupAlert;
    }

    private void ReceiveAlert(Vector3 playerPosition)
    {
        if (!CanReceiveAlert())
        {
            return;
        }

        OnGroupAlertReceived?.Invoke(playerPosition);
    }

    private Vector3 GetAlertPosition()
    {
        return transform.position +
               Vector3.up * _lineOfSightHeight;
    }

    private bool HasClearLineOfSight(
        Vector3 senderPosition,
        Vector3 receiverPosition)
    {
        Vector3 direction = receiverPosition - senderPosition;
        float distance = direction.magnitude;

        if (distance <= 0.001f)
        {
            return true;
        }

        return !Physics.Raycast(
            senderPosition,
            direction.normalized,
            distance,
            _obstacleMask,
            QueryTriggerInteraction.Ignore);
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void OnValidate()
    {
        _lineOfSightHeight = Mathf.Max(0f, _lineOfSightHeight);
    }
}
