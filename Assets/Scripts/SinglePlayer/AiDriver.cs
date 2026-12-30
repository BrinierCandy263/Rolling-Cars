using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// AiDriver script // Drives a car by itself. It only presses "gas" and "steering"
/// like a player does, so it obeys the same physics
/// </summary>
[DefaultExecutionOrder(-10)]
public sealed class AiDriver : MonoBehaviour
{
    private const float MaxLane = 7f;             // how far from the middle of the road it may drive
    private const float BrakingLookAhead = 130f;
    private const float StuckSeconds = 2.5f;

    private RacePath _path;
    private RaceProgress _progress;
    private RaceProgress _playerProgress;
    private IReadOnlyList<TopDownCarController> _allCars;

    private TopDownCarController _car;
    private NitroSystemController _nitro;
    private Rigidbody2D _rb;

    private float _topSpeed;
    private float _throttle;
    private float _cornering;
    private bool _isKind;
    private float _homeLane;
    private float _lane;
    private float _stuckTime;
    private float _nextNitroTime;

    /// <summary>
    /// Hands the car over to the computer
    /// </summary>
    public void Init(RacePath path, RaceProgress progress, RaceProgress playerProgress, TopDownCarController playerCar,
        IReadOnlyList<TopDownCarController> allCars, AiDifficulty difficulty, float homeLane)
    {
        _path = path;
        _progress = progress;
        _playerProgress = playerProgress;
        _allCars = allCars;

        _car = GetComponent<TopDownCarController>();
        _nitro = GetComponent<NitroSystemController>();
        _rb = GetComponent<Rigidbody2D>();
        _car.IsDrivenByAi = true;
        _nitro.IsDrivenByAi = true;
        if (TryGetComponent(out HeadLightsController lights)) lights.IsDrivenByAi = true;

        // Measured against the car of the player, so every car choice gives a fair race
        float skill = Random.Range(0.97f, 1.03f);
        float speedShare = difficulty == AiDifficulty.Easy ? 0.78f : difficulty == AiDifficulty.Medium ? 0.9f : 1f;
        _topSpeed = playerCar.MaxSpeed * speedShare * skill;
        _throttle = Mathf.Clamp01(playerCar.AccelerationFactor * (0.4f + 0.6f * speedShare) / _car.AccelerationFactor);
        _cornering = (difficulty == AiDifficulty.Easy ? 0.6f : difficulty == AiDifficulty.Medium ? 0.7f : 0.8f) * skill;
        _isKind = difficulty != AiDifficulty.Hard;

        _homeLane = homeLane;
        _lane = homeLane;
        _nextNitroTime = Time.time + Random.Range(6f, 15f);
    }

    private void FixedUpdate()
    {
        if (!_car.enabled) return; // waiting for the start

        float speed = Vector2.Dot(_rb.linearVelocity, transform.up);
        ChooseLane();
        _car.SetInputVector(new Vector2(Steering(speed), Gas(speed)));
        UseNitro();
        ReturnIfStuck();
    }

    /// <summary>
    /// Aims at a point of the route some distance ahead
    /// </summary>
    private float Steering(float speed)
    {
        float ahead = _progress.Distance + Mathf.Clamp(6f + speed * 0.3f, 8f, 24f);
        Vector2 direction = _path.DirectionAt(ahead);
        Vector2 target = _path.PointAt(ahead) + new Vector2(direction.y, -direction.x) * _lane;

        float angle = Vector2.SignedAngle(transform.up, target - _rb.position);
        float turnPerSecond = _car.TurnFactor / Time.fixedDeltaTime;
        return Mathf.Clamp(-angle / (turnPerSecond * 0.12f), -1f, 1f);
    }

    /// <summary>
    /// Brakes early enough for the turns ahead
    /// </summary>
    private float Gas(float speed)
    {
        float topSpeed = _topSpeed;
        if (_nitro.IsNitroActive) topSpeed *= _car.MaxSpeedForNitro / _car.MaxSpeed;
        if (_isKind)
        {
            // Easier levels wait for the player a little and catch up a little
            float lead = _progress.Distance - _playerProgress.Distance;
            if (lead > 100f) topSpeed *= 0.9f;
            else if (lead < -100f) topSpeed *= 1.05f;
        }

        float turnPerSecond = _car.TurnFactor / Time.fixedDeltaTime * Mathf.Deg2Rad;
        float braking = _car.AccelerationFactor * 0.7f;
        float allowed = topSpeed;
        for (float distance = 0f; distance < BrakingLookAhead; distance += 4f)
        {
            float turnSpeed = Mathf.Max(8f, turnPerSecond * _path.RadiusAt(_progress.Distance + distance) * _cornering);
            allowed = Mathf.Min(allowed, Mathf.Sqrt(turnSpeed * turnSpeed + 2f * braking * distance));
        }

        if (speed > allowed * 1.1f + 1f) return -1f;
        return speed > allowed ? 0f : _throttle;
    }

    /// <summary>
    /// Drives around a car that is in the way
    /// </summary>
    private void ChooseLane()
    {
        float lane = _homeLane;
        Vector2 forward = transform.up;
        Vector2 right = transform.right;

        foreach (TopDownCarController other in _allCars)
        {
            if (other == _car) continue;

            Vector2 offset = (Vector2)other.transform.position - _rb.position;
            float ahead = Vector2.Dot(offset, forward);
            float side = Vector2.Dot(offset, right);
            if (ahead < 1f || ahead > 18f || Mathf.Abs(side) > 4f) continue;

            lane = _lane + (side > 0f ? -5f : 5f);
            if (Mathf.Abs(lane) > MaxLane) lane = _lane + (side > 0f ? 5f : -5f);
            break;
        }

        _lane = Mathf.MoveTowards(_lane, Mathf.Clamp(lane, -MaxLane, MaxLane), 9f * Time.fixedDeltaTime);
    }

    private void UseNitro()
    {
        if (Time.time < _nextNitroTime || !_nitro.IsReady) return;

        // Only on a long straight
        for (float distance = 0f; distance < 160f; distance += 8f)
        {
            if (_path.RadiusAt(_progress.Distance + distance) < 150f) return;
        }

        _nitro.Activate();
        _nextNitroTime = Time.time + Random.Range(20f, 35f);
    }

    private void ReturnIfStuck()
    {
        bool isStuck = _rb.linearVelocity.sqrMagnitude < 9f || _progress.SecondsOffRoute > 0f;
        _stuckTime = isStuck ? _stuckTime + Time.fixedDeltaTime : 0f;
        if (_stuckTime < StuckSeconds) return;

        _stuckTime = 0f;
        SinglePlayerRace.PutBackOnRoute(_car, _path, _progress, _homeLane);
    }
}
