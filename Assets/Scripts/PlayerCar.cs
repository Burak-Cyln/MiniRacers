using UnityEngine;

public class PlayerCar : Car
{
    protected override void ReadInput()
    {
        gas = Input.GetAxisRaw("Vertical");
        turn = Input.GetAxisRaw("Horizontal");
    }
}
