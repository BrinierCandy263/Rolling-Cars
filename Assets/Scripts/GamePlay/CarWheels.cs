using UnityEngine;

/// <summary>
/// CarWheels script // Moves the visible tires of a car:
/// steers the front ones and rolls all of them. Visual only, does not change driving
/// </summary>
public sealed class CarWheels : MonoBehaviour
{
    private const float FullSteeringSpeed = 8f;  // the car turns at its full rate from this speed
    private const float MaxTreadsPerSecond = 14f; // faster than this the tread would seem to roll backwards
    private const float BlurFromTreadsPerSecond = 10f;
    private const float TreadLength = 0.41f;      // length of one tread pattern, in tire radiuses

    [Header("Left wheel first")]
    [SerializeField] private SpriteRenderer[] frontWheels;
    [SerializeField] private SpriteRenderer[] rearWheels;

    [Header("Tread animation")]
    [SerializeField] private Sprite[] treadFrames;
    [SerializeField] private Sprite[] fastTreadFrames;

    [Header("Steering")]
    [SerializeField] private float maxSteerAngle = 32f;
    [SerializeField] private float maxSteerAngleAtTopSpeed = 16f;
    [SerializeField] private float steerSpeed = 160f;

    [Tooltip("How much the rear tires steer compared to the front ones, in the opposite direction. 0 = only the front steers")]
    [Range(0f, 1f)]
    [SerializeField] private float rearSteer = 0f;

    [Tooltip("All four tires spin on launch instead of only the rear ones")]
    [SerializeField] private bool allWheelDrive = false;

    [Tooltip("How far the steering tires slide out from under the body while steering, so they can be seen from the race camera")]
    [SerializeField] private float steerSlideOut = 0f;

    [Tooltip("Replaces the car picture in the race if tires are painted on the original one")]
    [SerializeField] private Sprite bodyWithoutTires;

    private TopDownCarController _car;
    private TopDownCarController_Multiplayer _onlineCar;
    private Rigidbody2D _rb;

    private float _wheelBase;
    private float _trackWidth;
    private float _steerAngle;
    private Vector3[] _frontPositions;
    private Vector3[] _rearPositions;
    private float _frontTread;
    private float _rearTread;

    // Only for cars of other online players, their input is not known here
    private Vector2 _lastPosition;
    private float _lastRotation;
    private Vector2 _observedVelocity;
    private float _observedTurn;

    private bool IsRemote => _onlineCar != null && !_onlineCar.isLocalPlayer;

    private void Awake()
    {
        _car = GetComponent<TopDownCarController>();
        _onlineCar = GetComponent<TopDownCarController_Multiplayer>();
        _rb = GetComponent<Rigidbody2D>();

        if (bodyWithoutTires != null) GetComponent<SpriteRenderer>().sprite = bodyWithoutTires;

        _wheelBase = frontWheels[0].transform.localPosition.y - rearWheels[0].transform.localPosition.y;
        _trackWidth = frontWheels[1].transform.localPosition.x - frontWheels[0].transform.localPosition.x;
        _frontPositions = new[] { frontWheels[0].transform.localPosition, frontWheels[1].transform.localPosition };
        _rearPositions = new[] { rearWheels[0].transform.localPosition, rearWheels[1].transform.localPosition };
        _lastPosition = transform.position;
        _lastRotation = transform.eulerAngles.z;
    }

    private void FixedUpdate()
    {
        if (!IsRemote) return;

        Vector2 position = transform.position;
        float rotation = transform.eulerAngles.z;
        _observedVelocity = Vector2.Lerp(_observedVelocity, (position - _lastPosition) / Time.fixedDeltaTime, 0.2f);
        _observedTurn = Mathf.Lerp(_observedTurn, -Mathf.DeltaAngle(_lastRotation, rotation), 0.2f);
        _lastPosition = position;
        _lastRotation = rotation;
    }

    private void LateUpdate()
    {
        if (Time.deltaTime <= 0f) return;

        ReadCar(out float steering, out float throttle, out Vector2 velocity, out float topSpeed);
        float forwardSpeed = Vector2.Dot(velocity, transform.up);
        float sideSpeed = Vector2.Dot(velocity, transform.right);

        Steer(steering, forwardSpeed, sideSpeed, topSpeed);
        Roll(throttle, forwardSpeed);
    }

    private void ReadCar(out float steering, out float throttle, out Vector2 velocity, out float topSpeed)
    {
        if (_car != null)
        {
            steering = _car.SteeringInput;
            throttle = _car.AccelerationInput;
            velocity = _rb.linearVelocity;
            topSpeed = _car.MaxSpeed;
            return;
        }

        topSpeed = _onlineCar.MaxSpeed;
        if (!IsRemote)
        {
            steering = _onlineCar.SteeringInput;
            throttle = _onlineCar.AccelerationInput;
            velocity = _rb.linearVelocity;
            return;
        }

        // The controller turns the car by steering * TurnFactor every physics step, so this is the reverse
        velocity = _observedVelocity;
        throttle = 0f;
        float grip = Mathf.Clamp01(velocity.magnitude / FullSteeringSpeed);
        steering = grip > 0.1f ? Mathf.Clamp(_observedTurn / (_onlineCar.TurnFactor * grip), -1f, 1f) : 0f;
    }

    /// <summary>
    /// Turns the wheels, less at high speed and the inner one more than the outer
    /// </summary>
    private void Steer(float steering, float forwardSpeed, float sideSpeed, float topSpeed)
    {
        float limit = Mathf.Lerp(maxSteerAngle, maxSteerAngleAtTopSpeed, Mathf.Abs(forwardSpeed) / topSpeed);
        float target = steering * limit;

        // With the steering released, sliding tires turn by themselves to where the car is really going
        if (forwardSpeed > 5f)
        {
            float slide = Mathf.Atan2(sideSpeed, forwardSpeed) * Mathf.Rad2Deg;
            target += Mathf.Clamp(slide, -limit, limit) * (1f - Mathf.Abs(steering));
        }

        _steerAngle = Mathf.MoveTowards(_steerAngle, target, steerSpeed * Time.deltaTime);

        // Fully out already at half of the steering, back under the body when driving straight
        float slideOut = steerSlideOut * Mathf.Clamp01(Mathf.Abs(_steerAngle) / (limit * 0.5f));

        // The turning point lies beside the car: next to the rear axle if only the front steers,
        // further forward if the rear steers too
        float frontArm = _wheelBase / (1f + rearSteer);
        float rearArm = _wheelBase - frontArm;

        SteerAxle(frontWheels, _frontPositions, frontArm, frontArm, slideOut);
        if (rearSteer > 0f) SteerAxle(rearWheels, _rearPositions, -rearArm, frontArm, slideOut);
    }

    /// <summary>
    /// Points both wheels of an axle along their own circle around the turning point
    /// </summary>
    private void SteerAxle(SpriteRenderer[] wheels, Vector3[] positions, float arm, float frontArm, float slideOut)
    {
        float left = 0f;
        float right = 0f;
        if (Mathf.Abs(_steerAngle) > 0.1f)
        {
            float turnRadius = frontArm / Mathf.Tan(_steerAngle * Mathf.Deg2Rad);
            left = Mathf.Atan(arm / (turnRadius + _trackWidth * 0.5f)) * Mathf.Rad2Deg;
            right = Mathf.Atan(arm / (turnRadius - _trackWidth * 0.5f)) * Mathf.Rad2Deg;
        }

        wheels[0].transform.localRotation = Quaternion.Euler(0f, 0f, -left);
        wheels[1].transform.localRotation = Quaternion.Euler(0f, 0f, -right);
        wheels[0].transform.localPosition = positions[0] + Vector3.left * slideOut;
        wheels[1].transform.localPosition = positions[1] + Vector3.right * slideOut;
    }

    /// <summary>
    /// Rolls the tread with the speed of the car
    /// </summary>
    private void Roll(float throttle, float forwardSpeed)
    {
        float frontSpeed = forwardSpeed;
        float rearSpeed = forwardSpeed;

        bool isBraking = throttle < -0.1f && forwardSpeed > 5f;
        bool isLaunching = throttle > 0.5f && forwardSpeed > -1f && forwardSpeed < 12f;

        if (isBraking) rearSpeed = 0f;                                 // rear tires lock
        else if (isLaunching)
        {
            rearSpeed = Mathf.Max(rearSpeed, 12f);                     // driven tires spin on the spot
            if (allWheelDrive) frontSpeed = rearSpeed;
        }

        RollAxle(frontWheels, frontSpeed, ref _frontTread);
        RollAxle(rearWheels, rearSpeed, ref _rearTread);
    }

    private void RollAxle(SpriteRenderer[] wheels, float speed, ref float tread)
    {
        float radius = wheels[0].sprite.bounds.extents.y * Mathf.Abs(wheels[0].transform.lossyScale.y);
        float treadsPerSecond = speed / (radius * TreadLength);
        float shown = Mathf.Clamp(treadsPerSecond, -MaxTreadsPerSecond, MaxTreadsPerSecond);

        tread = Mathf.Repeat(tread + shown * Time.deltaTime, 1f);
        Sprite[] frames = Mathf.Abs(treadsPerSecond) > BlurFromTreadsPerSecond ? fastTreadFrames : treadFrames;
        Sprite frame = frames[Mathf.Min((int)(tread * frames.Length), frames.Length - 1)];

        foreach (SpriteRenderer wheel in wheels) wheel.sprite = frame;
    }
}
