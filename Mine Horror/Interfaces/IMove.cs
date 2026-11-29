using UnityEngine;

public interface IMove
{
    void Running();
    void SwitchLane(int direction);
    void Jump(); 
    void Slide();
}