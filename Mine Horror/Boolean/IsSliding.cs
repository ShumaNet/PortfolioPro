using UnityEngine;

public class IsSliding : MonoBehaviour
{
    bool isSliding = false;

    void Start()
    {
        
    }

    public bool SlideTrue()
    {
       return isSliding = true;
    }

    public bool SlideFalse()
    {
        return isSliding = false;
    }

    public bool GetIsSliding()
    {
        return isSliding;
    }

    void Update()
    {
        
    }
}
