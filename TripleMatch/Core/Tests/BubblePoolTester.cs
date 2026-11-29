
using UnityEngine;
using UnityEngine.InputSystem;

public class BubblePoolTester : MonoBehaviour
{
    [SerializeField] private BubblePool bubblePool;

    private void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            if (bubblePool == null)
            {
                Debug.LogError("BubblePoolTester: BubblePool is not assigned.");
                return;
            }

            Bubble bubble = bubblePool.GetBubble();

            if (bubble != null)
            {
                bubble.transform.position = Vector3.zero;
                Debug.Log($"Spawned bubble: {bubble.BubbleColor}");
            }
        }
    }
}
