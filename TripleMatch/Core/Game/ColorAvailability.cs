using System.Collections.Generic;
using UnityEngine;

public class ColorAvailability : MonoBehaviour
{
    [Tooltip("Порядок, в котором цвета добавляются в игру. " +
             "Первые N уже доступны, остальные добавляются " +
             "через AddNextColor().")]
    [SerializeField]
    private BubbleColor[] colorProgression =
    {
        BubbleColor.Red,
        BubbleColor.Green,
        BubbleColor.Blue,
        BubbleColor.Yellow,
        BubbleColor.Purple,
        BubbleColor.Orange
    };

    [Tooltip("Сколько цветов доступно на старте.")]
    [SerializeField] private int initialColorCount = 4;

    private readonly List<BubbleColor> availableColors =
        new List<BubbleColor>();

    private int nextColorIndex;

    public int AvaliableColorsCount => availableColors.Count;

    private void Awake()
    {
        if (initialColorCount < 1)
            initialColorCount = 1;

        if (initialColorCount > colorProgression.Length)
            initialColorCount = colorProgression.Length;

        availableColors.Clear();

        for (int i = 0; i < initialColorCount; i++)
        {
            BubbleColor color = colorProgression[i];

            if (!availableColors.Contains(color))
                availableColors.Add(color);
        }

        nextColorIndex = initialColorCount;

        Debug.Log(
            $"ColorAvailability: {availableColors.Count} colors available at start.",
            this
        );
    }

    public bool IsAvailable(BubbleColor color)
    {
        return availableColors.Contains(color);
    }

    public void SetAvalibleColors(params BubbleColor[] colors)
    {
        if (colors == null || colors.Length == 0)
        {
            Debug.LogWarning(
                "ColorAvailability: Color list cannot be empty.",
                this
            );
            return;
        }

        availableColors.Clear();

        foreach (BubbleColor color in colors)
        {
            if (!availableColors.Contains(color))
            {
                availableColors.Add(color);
            }
        }

        Debug.Log(
            $"ColorAvailability: {availableColors.Count} colors available.",
            this
        );
    }

    /// <summary>
    /// Добавляет следующий цвет из colorProgression.
    /// Если все цвета уже добавлены — возвращает false.
    /// </summary>
    public bool AddNextColor()
    {
        if (nextColorIndex >= colorProgression.Length)
        {
            Debug.Log(
                "ColorAvailability: all colors already available.",
                this
            );
            return false;
        }

        BubbleColor color = colorProgression[nextColorIndex];

        while (nextColorIndex < colorProgression.Length &&
               availableColors.Contains(color))
        {
            nextColorIndex++;
            if (nextColorIndex >= colorProgression.Length)
                return false;
            color = colorProgression[nextColorIndex];
        }

        if (nextColorIndex >= colorProgression.Length)
            return false;

        availableColors.Add(color);
        nextColorIndex++;

        Debug.Log(
            $"ColorAvailability: added color {color}. " +
            $"Total: {availableColors.Count}.",
            this
        );

        return true;
    }

    public bool TryGetRandomColor(out BubbleColor color)
    {
        if (availableColors.Count == 0)
        {
            color = default;

            Debug.LogWarning(
                "ColorAvailability: No colors are available.",
                this
            );

            return false;
        }

        int index = Random.Range(0, availableColors.Count);
        color = availableColors[index];

        return true;
    }
}