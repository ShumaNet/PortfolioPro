using UnityEngine;

public class ComputerInput : MonoBehaviour
{
   
    public StartoftheRace startoftheRace;

    public Jump jump;
    public Slide slide;
    public SwitchLane switchLane;

    void Start()
    {
        if (jump == null) 
            jump = GetComponent<Jump>();
        if (slide == null)
            slide = GetComponent<Slide>();
        if (switchLane == null)
            switchLane = GetComponent<SwitchLane>();
        if (startoftheRace == null)
            startoftheRace = FindObjectOfType<StartoftheRace>();
    }

    void ComputerInputHandler()
    {
        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
            switchLane.SwitchLanes(-1);

        if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
            switchLane.SwitchLanes(1);

        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.Space))
            jump.Jumping();

        if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
            slide.sSlide();
    }

    void Update()
    {
        ComputerInputHandler();
    }
}
