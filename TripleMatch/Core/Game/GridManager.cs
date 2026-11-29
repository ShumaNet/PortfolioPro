using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class GridManager : MonoBehaviour
{
    [SerializeField] private int columns = 8;
    [SerializeField] private int rows = 14;
    [SerializeField] private float bubbleDiameter = 1f;
    [SerializeField] private float spacingMultiplier = 1f;
    [SerializeField] private Vector3 gridOrigin;
    [SerializeField] private GridTestSpawner gridTestSpawner;

    [SerializeField] private BubblePool bubblePool;
    [SerializeField] private ColorAvailability colorAvailability;

    [Header("Color Progression")]
    [Tooltip("Каждые N сдвигов добавлять новый цвет. 0 = выключено.")]
    [SerializeField] private int addColorEveryNDrops = 0;

    private Cell[,] cells;
    private int dropsSinceLastColor;

    private float CellSpacing => bubbleDiameter * spacingMultiplier;

    public event System.Action ShotFired;
    public event System.Action GridChanged;
    public bool IsGameOver { get; private set; }
    public bool IsResolving { get; private set; }

    private void Start()
    {
        cells = new Cell[columns, rows];
        InitializeGrid();

        if (colorAvailability == null)
            colorAvailability = FindObjectOfType<ColorAvailability>();

        if (gridTestSpawner != null)
        {
            gridTestSpawner.FillTopRows();
        }
        else
        {
            Debug.LogError(
                "GridManager: GridTestSpawner is not assigned.",
                this
            );
        }
    }

    private void InitializeGrid()
    {
        for (int x = 0; x < columns; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                cells[x, y] = new Cell(x, y);
            }
        }
    }

    public bool AttachBubbleToCell(Bubble bubble, int col, int row)
    {
        if (bubble == null)
            return false;

        if (bubble.CurrentCell() != null)
        {
            Debug.LogWarning(
                "Bubble is already attached to a cell."
            );
            return false;
        }

        Cell cell = GetCell(col, row);

        if (cell == null)
            return false;

        if (!SetOccupant(col, row, bubble))
            return false;

        bubble.SetCurrentCell(cell);
        bubble.transform.position = GetWorldPosition(col, row);

        bubble.FreezeInCell();

        return true;
    }

    public Cell GetNearestCell(Vector3 worldPosition)
    {
        Vector3 localPosition = worldPosition - gridOrigin;

        float spacing = CellSpacing;
        float rowHeight = Mathf.Sqrt(3f) / 2f * spacing;

        int row = rows - 1 - Mathf.RoundToInt(
            localPosition.y / rowHeight
        );

        float x = localPosition.x;

        if (row % 2 != 0)
            x -= spacing / 2f;

        int col = Mathf.RoundToInt(x / spacing);

        return GetCell(col, row);
    }

    private Vector3 GetWorldPosition(int col, int row)
    {
        float spacing = CellSpacing;

        float x = col * spacing;

        float y = (rows - 1 - row) *
                  (Mathf.Sqrt(3f) / 2f * spacing);

        if (row % 2 != 0)
            x += spacing / 2f;

        return new Vector3(x, y, 0f) + gridOrigin;
    }

    public Cell GetCell(int x, int y)
    {
        if (cells == null)
            return null;

        if (x >= 0 && x < columns &&
            y >= 0 && y < rows)
        {
            return cells[x, y];
        }

        return null;
    }

    public bool SetOccupant(int x, int y, Bubble occupant)
    {
        if (occupant == null)
            return false;

        Cell cell = GetCell(x, y);

        if (cell == null)
            return false;

        if (cell.Occupant != null)
        {
            Debug.LogWarning(
                $"Cell ({x}, {y}) is already occupied."
            );
            return false;
        }

        cell.Occupant = occupant;

        return true;
    }

    public Bubble GetOccupant(int x, int y)
    {
        Cell cell = GetCell(x, y);

        if (cell == null)
            return null;

        return cell.Occupant;
    }

    public bool RemoveOccupant(int x, int y)
    {
        Cell cell = GetCell(x, y);

        if (cell == null)
            return false;

        if (cell.Occupant == null)
        {
            Debug.LogWarning(
                $"Cell ({x}, {y}) is already empty."
            );
            return false;
        }

        cell.Occupant = null;

        return true;
    }

    public bool ReleaseBubble(Bubble bubble)
    {
        if (bubble == null)
            return false;

        if (bubblePool == null)
        {
            Debug.LogError(
                "GridManager: BubblePool is not assigned."
            );
            return false;
        }

        Cell cell = bubble.CurrentCell();

        if (cell == null)
        {
            Debug.LogWarning(
                "Bubble is not attached to a cell."
            );
            return false;
        }

        Bubble occupant = GetOccupant(cell.X, cell.Y);

        if (occupant != bubble)
        {
            Debug.LogWarning(
                "Bubble and Grid occupancy do not match."
            );
            return false;
        }

        if (!RemoveOccupant(cell.X, cell.Y))
            return false;

        bubble.SetCurrentCell(null);

        bubblePool.ReturnBubble(bubble);

        return true;
    }

    private Vector2Int[] GetNeighborCoordinates(int col, int row)
    {
        if (row % 2 == 0)
        {
            return new Vector2Int[]
            {
                new Vector2Int(col - 1, row),
                new Vector2Int(col + 1, row),
                new Vector2Int(col - 1, row + 1),
                new Vector2Int(col, row + 1),
                new Vector2Int(col - 1, row - 1),
                new Vector2Int(col, row - 1)
            };
        }

        return new Vector2Int[]
        {
            new Vector2Int(col - 1, row),
            new Vector2Int(col + 1, row),
            new Vector2Int(col, row + 1),
            new Vector2Int(col + 1, row + 1),
            new Vector2Int(col, row - 1),
            new Vector2Int(col + 1, row - 1)
        };
    }

    public Cell FindNearestValidCell(Vector3 worldPosition)
    {
        Cell nearestCell = GetNearestCell(worldPosition);

        if (nearestCell == null)
            return null;

        if (nearestCell.Occupant == null)
            return nearestCell;

        Vector2Int[] neighbors =
            GetNeighborCoordinates(nearestCell.X, nearestCell.Y);

        Cell bestCell = null;
        float bestDistance = float.MaxValue;

        foreach (Vector2Int coordinate in neighbors)
        {
            Cell cell = GetCell(
                coordinate.x,
                coordinate.y
            );

            if (cell == null)
                continue;

            if (cell.Occupant != null)
                continue;

            Vector3 cellWorldPosition =
                GetWorldPosition(coordinate.x, coordinate.y);

            float distance = Vector3.Distance(
                worldPosition,
                cellWorldPosition
            );

            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestCell = cell;
            }
        }

        return bestCell;
    }

    public void ResolveMatches(Cell origin)
    {
        if (origin == null || origin.Occupant == null)
        {
            IsResolving = false;
            return;
        }

        BubbleColor targetColor = origin.Occupant.BubbleColor;

        List<Cell> cluster = CollectCluster(origin, targetColor);

        if (cluster.Count < 3)
        {
            IsResolving = false;
            GridChanged?.Invoke();
            return;
        }

        Debug.Log(
            $"GridManager: cluster of {cluster.Count} bubbles " +
            $"({targetColor}) — removing.",
            this
        );

        foreach (Cell cell in cluster)
        {
            Bubble bubble = cell.Occupant;

            if (bubble == null)
                continue;

            RemoveOccupant(cell.X, cell.Y);
            bubble.SetCurrentCell(null);
            bubble.DetachAndFall();
        }

        DropUnsupportedBubbles();

        IsResolving = false;

        GridChanged?.Invoke();
    }

    private List<Cell> CollectCluster(
        Cell startCell,
        BubbleColor targetColor)
    {
        List<Cell> result = new List<Cell>();
        HashSet<Cell> visited = new HashSet<Cell>();
        Queue<Cell> queue = new Queue<Cell>();

        queue.Enqueue(startCell);
        visited.Add(startCell);

        while (queue.Count > 0)
        {
            Cell current = queue.Dequeue();
            result.Add(current);

            Vector2Int[] neighbors =
                GetNeighborCoordinates(current.X, current.Y);

            foreach (Vector2Int coordinate in neighbors)
            {
                Cell neighbor = GetCell(coordinate.x, coordinate.y);

                if (neighbor == null)
                    continue;

                if (visited.Contains(neighbor))
                    continue;

                if (neighbor.Occupant == null)
                    continue;

                if (neighbor.Occupant.BubbleColor != targetColor)
                    continue;

                visited.Add(neighbor);
                queue.Enqueue(neighbor);
            }
        }

        return result;
    }

    public void DropUnsupportedBubbles()
    {
        if (cells == null)
            return;

        HashSet<Cell> supported = CollectSupportedCells();

        int dropped = 0;

        for (int x = 0; x < columns; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                Cell cell = cells[x, y];

                if (cell.Occupant == null)
                    continue;

                if (supported.Contains(cell))
                    continue;

                Bubble bubble = cell.Occupant;

                RemoveOccupant(cell.X, cell.Y);
                bubble.SetCurrentCell(null);
                bubble.DetachAndFall();

                dropped++;
            }
        }

        if (dropped > 0)
        {
            Debug.Log(
                $"GridManager: dropped {dropped} unsupported bubbles.",
                this
            );
        }
    }

    private HashSet<Cell> CollectSupportedCells()
    {
        HashSet<Cell> supported = new HashSet<Cell>();
        Queue<Cell> queue = new Queue<Cell>();

        int topRow = 0;

        for (int x = 0; x < columns; x++)
        {
            Cell cell = cells[x, topRow];

            if (cell.Occupant == null)
                continue;

            if (supported.Contains(cell))
                continue;

            supported.Add(cell);
            queue.Enqueue(cell);
        }

        while (queue.Count > 0)
        {
            Cell current = queue.Dequeue();

            Vector2Int[] neighbors =
                GetNeighborCoordinates(current.X, current.Y);

            foreach (Vector2Int coordinate in neighbors)
            {
                Cell neighbor = GetCell(coordinate.x, coordinate.y);

                if (neighbor == null)
                    continue;

                if (neighbor.Occupant == null)
                    continue;

                if (supported.Contains(neighbor))
                    continue;

                supported.Add(neighbor);
                queue.Enqueue(neighbor);
            }
        }

        return supported;
    }

    public void NotifyShotFired()
    {
        IsResolving = true;
        ShotFired?.Invoke();
    }

    public void NotifyShotResolvedWithoutAttach()
    {
        if (IsResolving)
            IsResolving = false;
    }

    [ContextMenu("Shift Rows Down And Spawn Top")]
    public void ShiftRowsDownAndSpawnTop()
    {
        if (cells == null)
        {
            Debug.LogError(
                "GridManager: cells is null, cannot shift.",
                this
            );
            return;
        }

        for (int row = rows - 1; row >= 1; row--)
        {
            for (int col = 0; col < columns; col++)
            {
                Cell from = cells[col, row - 1];
                Cell to = cells[col, row];

                if (to.Occupant != null)
                {
                    Bubble lost = to.Occupant;
                    to.Occupant = null;
                    lost.SetCurrentCell(null);
                    if (bubblePool != null)
                        bubblePool.ReturnBubble(lost);
                }

                to.Occupant = from.Occupant;
                from.Occupant = null;

                if (to.Occupant != null)
                {
                    to.Occupant.SetCurrentCell(to);
                    to.Occupant.transform.position =
                        GetWorldPosition(col, row);
                    to.Occupant.FreezeInCell();
                }
            }
        }

        SpawnTopRow();
        TryAddNewColor();
        CheckGameOver();

        GridChanged?.Invoke();
    }

    private void SpawnTopRow()
    {
        if (colorAvailability == null || bubblePool == null)
        {
            Debug.LogError(
                "GridManager: colorAvailability or bubblePool is null, cannot spawn top row.",
                this
            );
            return;
        }

        int row = 0;
        int spawned = 0;

        for (int col = 0; col < columns; col++)
        {
            Cell cell = cells[col, row];

            if (cell.Occupant != null)
                continue;

            if (!colorAvailability.TryGetRandomColor(out BubbleColor color))
                continue;

            Bubble bubble = bubblePool.GetBubble();

            if (bubble == null)
                continue;

            bubble.SetBubbleColor(color);

            if (!AttachBubbleToCell(bubble, col, row))
            {
                bubblePool.ReturnBubble(bubble);
                continue;
            }

            spawned++;
        }

        Debug.Log(
            $"GridManager: new top row spawned ({spawned} bubbles).",
            this
        );
    }

    private void TryAddNewColor()
    {
        if (addColorEveryNDrops <= 0)
            return;

        if (colorAvailability == null)
            return;

        dropsSinceLastColor++;

        if (dropsSinceLastColor < addColorEveryNDrops)
            return;

        dropsSinceLastColor = 0;

        if (colorAvailability.AddNextColor())
        {
            Debug.Log(
                $"GridManager: new color added. " +
                $"Total colors: {colorAvailability.AvaliableColorsCount}.",
                this
            );
        }
    }

    private void CheckGameOver()
    {
        if (IsGameOver)
            return;

        int bottomRow = rows - 1;

        for (int col = 0; col < columns; col++)
        {
            Cell cell = cells[col, bottomRow];

            if (cell.Occupant != null)
            {
                IsGameOver = true;

                Debug.LogWarning(
                    $"GridManager: GAME OVER — bubble reached bottom row " +
                    $"(col={col}, row={bottomRow}).",
                    this
                );

                return;
            }
        }
    }

    public int GetFilledTopRowsCount()
    {
        if (cells == null)
            return 0;

        int count = 0;

        for (int row = 0; row < rows; row++)
        {
            bool hasAny = false;

            for (int col = 0; col < columns; col++)
            {
                if (cells[col, row].Occupant != null)
                {
                    hasAny = true;
                    break;
                }
            }

            if (hasAny)
                count = row + 1;
            else
                break;
        }

        return count;
    }

    public int EnsureMinimumFilledRows(int minRows, int maxRows)
    {
        if (cells == null)
            return 0;

        if (bubblePool == null || colorAvailability == null)
        {
            Debug.LogError(
                "GridManager: bubblePool or colorAvailability is null, " +
                "cannot ensure minimum filled rows.",
                this
            );
            return 0;
        }

        if (minRows <= 0)
            return 0;

        if (minRows > rows)
            minRows = rows;

        if (maxRows < minRows)
            maxRows = minRows;

        if (maxRows > rows)
            maxRows = rows;

        int filledTopRows = GetFilledTopRowsCount();

        if (filledTopRows >= minRows)
            return 0;

        int targetRows = Random.Range(minRows, maxRows + 1);

        if (targetRows > rows)
            targetRows = rows;

        int added = 0;

        for (int row = 0; row < targetRows; row++)
        {
            for (int col = 0; col < columns; col++)
            {
                Cell cell = cells[col, row];

                if (cell.Occupant != null)
                    continue;

                if (!colorAvailability.TryGetRandomColor(out BubbleColor color))
                    continue;

                Bubble bubble = bubblePool.GetBubble();

                if (bubble == null)
                    continue;

                bubble.SetBubbleColor(color);

                if (!AttachBubbleToCell(bubble, col, row))
                {
                    bubblePool.ReturnBubble(bubble);
                    continue;
                }

                added++;
            }
        }

        if (added > 0)
        {
            Debug.Log(
                $"GridManager: ensured minimum filled rows. " +
                $"Was {filledTopRows}, target {targetRows}, added {added}.",
                this
            );

            GridChanged?.Invoke();
        }

        return added;
    }
}