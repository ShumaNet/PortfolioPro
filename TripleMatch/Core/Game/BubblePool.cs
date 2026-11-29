using System.Collections.Generic;
using UnityEngine;

public class BubblePool : MonoBehaviour
{
    [Header("Pool Settings")]
    [SerializeField] private Bubble bubblePrefab;
    [SerializeField] private int initialSize = 10;
    [SerializeField] private int maxSize = 200;
    [SerializeField] private Transform poolRoot;
    [SerializeField] private GridManager gridManager;

    [Header("Color Settings")]
    [SerializeField] private ColorAvailability colorAvailability;

    private readonly Queue<Bubble> availableBubbles = new Queue<Bubble>();

    public int TotalCreatedCount { get; private set; }

    private void Awake()
    {
        if (bubblePrefab == null)
        {
            Debug.LogError(
                "BubblePool: Bubble Prefab is not assigned.",
                this
            );
            return;
        }

        if (gridManager == null)
        {
            gridManager = FindObjectOfType<GridManager>();
            if (gridManager == null)
            {
                Debug.LogError(
                    "BubblePool: GridManager is not assigned and could not be found in the scene.",
                    this
                );
                return;
            }
        }

        if (colorAvailability == null)
        {
            Debug.LogError(
                "BubblePool: ColorAvailability is not assigned.",
                this
            );
            return;
        }

        for (int i = 0; i < initialSize; i++)
        {
            Bubble bubble = CreateBubble();
            if (bubble != null)
            {
                availableBubbles.Enqueue(bubble);
            }
        }
    }

    private Bubble CreateBubble()
    {
        if (TotalCreatedCount >= maxSize)
        {
            Debug.LogWarning(
                $"BubblePool: reached maxSize={maxSize}. Cannot create more bubbles.",
                this
            );
            return null;
        }

        Bubble bubble = Instantiate(bubblePrefab, poolRoot);
        bubble.gameObject.SetActive(false);
        TotalCreatedCount++;

        return bubble;
    }

    public Bubble GetBubble()
    {
        if (bubblePrefab == null || colorAvailability == null)
        {
            Debug.LogError(
                "BubblePool: Pool is not configured correctly.",
                this
            );
            return null;
        }

        Bubble bubble;

        if (availableBubbles.Count > 0)
        {
            bubble = availableBubbles.Dequeue();
        }
        else
        {
            bubble = CreateBubble();
        }

        if (bubble == null)
        {
            return null;
        }

        if (!colorAvailability.TryGetRandomColor(
                out BubbleColor color))
        {
            ReturnBubble(bubble);
            return null;
        }

        bubble.SetBubbleColor(color);
        bubble.SetGridManager(gridManager);
        bubble.SetBubblePool(this);

        bubble.transform.SetParent(null);

        bubble.gameObject.SetActive(true);

        return bubble;
    }

    public void ReturnBubble(Bubble bubble)
    {
        if (bubble == null)
        {
            return;
        }

        if (availableBubbles.Contains(bubble))
        {
            Debug.LogWarning(
                $"BubblePool: bubble {bubble.name}#{bubble.GetInstanceID()} " +
                $"is already in the pool. Ignoring double return.",
                this
            );
            return;
        }

        bubble.ResetForPool();

        bubble.gameObject.SetActive(false);
        bubble.transform.SetParent(poolRoot);

        availableBubbles.Enqueue(bubble);
    }
}