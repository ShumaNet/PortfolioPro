using UnityEngine;

/// <summary>
/// Триггер-зона под игровым полем. Когда падающий шар входит
/// в зону — запускается таймер (fallReturnDelay), после чего
/// шар возвращается в пул. Повторный вход того же шара
/// игнорируется (защита от двойного возврата в BubblePool).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class FallZone : MonoBehaviour
{
    [Tooltip("Задержка перед возвратом в пул, секунды.")]
    [SerializeField] private float fallReturnDelay = 3f;

    private void Reset()
    {
        // Вызывается в Editor при добавлении компонента:
        // сразу настраиваем коллайдер как триггер.
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
            col.isTrigger = true;
    }

    private void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col == null)
        {
            Debug.LogError(
                "FallZone: Collider2D is required.",
                this
            );
            return;
        }

        if (!col.isTrigger)
        {
            Debug.LogWarning(
                "FallZone: Collider2D should be a trigger. Setting isTrigger = true.",
                this
            );
            col.isTrigger = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Bubble bubble = other.GetComponent<Bubble>();
        if (bubble == null)
            return;

        // Только падающие шары (после DetachAndFall) попадают в пул.
        // Закреплённые в сетке сюда не попадут, но на всякий случай
        // проверим currentCell.
        if (bubble.CurrentCell() != null)
            return;

        bubble.SchedulePoolReturn(fallReturnDelay);
    }
}