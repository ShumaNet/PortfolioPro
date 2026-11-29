using UnityEngine;
using TMPro;

public class StartMenu : MonoBehaviour
{
    [SerializeField] StartoftheRace startRace;
    [SerializeField] GameObject tapToScreenText;




    void Start()
    {
        tapToScreenText.SetActive(true); 
        startRace.StartingRace += TapToScreenTextHide;
    }

    public bool TapToScreenTextHide()
    {
        tapToScreenText.SetActive(false);
        return true;
    }
    
    void Update()
    {
        
    }

    private void OnDestroy()
    {
        
    }
}
