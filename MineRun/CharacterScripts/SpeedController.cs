using UnityEngine;

public class SpeedController : MonoBehaviour
{
    public bool gameIsStarted = false;
    public float currentSpeed; // По логике я должен был бы приравнять к минимуму, но в методе я обозначаю минимальное значение, и проблем возникать не должно, но в случае чего я сюда вернусь
    [SerializeField] StartoftheRace startRace;

    float minSpeed = 10f;
    float maxSpeed = 30f;
    float speedIncreaseRate = 0.01f;

    void Awake()
    {
        if(startRace != null)
            startRace.StartingRace += GameIsStarted;
    }
    void Update()
    {
        if(!gameIsStarted) 
            return;

        SpeedControl(minSpeed, maxSpeed, speedIncreaseRate);
    }


    float SpeedControl(float min, float max, float Increase)
    {
        currentSpeed += Increase * Time.deltaTime;
        currentSpeed = Mathf.Clamp(currentSpeed, min, max);
        return currentSpeed;
    }

    bool GameIsStarted()
    {
        return gameIsStarted = true;
    }

    void OnDestroy()
    {
     startRace.StartingRace -= GameIsStarted;
    }
}
