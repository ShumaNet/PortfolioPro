using System.Collections;
using UnityEngine;

public class Bubble : MonoBehaviour
{
    [Header("Bubble Settings")]
    [SerializeField] private BubbleColor bubbleColor;

    [Header("Visual Components")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Fall Safety")]
    [Tooltip("Если падающий шар ушёл ниже этой Y-координаты, " +
             "он принудительно возвращается в пул (страховка, " +
             "если FallZone не сработала).")]
    [SerializeField] private float fallbackY = -20f;

    [Header("Fall Return")]
    [Tooltip("Задержка перед возвратом в пул, если шар попал в FallZone.")]
    [SerializeField] private float fallReturnDelay = 3f;

    [SerializeField] Rigidbody2D rb;

    private Collider2D bubbleCollider;

    private Cell currentCell;
    private GridManager gridManager;
    private BubblePool bubblePool;
    private bool isFalling;
    private bool isScheduledForReturn;

    public BubbleColor BubbleColor => bubbleColor;
    public void SetGridManager(GridManager manager) => gridManager = manager;
    public void SetBubblePool(BubblePool pool) => bubblePool = pool;

    public Cell CurrentCell() => currentCell;

    public void SetCurrentCell(Cell cell)
    {
        currentCell = cell;
    }

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (bubbleCollider == null)
            bubbleCollider = GetComponent<Collider2D>();

        if (spriteRenderer == null)
        {
            spriteRenderer =
                GetComponentInChildren<SpriteRenderer>(true);
        }

        if (spriteRenderer == null)
        {
            Debug.LogError(
                "Bubble: SpriteRenderer was not found.",
                this
            );
        }
    }

    private void Update()
    {
        if (!isFalling)
            return;

        if (transform.position.y < fallbackY)
        {
            Debug.LogWarning(
                $"Bubble {name}: fell below fallbackY={fallbackY}, " +
                $"returning to pool directly.",
                this
            );
            ReturnToPool();
        }
    }

    public void FreezeInCell()
    {
        isFalling = false;
        isScheduledForReturn = false;

        if (bubbleCollider != null)
            bubbleCollider.enabled = true;

        if (rb == null)
            return;

        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.gravityScale = 0f;
        rb.bodyType = RigidbodyType2D.Kinematic;
    }

    public void FreezeInMuzzle()
    {
        isFalling = false;
        isScheduledForReturn = false;

        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.gravityScale = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        if (bubbleCollider != null)
            bubbleCollider.enabled = false;
    }

    public void ResetForPool()
    {
        isFalling = false;
        isScheduledForReturn = false;
        currentCell = null;

        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.gravityScale = 0f;
            rb.bodyType = RigidbodyType2D.Dynamic;
        }

        if (bubbleCollider != null)
            bubbleCollider.enabled = true;
    }

    public void DetachAndFall()
    {
        isFalling = true;
        isScheduledForReturn = false;
        currentCell = null;

        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 1f;
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        if (bubbleCollider != null)
            bubbleCollider.enabled = false;
    }

    public void SchedulePoolReturn(float delay)
    {
        if (isScheduledForReturn)
            return;

        if (bubblePool == null)
        {
            Debug.LogError(
                $"Bubble {name}: bubblePool is null, cannot schedule return.",
                this
            );
            return;
        }

        isScheduledForReturn = true;
        StartCoroutine(ReturnToPoolAfterDelay(delay));
    }

    private IEnumerator ReturnToPoolAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (!gameObject.activeInHierarchy)
            yield break;

        ReturnToPool();
    }

    public void ReturnToPool()
    {
        if (bubblePool == null)
        {
            Debug.LogError(
                "Bubble: bubblePool is null, cannot return to pool.",
                this
            );
            gameObject.SetActive(false);
            return;
        }

        bubblePool.ReturnBubble(this);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isFalling)
            return;

        if (currentCell != null)
            return;

        Bubble other = collision.gameObject.GetComponent<Bubble>();

        if (other != null)
        {
            Debug.Log(
                $"Bubble {name}: hit another bubble ({other.name}).",
                this
            );

            TryAttachToGrid();
            return;
        }

        if (collision.gameObject.CompareTag("Wall"))
        {
            Debug.Log(
                $"Bubble {name}: hit a wall.",
                this
            );
        }
    }

    private void TryAttachToGrid()
    {
        if (gridManager == null)
        {
            Debug.LogError(
                "Bubble: gridManager is null, cannot attach.",
                this
            );
            return;
        }

        Cell target = gridManager.FindNearestValidCell(
            transform.position
        );

        if (target == null)
        {
            Debug.LogWarning(
                "Bubble: no free cell nearby, returning to pool.",
                this
            );
            gridManager.NotifyShotResolvedWithoutAttach();
            ReturnToPool();
            return;
        }

        if (!gridManager.AttachBubbleToCell(this, target.X, target.Y))
        {
            Debug.LogWarning(
                "Bubble: AttachBubbleToCell failed, returning to pool.",
                this
            );
            gridManager.NotifyShotResolvedWithoutAttach();
            ReturnToPool();
            return;
        }

        gridManager.ResolveMatches(currentCell);
    }

    public void Launch(Vector2 direction, float speed)
    {
        isFalling = false;
        isScheduledForReturn = false;

        if (rb == null)
        {
            Debug.LogError(
                "Bubble: Rigidbody2D is not assigned.",
                this
            );
            return;
        }

        if (bubbleCollider != null)
            bubbleCollider.enabled = true;

        rb.gravityScale = 0f;
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.velocity = direction.normalized * speed;
    }

    public void SetBubbleColor(BubbleColor color)
    {
        bubbleColor = color;

        if (spriteRenderer == null)
        {
            spriteRenderer =
                GetComponentInChildren<SpriteRenderer>(true);
        }

        if (spriteRenderer == null)
        {
            Debug.LogError(
                $"Bubble {name}: SpriteRenderer not found!",
                this
            );
            return;
        }

        Color visualColor = GetUnityColor(color);
        spriteRenderer.color = visualColor;

        Debug.Log(
            $"Bubble: enum={bubbleColor}, " +
            $"SpriteRenderer color={spriteRenderer.color}",
            this
        );
    }

    private Color GetUnityColor(BubbleColor color)
    {
        switch (color)
        {
            case BubbleColor.Red:
                return Color.red;

            case BubbleColor.Green:
                return Color.green;

            case BubbleColor.Blue:
                return Color.blue;

            case BubbleColor.Yellow:
                return Color.yellow;

            case BubbleColor.Purple:
                return new Color(0.6f, 0.2f, 0.9f);

            case BubbleColor.Orange:
                return new Color(1f, 0.5f, 0f);

            default:
                return Color.white;
        }
    }
}

public enum BubbleColor
{
    Red,
    Green,
    Blue,
    Yellow,
    Purple,
    Orange
}