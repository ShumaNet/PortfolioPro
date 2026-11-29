using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Управляет автоматическим опусканием поля по выстрелам.
/// После каждого выстрела ждёт, пока шар не разрешится
/// (закрепится в сетке или вернётся в пул), затем считает
/// выстрел. При достижении порога — сдвиг.
/// Если игрок стреляет быстрее, чем шары разрешаются,
/// выстрелы накапливаются в очереди и обрабатываются
/// по одному — ни один выстрел не теряется.
/// </summary>
public class AutoDropController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GridManager gridManager;

    [Header("Auto Drop Settings")]
    [SerializeField] private bool autoDropEnabled = true;

    [SerializeField] private int initialShotsPerDrop = 30;
    [SerializeField] private int minShotsPerDrop = 15;
    [SerializeField] private int decreaseAmount = 1;
    [SerializeField] private int decreaseEveryNDrops = 3;

    [Header("Shot Resolution Wait")]
    [Tooltip("Сколько ждать после выстрела, прежде чем считать его, " +
             "если GridManager.IsResolving уже false.")]
    [SerializeField] private float delayAfterShot = 0.3f;

    [Tooltip("Максимальное время ожидания, пока IsResolving станет false. " +
             "Если не стал — считаем выстрел принудительно.")]
    [SerializeField] private float maxWaitForResolution = 3f;

    [Header("Minimum Fill")]
    [SerializeField] private int minFilledRows = 4;
    [SerializeField] private int maxFilledRows = 6;

    [Header("Debug")]
    [SerializeField] private bool logEachDrop = true;

    private int shotsSinceLastDrop;
    private int dropsSinceLastDecrease;
    private int currentShotsPerDrop;
    private bool isGameOver;

    private readonly Queue<int> pendingShots = new Queue<int>();
    private Coroutine processingCoroutine;

    public bool IsGameOver => isGameOver;
    public int CurrentShotsPerDrop => currentShotsPerDrop;
    public int ShotsSinceLastDrop => shotsSinceLastDrop;

    private void Awake()
    {
        if (gridManager == null)
            gridManager = FindObjectOfType<GridManager>();

        if (gridManager == null)
        {
            Debug.LogError(
                "AutoDropController: gridManager is not assigned and could not be found.",
                this
            );
            return;
        }

        currentShotsPerDrop = initialShotsPerDrop;
    }

    private void OnEnable()
    {
        if (gridManager != null)
        {
            gridManager.ShotFired += HandleShotFired;
            gridManager.GridChanged += HandleGridChanged;
        }
    }

    private void OnDisable()
    {
        if (gridManager != null)
        {
            gridManager.ShotFired -= HandleShotFired;
            gridManager.GridChanged -= HandleGridChanged;
        }

        if (processingCoroutine != null)
        {
            StopCoroutine(processingCoroutine);
            processingCoroutine = null;
        }

        pendingShots.Clear();
    }

    private void HandleShotFired()
    {
        if (!autoDropEnabled || isGameOver)
            return;

        pendingShots.Enqueue(1);

        if (processingCoroutine == null)
        {
            processingCoroutine = StartCoroutine(ProcessPendingShots());
        }
    }

    private IEnumerator ProcessPendingShots()
    {
        while (pendingShots.Count > 0)
        {
            pendingShots.Dequeue();

            float waited = 0f;
            while (waited < delayAfterShot)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            float resolutionWait = 0f;
            while (gridManager.IsResolving &&
                   resolutionWait < maxWaitForResolution)
            {
                resolutionWait += Time.deltaTime;
                yield return null;
            }

            if (gridManager.IsResolving)
            {
                Debug.LogWarning(
                    $"AutoDropController: IsResolving did not become false " +
                    $"within {maxWaitForResolution}s. Counting shot anyway.",
                    this
                );
            }

            shotsSinceLastDrop++;

            if (shotsSinceLastDrop >= currentShotsPerDrop)
            {
                shotsSinceLastDrop = 0;
                PerformDrop();

                if (isGameOver)
                    break;
            }

            yield return null;
        }

        processingCoroutine = null;
    }

    private void HandleGridChanged()
    {
        if (isGameOver)
            return;

        EnsureMinimumFill();
    }

    private void PerformDrop()
    {
        if (gridManager == null)
            return;

        gridManager.ShiftRowsDownAndSpawnTop();

        dropsSinceLastDecrease++;

        if (logEachDrop)
        {
            Debug.Log(
                $"AutoDropController: drop #{dropsSinceLastDecrease}, " +
                $"currentShotsPerDrop={currentShotsPerDrop}.",
                this
            );
        }

        TryDecreaseInterval();

        if (gridManager.IsGameOver)
        {
            isGameOver = true;
            Debug.Log(
                "AutoDropController: game over, stopping auto drop.",
                this
            );
        }
    }

    private void TryDecreaseInterval()
    {
        if (decreaseAmount <= 0 || decreaseEveryNDrops <= 0)
            return;

        if (currentShotsPerDrop <= minShotsPerDrop)
            return;

        if (dropsSinceLastDecrease < decreaseEveryNDrops)
            return;

        dropsSinceLastDecrease = 0;

        currentShotsPerDrop -= decreaseAmount;

        if (currentShotsPerDrop < minShotsPerDrop)
            currentShotsPerDrop = minShotsPerDrop;

        if (logEachDrop)
        {
            Debug.Log(
                $"AutoDropController: interval decreased to " +
                $"currentShotsPerDrop={currentShotsPerDrop}.",
                this
            );
        }
    }

    private void EnsureMinimumFill()
    {
        if (gridManager == null)
            return;

        if (minFilledRows <= 0)
            return;

        int before = gridManager.GetFilledTopRowsCount();

        int added = gridManager.EnsureMinimumFilledRows(
            minFilledRows,
            maxFilledRows
        );

        if (added > 0 && logEachDrop)
        {
            int after = gridManager.GetFilledTopRowsCount();

            Debug.Log(
                $"AutoDropController: filled rows {before} -> {after} " +
                $"(added {added}, range [{minFilledRows}, {maxFilledRows}]).",
                this
            );
        }
    }

    public void ResetController()
    {
        shotsSinceLastDrop = 0;
        dropsSinceLastDecrease = 0;
        currentShotsPerDrop = initialShotsPerDrop;
        isGameOver = false;

        pendingShots.Clear();

        if (processingCoroutine != null)
        {
            StopCoroutine(processingCoroutine);
            processingCoroutine = null;
        }
    }
}