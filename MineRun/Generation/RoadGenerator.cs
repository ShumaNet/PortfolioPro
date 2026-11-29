using System.Collections.Generic;
using UnityEngine;

public class RoadGenerator : MonoBehaviour
{
    [Header("Готовые части дороги")]
    [SerializeField] private GameObject[] roadParts; // твои префабы частей дороги
    [SerializeField] StartoftheRace race;

    [Header("Начальная точка")]
    [SerializeField] private Transform startPoint;

    [Header("Точка присоединения следующей части")]
    [SerializeField] private Transform attachPoint; // конец начального куска

    private Transform player;
    private Vector3 nextAttachPosition;
    private Queue<GameObject> spawnedParts = new Queue<GameObject>();
    private bool gameStarted = false;

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
        nextAttachPosition = attachPoint.position;

        // Ждём старт игры
        race.StartingRace += () => SR();

        
    }
        bool SR()
        {
            gameStarted = true;
            
            for (int i = 0; i < 3; i++)
                SpawnRandomPart();

            return true;
        }


    void Update()
    {
        if (!gameStarted || player == null) return;

        // Если игрок близко к последней части - добавляем новую
        if (player.position.z > nextAttachPosition.z - 30f)
        {
            SpawnRandomPart();
        }

        // Удаляем старые части позади
        if (spawnedParts.Count > 0)
        {
            GameObject oldestPart = spawnedParts.Peek();
            if (oldestPart.transform.position.z < player.position.z - 50f)
            {
                Destroy(spawnedParts.Dequeue());
            }
        }
    }

    void SpawnRandomPart()
    {
        // Выбираем случайную часть дороги
        GameObject randomPart = roadParts[Random.Range(0, roadParts.Length)];

        // Спавним её в точке присоединения
        GameObject newPart = Instantiate(randomPart, nextAttachPosition, Quaternion.identity);
        spawnedParts.Enqueue(newPart);

        // Находим точку присоединения в новой части
        Transform newAttachPoint = newPart.transform.Find("AttachPoint");
        if (newAttachPoint != null)
        {
            nextAttachPosition = newAttachPoint.position;
        }
        else
        {
            Debug.LogError($"В префабе {randomPart.name} нет AttachPoint! Добавь пустой объект с именем AttachPoint в конец части");
            nextAttachPosition += Vector3.forward * 10f;
        }
    }
}