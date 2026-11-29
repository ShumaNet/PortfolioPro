using UnityEngine;

public class Cell 
{
   public int X;
   public int Y;
   public Bubble Occupant;

    public Cell(int x, int y)
    {
        X = x;
        Y = y;
        Occupant = null;
    }
}