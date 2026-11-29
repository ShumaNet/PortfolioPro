using UnityEngine;

public class SwitchLane : MonoBehaviour
{
    [Header("Lanes")]
    float[] lanes = { -6f, 0f, 6f };
    int currentLane = 1;
    public float laneSwitchSpeed = 10f;
    float targetX;
    bool gameStart = false;

    public StartoftheRace startoftheRace;

    void Start()
    {
        if (startoftheRace != null)
            startoftheRace.StartingRace += GameIsStarted;
    }
    

    bool GameIsStarted()
    {
       return gameStart = true;
    }

    public void SwitchLanes(int direction)
    {
        int newLane = currentLane + direction;
        if (newLane < 0 || newLane >= lanes.Length)
            return;

        currentLane = newLane;
        targetX = lanes[currentLane];
    }

    void Update()
    {
        if (gameStart)
        {
            float newX = Mathf.Lerp(transform.position.x, targetX, laneSwitchSpeed * Time.deltaTime);
            transform.position = new Vector3(newX, transform.position.y, transform.position.z);
        }
        
    }

    private void OnDestroy()
    {
        startoftheRace.StartingRace -= GameIsStarted;
    }
}
