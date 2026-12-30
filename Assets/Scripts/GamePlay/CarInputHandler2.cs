using UnityEngine;

/// <summary>
/// CarInputHandler2 script // Setting
/// control of second car
/// </summary>
public class CarInputHandler2 : TopDownCarController
{
    
    private void Update()
    {
        if (IsDrivenByAi) return;

        //Setting control by SetInputVector Method
        Vector2 inputVector = Vector2.zero;

        inputVector.x = Input.GetAxis("Horizontal2");
        inputVector.y = Input.GetAxis("Vertical2");

        SetInputVector(inputVector);
    }
    
}

