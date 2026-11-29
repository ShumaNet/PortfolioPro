using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class Shooter : MonoBehaviour
{
    [Header("Shooter Setup")]
    [SerializeField] private Transform barrelPivot;
    [SerializeField] private Transform muzzlePoint;
    [SerializeField] private Transform nextBubblePoint;
    [SerializeField] private BubblePool bubblePool;
    [SerializeField] private GridManager gridManager;

    [Header("Shot Settings")]
    [SerializeField] private float bubbleSpeed = 10f;
    [SerializeField] private float spawnDelay = 0.3f;

    [Header("Aim Settings")]
    [SerializeField] private float minAngle = 15f;
    [SerializeField] private float maxAngle = 165f;

    private Camera mainCamera;
    private Bubble currentBubble;
    private Bubble nextBubble;

    private bool isSwappingBubbles;

    private void Awake()
    {
        mainCamera = Camera.main;

        if (barrelPivot == null)
            Debug.LogError("Shooter: Barrel Pivot is not assigned.", this);

        if (muzzlePoint == null)
            Debug.LogError("Shooter: Muzzle Point is not assigned.", this);

        if (nextBubblePoint == null)
            Debug.LogError("Shooter: Next Bubble Point is not assigned.", this);

        if (bubblePool == null)
            Debug.LogError("Shooter: Bubble Pool is not assigned.", this);

        if (gridManager == null)
        {
            gridManager = FindObjectOfType<GridManager>();

            if (gridManager == null)
                Debug.LogError("Shooter: GridManager is not assigned and could not be found.", this);
        }

        if (mainCamera == null)
            Debug.LogError("Shooter: Main Camera was not found.", this);
    }

    private void Start()
    {
        SpawnCurrentBubble();
        SpawnNextBubble();
    }

    private void Update()
    {
        if (barrelPivot == null || mainCamera == null)
            return;

        if (gridManager != null && gridManager.IsGameOver)
            return;

        if (TryGetAimScreenPosition(out Vector2 screenPosition))
            AimAtScreenPosition(screenPosition);

        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
            Shoot();
        }
    }

    private bool TryGetAimScreenPosition(out Vector2 screenPosition)
    {
        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.isPressed)
        {
            screenPosition =
                Touchscreen.current.primaryTouch.position.ReadValue();

            return true;
        }

        if (Mouse.current != null)
        {
            screenPosition = Mouse.current.position.ReadValue();
            return true;
        }

        screenPosition = default;
        return false;
    }

    private void AimAtScreenPosition(Vector2 screenPosition)
    {
        Vector3 screenPosition3D = new Vector3(
            screenPosition.x,
            screenPosition.y,
            -mainCamera.transform.position.z
        );

        Vector3 worldPosition =
            mainCamera.ScreenToWorldPoint(screenPosition3D);

        Vector2 direction = worldPosition - barrelPivot.position;

        if (direction.sqrMagnitude < 0.001f)
            return;

        float angle = Mathf.Atan2(direction.y, direction.x)
            * Mathf.Rad2Deg;

        angle = Mathf.Clamp(angle, minAngle, maxAngle);

        barrelPivot.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void SpawnCurrentBubble()
    {
        if (bubblePool == null || muzzlePoint == null)
            return;

        currentBubble = bubblePool.GetBubble();

        if (currentBubble == null)
            return;

        currentBubble.transform.position = muzzlePoint.position;
        currentBubble.transform.rotation = Quaternion.identity;
        currentBubble.FreezeInMuzzle();
    }

    private void SpawnNextBubble()
    {
        if (bubblePool == null || nextBubblePoint == null)
            return;

        nextBubble = bubblePool.GetBubble();

        if (nextBubble == null)
            return;

        nextBubble.transform.position = nextBubblePoint.position;
        nextBubble.transform.rotation = Quaternion.identity;
        nextBubble.FreezeInMuzzle();
    }

    private void Shoot()
    {
        if (isSwappingBubbles ||
            currentBubble == null ||
            nextBubble == null)
        {
            return;
        }

        Vector2 direction = barrelPivot.right;
        Debug.Log($"Shot direction: {direction}");
        currentBubble.Launch(direction, bubbleSpeed);
        Debug.Log($"Velocity after Launch: {currentBubble.GetComponent<Rigidbody2D>().velocity}");

        if (gridManager != null)
            gridManager.NotifyShotFired();

        StartCoroutine(SwapBubbleWithDelay());
    }

    private IEnumerator SwapBubbleWithDelay()
    {
        isSwappingBubbles = true;

        yield return new WaitForSeconds(spawnDelay);

        currentBubble = nextBubble;
        nextBubble = null;

        currentBubble.transform.position = muzzlePoint.position;
        currentBubble.transform.rotation = Quaternion.identity;
        currentBubble.FreezeInMuzzle();

        SpawnNextBubble();

        isSwappingBubbles = false;
    }
}