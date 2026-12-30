using UnityEngine;
using Mirror;

/// <summary>
/// TopDownCarController script // Process all
/// physics and control of cars and 
/// </summary>
public class TopDownCarController_Multiplayer : NetworkBehaviour
{
    [SerializeField] private float driftFactor;
    [SerializeField] private float accelerationFactor;
    [SerializeField] private float turnFactor;
    [SerializeField] private float maxSpeed;
    [SerializeField] private float maxSpeedForNitro;
    [SerializeField] private float nitroBoost;

    public float MaxSpeed {get => maxSpeed;}
    public float DriftFactor {get => driftFactor;}
    public float AccelerationFactor {get => accelerationFactor;}
    public float TurnFactor {get => turnFactor;}
    public float MaxSpeedForNitro {get => maxSpeedForNitro;}
    public float NitroBoost {get => nitroBoost;}
    public float SteeringInput {get => _steeringInput;}
    public float AccelerationInput {get => _accelerationInput;}

    /// <summary>
    /// False while waiting for the start and after the finish, then the car just rolls out
    /// </summary>
    public bool HasControl { get; set; } = false;

    private NitroSystemController_Multiplayer _nitroSystemController;

    private float _accelerationInput = 0;
    private float _steeringInput = 0;
    private float _rotationAngle = 0;
    private float _velocityVsUp = 0;

    private Rigidbody2D _rb;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _nitroSystemController = GetComponent<NitroSystemController_Multiplayer>();
    }


    private void Start()
    {
        _rotationAngle = _rb.rotation;

        //Cars of other players are moved by NetworkRigidbody
        if(!isLocalPlayer) enabled = false;
    }

    /// <summary>
    /// Stops the car and moves it to a new place
    /// </summary>
    public void PlaceAt(Vector2 position, float angle)
    {
        _rotationAngle = angle;
        _rb.linearVelocity = Vector2.zero;
        _rb.angularVelocity = 0f;
        _rb.position = position;
        _rb.rotation = angle;
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
    }

    /// <summary>
    /// //Applying all our control methods on a car
    /// </summary>
    private void FixedUpdate()
    { 
       ApplyEngineForce();
       KillOrthogonalVelocity();
       ApplySteering();        
    }

    /// <summary>
    /// Applying Engine Force on a car
    /// </summary>
    private void ApplyEngineForce()
    {
         // Caculate how much "forward" we are going in terms of the direction of our velocity
        _velocityVsUp = Vector2.Dot(transform.up, _rb.linearVelocity);

        if(_nitroSystemController.IsNitroActive) 
        {
             if (_velocityVsUp > maxSpeedForNitro && _accelerationInput > 0) return;
            _rb.AddForce(transform.up * _accelerationInput * accelerationFactor * nitroBoost, ForceMode2D.Force);
        }

        //Limit so we cannot go faster than the max speed in the "forward" 
        if (_velocityVsUp > maxSpeed && _accelerationInput > 0) return;

        //Limit so we cannot go faster than the 50% of max speed in the "reverse" direction 
        if (_velocityVsUp < -maxSpeed * 0.5f && _accelerationInput < 0) return;

        // Limit so we cannot go faster in any direction while accelerating
        if (_rb.linearVelocity.sqrMagnitude > maxSpeed * maxSpeed && _accelerationInput > 0) return;

        //Calculate drag
        _rb.linearDamping = _accelerationInput == 0 ? Mathf.Lerp(_rb.linearDamping, 2.3f, Time.fixedDeltaTime * 3f) : 0f;
        
        // Create a force for the engine Vector2D
        Vector2 engineForceVector = transform.up * _accelerationInput * accelerationFactor;        
        // Аpply force and pushes the car 
        _rb.AddForce(engineForceVector, ForceMode2D.Force);
    }

    /// <summary>
    /// Applying Steering
    /// </summary>
    private void ApplySteering()
    {
        //Limit the cars ability to turn when moving slowly
        float minSpeedBeforeTurningFactor = (_rb.linearVelocity.magnitude / 8f);
        minSpeedBeforeTurningFactor = Mathf.Clamp01(minSpeedBeforeTurningFactor);

        //Update the rotation angle based on input
        _rotationAngle -= _steeringInput * turnFactor * minSpeedBeforeTurningFactor;

        //Apply steering by rotating the car object
        _rb.MoveRotation(_rotationAngle);
    }

    /// <summary>
    /// Getting Lateral Velocity
    /// </summary>
    /// <returns></returns>
    private float GetLateralVelocity()
    {
        return Vector2.Dot(transform.right, _rb.linearVelocity);
    }

    /// <summary>
    /// Checking for Screeching 
    /// </summary>
    /// <param name="lateralVelocity"></param>
    /// <param name="IsBraking"></param>
    /// <returns></returns>
    public bool IsTireScreeching(out float lateralVelocity , out bool IsBraking)
    {
        lateralVelocity = GetLateralVelocity();
        IsBraking = false;

        if(_accelerationInput < -0.1f && _velocityVsUp > 15f )
        {
            IsBraking = true;
            return true;
        }

        if(Mathf.Abs(GetLateralVelocity()) > 10.0f) return true;

        return false;
    }

    /// <summary>
    /// Killing Orthogonal Velocity
    /// </summary>
    private void KillOrthogonalVelocity()
    {
        Vector2 forwardVelocity = transform.up * Vector2.Dot(_rb.linearVelocity, transform.up);
        Vector2 rightVelocity = transform.right * Vector2.Dot(_rb.linearVelocity, transform.right);

        _rb.linearVelocity = forwardVelocity + rightVelocity * driftFactor;
    }
    
    /// <summary>
    /// Setting Control in Car Input Handler script
    /// </summary>
    /// <param name="inputVector"></param>
    public void SetInputVector(Vector2 inputVector)
    {
        _steeringInput = inputVector.x;
        _accelerationInput = inputVector.y;
    }
}




