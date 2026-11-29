
using UnityEngine;

public interface IZombieInteractableDoor
{
    bool IsOpen { get; }
    bool IsLocked { get; }

    bool TryOpen(float openDuration);
}

[DisallowMultipleComponent]
public sealed class ZombieDoorInteraction : MonoBehaviour
{
    [Header("Interaction")]
    [SerializeField, Min(0.1f)] private float _interactionDistance = 1.5f;
    [SerializeField, Min(0f)] private float _interactionCooldown = 1f;

    private Zombie _zombie;

    private float _nextInteractionTime;
    private bool _isInitialized;

    public bool IsInitialized => _isInitialized;

    public bool CanOpenDoors =>
        _isInitialized && _zombie.Config.CanOpenDoors;

    public void Initialize()
    {
        if (_isInitialized)
        {
            Debug.LogWarning(
                "ZombieDoorInteraction: Already initialized.", this);
            return;
        }

        if (!TryGetComponent(out _zombie) || !_zombie.IsInitialized)
        {
            Debug.LogError(
                "ZombieDoorInteraction: Zombie must be initialized first.",
                this);
            return;
        }

        _isInitialized = true;
    }

    public bool TryOpenDoor(IZombieInteractableDoor door)
    {
        if (!_isInitialized)
        {
            Debug.LogWarning(
                "ZombieDoorInteraction: Component is not initialized.", this);
            return false;
        }

        if (!CanOpenDoors)
        {
            return false;
        }

        if (door == null || door.IsOpen || door.IsLocked)
        {
            return false;
        }

        if (Time.time < _nextInteractionTime)
        {
            return false;
        }

        if (!IsDoorWithinInteractionDistance(door))
        {
            return false;
        }

        float openDuration = Mathf.Max(
            0f,
            _zombie.Config.DoorOpenDuration);

        bool opened = door.TryOpen(openDuration);

        if (!opened)
        {
            return false;
        }

        _nextInteractionTime = Time.time + _interactionCooldown;

        return true;
    }

    private bool IsDoorWithinInteractionDistance(
        IZombieInteractableDoor door)
    {
        if (door is not Component doorComponent)
        {
            return false;
        }

        float distanceSquared =
            (doorComponent.transform.position - transform.position).sqrMagnitude;

        return distanceSquared <=
               _interactionDistance * _interactionDistance;
    }

    private void OnValidate()
    {
        _interactionDistance = Mathf.Max(0.1f, _interactionDistance);
        _interactionCooldown = Mathf.Max(0f, _interactionCooldown);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, _interactionDistance);
    }
}
