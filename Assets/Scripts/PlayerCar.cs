using UnityEngine;

public class PlayerCar : Car
{
    protected override void ReadInput()
    {
        gas = Input.GetAxisRaw("Vertical");
        turn = Input.GetAxisRaw("Horizontal");
        // Several keys, because some keyboards cannot read arrows + Space together
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.RightShift))
            UsePower();
    }
}
