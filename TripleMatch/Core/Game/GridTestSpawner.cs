using UnityEngine;

/// <summary>
/// ТЕСТОВЫЙ инструмент. Не часть игровой логики.
/// Заполняет верхние строки гекс-сетки шарами из пула.
/// Перевёрнутая сетка: row = 0 — визуальный верх.
/// Удалить после тестов TM-035.
/// </summary>
public class GridTestSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GridManager gridManager;
    [SerializeField] private BubblePool bubblePool;

    [Header("Test Fill Settings")]
    [SerializeField] private int columns = 8;
    [SerializeField] private int rows = 14;
    [SerializeField] private int fillRows = 3;

    [Range(0f, 1f)]
    [SerializeField] private float holeChance = 0.2f;

    [Header("Debug")]
    [SerializeField] private bool logEachPlacement = true;

    private void Awake()
    {
        Debug.Log("GridTestSpawner: Awake called.", this);

        if (gridManager == null)
            gridManager = FindObjectOfType<GridManager>();

        if (bubblePool == null)
            bubblePool = FindObjectOfType<BubblePool>();
    }

    private void Start()
    {
        Debug.Log("GridTestSpawner: Start called.", this);

        if (gridManager == null)
            Debug.LogError("GridTestSpawner: gridManager is NOT assigned.", this);

        if (bubblePool == null)
            Debug.LogError("GridTestSpawner: bubblePool is NOT assigned.", this);
    }

    [ContextMenu("Fill Top Rows")]
    public void FillTopRows()
    {
        Debug.Log("GridTestSpawner: FillTopRows ENTERED.", this);

        if (gridManager == null)
        {
            Debug.LogError("GridTestSpawner: gridManager is null. Abort.", this);
            return;
        }

        if (bubblePool == null)
        {
            Debug.LogError("GridTestSpawner: bubblePool is null. Abort.", this);
            return;
        }

        Cell probe = gridManager.GetCell(0, 0);
        if (probe == null)
        {
            Debug.LogError(
                "GridTestSpawner: gridManager.GetCell(0,0) == null. " +
                "Скорее всего, GridManager.Start() ещё не выполнился " +
                "или columns/rows в GridManager не совпадают с 8/14. Abort.",
                this
            );
            return;
        }

        Debug.Log(
            $"GridTestSpawner: probe cell (0,0) OK. " +
            $"occupied={probe.Occupant != null}.",
            this
        );

        // Перевёрнутая сетка: row = 0 — визуальный верх.
        // Заполняем row = 0 .. fillRows-1.
        int endRow = fillRows;
        if (endRow > rows) endRow = rows;

        Debug.Log(
            $"GridTestSpawner: filling rows 0..{endRow - 1} " +
            $"(fillRows={fillRows}, rows={rows}).",
            this
        );

        int placed = 0;
        int skippedOccupied = 0;
        int skippedHole = 0;
        int attachFailed = 0;

        for (int row = 0; row < endRow; row++)
        {
            for (int col = 0; col < columns; col++)
            {
                Cell cell = gridManager.GetCell(col, row);

                if (cell == null)
                {
                    Debug.LogWarning(
                        $"GridTestSpawner: GetCell({col},{row}) == null. " +
                        $"Проверь columns/rows в GridManager.",
                        this
                    );
                    continue;
                }

                if (cell.Occupant != null)
                {
                    skippedOccupied++;
                    continue;
                }

                if (Random.value < holeChance)
                {
                    skippedHole++;
                    continue;
                }

                Bubble bubble = bubblePool.GetBubble();

                if (bubble == null)
                {
                    Debug.LogError(
                        "GridTestSpawner: bubblePool.GetBubble() returned null. Abort.",
                        this
                    );
                    break;
                }

                bool ok = gridManager.AttachBubbleToCell(bubble, col, row);

                if (!ok)
                {
                    attachFailed++;
                    Debug.LogWarning(
                        $"GridTestSpawner: AttachBubbleToCell({col},{row}) " +
                        $"returned false. Bubble returned to pool.",
                        this
                    );
                    bubblePool.ReturnBubble(bubble);
                    continue;
                }

                placed++;

                if (logEachPlacement)
                {
                    Debug.Log(
                        $"GridTestSpawner: placed bubble at ({col},{row}). " +
                        $"world pos = {bubble.transform.position}, " +
                        $"active={bubble.gameObject.activeInHierarchy}, " +
                        $"spriteEnabled={bubble.GetComponentInChildren<SpriteRenderer>(true)?.enabled}.",
                        this
                    );
                }
            }
        }

        Debug.Log(
            $"GridTestSpawner: DONE. placed={placed}, " +
            $"skippedOccupied={skippedOccupied}, " +
            $"skippedHole={skippedHole}, " +
            $"attachFailed={attachFailed}.",
            this
        );
    }

    [ContextMenu("Clear All Bubbles")]
    public void ClearAllBubbles()
    {
        if (gridManager == null)
        {
            Debug.LogError("GridTestSpawner: gridManager is null. Abort.", this);
            return;
        }

        int removed = 0;

        for (int x = 0; x < columns; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                Bubble occupant = gridManager.GetOccupant(x, y);
                if (occupant == null)
                    continue;

                if (gridManager.ReleaseBubble(occupant))
                    removed++;
            }
        }

        Debug.Log($"GridTestSpawner: ClearAllBubbles removed={removed}.", this);
    }
}