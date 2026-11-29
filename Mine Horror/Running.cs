using UnityEngine;

public class Running : MonoBehaviour
{
    public SpeedController speedController;
    public StartoftheRace startoftheRace;
    bool IsGameStart = false;

    private void Awake()
    {
        StartoftheRace startoftheRace = FindFirstObjectByType<StartoftheRace>();
        speedController = GetComponent<SpeedController>();
    }

    void Start()
    {
        startoftheRace.StartingRace += IsGameStarted;
    }

    

    void OnDestroy()
    {
      startoftheRace.StartingRace -= IsGameStarted;  
    }

    bool IsGameStarted()
    {
        IsGameStart = true;
        return true;
    }


    public void Run()
    {
        transform.Translate(new Vector3(0, 0, 1) * speedController.currentSpeed * Time.deltaTime, Space.World);
    }

    void Update()
    {
        if (IsGameStart)
        {
            Run();
        }
    }
}
