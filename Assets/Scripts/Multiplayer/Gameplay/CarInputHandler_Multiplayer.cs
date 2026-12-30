using Mirror;
using UnityEngine;

/// <summary>
/// CarInputHandler script // Setting
/// control of first car
/// </summary>
public class CarInputHandler_Multiplayer : TopDownCarController_Multiplayer
{
    private void Update()
    {
        //Setting control by SetInputVector Method
        Vector2 inputVector = Vector2.zero;

        if (HasControl)
        {
            inputVector.x = Input.GetAxis("Horizontal");
            inputVector.y = Input.GetAxis("Vertical");
        }

        SetInputVector(inputVector);
    }
    
}
