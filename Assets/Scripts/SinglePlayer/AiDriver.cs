using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// AiDriver script // Drives a car by itself. It only presses "gas", "steering" and "nitro"
/// like a player does, so it obeys the same physics
/// </summary>
[DefaultExecutionOrder(-10)]
public sealed class AiDriver : MonoBehaviour
{
    /// <summary>
    /// What makes a difficulty level
    /// </summary>
    private sealed class Level
    {
        public float Speed;         // share of the top speed of the player's car
        public float Cornering;     // share of the tightest turn the car can make
        public float Braking;       // share of the full braking power it counts on
        public float NitroDelay;    // longest wait before a ready nitro is used, in seconds
        public float NitroCarry;    // how long it keeps the speed of a nitro afterwards, in seconds
        public float BlockChance;
        public float MistakeChance; // of braking too late, rolled every few seconds
        public bool WaitsForPlayer;
    }

    private static readonly Level Easy = new Level { Speed = 0.9f, Cornering = 0.7f, Braking = 0.7f, NitroDelay = 15f, NitroCarry = 3f, MistakeChance = 0.3f, WaitsForPlayer = true };
    private static readonly Level Medium = new Level { Speed = 0.97f, Cornering = 0.82f, Braking = 0.8f, NitroDelay = 6f, NitroCarry = 11f, BlockChance = 0.5f, MistakeChance = 0.15f };
    private static readonly Level Hard = new Level { Speed = 1f, Cornering = 0.92f, Braking = 0.9f, NitroDelay = 1.5f, NitroCarry = float.MaxValue, BlockChance = 1f };

    private const float MaxLane = 7f;             // how far from the middle of the road it may drive
    private const float BrakingLookAhead = 140f;
    private const float StuckSeconds = 2.5f;
    private const float CarLength = 5.5f;
    private const float CarWidth = 3.4f;          // with a little air between the cars
    private const float PassingGap = 4.2f;        // between the middles of two cars side by side
    private const float FollowingSeconds = 0.1f;  // the car ahead may brake harder than this one can
    private const float SidewaysSpeed = 10f;
    private const float BlockSeconds = 4f;
    private const float MistakeSeconds = 2.5f;
    private const float Coasting = 0.0001f;       // without any gas the car would slow down

    private RacingLine _line;
    private RacePath _path;
    private RaceProgress _progress;
    private RaceProgress _playerProgress;
    private TopDownCarController _playerCar;
    private IReadOnlyList<TopDownCarController> _allCars;
    private readonly Dictionary<TopDownCarController, Rigidbody2D> _bodies = new Dictionary<TopDownCarController, Rigidbody2D>();

    private TopDownCarController _car;
    private NitroSystemController _nitro;
    private Rigidbody2D _rb;

    private Level _level;
    private float _topSpeed;
    private float _topSpeedForNitro;
    private float _throttle;
    private float _cornering;
    private float _homeLane;

    private float _lane;         // where it is across the road, 0 is the middle
    private float _fromLine;     // how far beside the racing line it wants to be
    private float _speedOfCarAhead;
    private int _passingSide;
    private float _blockingLane;
    private float _blockUntil;
    private float _nextBlockTime;
    private float _mistakeUntil;
    private float _nextMistakeTime;
    private float _stuckTime;
    private float _nextNitroTime;
    private bool _wasNitroReady = true;
    private float _lastNitroTime;

    /// <summary>
    /// Hands the car over to the computer
    /// </summary>
    /// <param name="homeLane">How far beside the racing line it drives when it is alone</param>
    public void Init(RacingLine line, RaceProgress progress, RaceProgress playerProgress, TopDownCarController playerCar,
        IReadOnlyList<TopDownCarController> allCars, AiDifficulty difficulty, float homeLane)
    {
        _line = line;
        _path = line.Path;
        _progress = progress;
        _playerProgress = playerProgress;
        _playerCar = playerCar;
        _allCars = allCars;

        _car = GetComponent<TopDownCarController>();
        _nitro = GetComponent<NitroSystemController>();
        _rb = GetComponent<Rigidbody2D>();
        _car.IsDrivenByAi = true;
        _nitro.IsDrivenByAi = true;
        if (TryGetComponent(out HeadLightsController lights)) lights.IsDrivenByAi = true;

        // Never faster than the car really is, and a faster car holds back to give the player a fair race
        _level = difficulty == AiDifficulty.Easy ? Easy : difficulty == AiDifficulty.Medium ? Medium : Hard;
        float skill = Random.Range(0.98f, 1f);
        _topSpeed = Mathf.Min(_car.MaxSpeed, playerCar.MaxSpeed * _level.Speed * skill);
        _topSpeedForNitro = Mathf.Min(_car.MaxSpeedForNitro, playerCar.MaxSpeedForNitro * _level.Speed * skill);
        _throttle = Mathf.Clamp01(playerCar.AccelerationFactor * _level.Speed / _car.AccelerationFactor);
        _cornering = _level.Cornering * skill;

        _homeLane = homeLane;
        _lane = LaneOf(_rb.position);
        _fromLine = _lane - _line.OffsetAt(_progress.Distance);
        _nextNitroTime = Time.time + Random.Range(5f, 6f + _level.NitroDelay);
    }

    private void FixedUpdate()
    {
        if (!_car.enabled) return; // waiting for the start

        float speed = Vector2.Dot(_rb.linearVelocity, transform.up);
        _lane = LaneOf(_rb.position);
        ChooseLane(speed);
        _car.SetInputVector(new Vector2(Steering(speed), Gas(speed)));
        UseNitro();
        ReturnIfStuck();
    }

    private float LaneOf(Vector2 position) => Vector2.Dot(position - _path.PointAt(_progress.Distance), _line.Right(_progress.Distance));

    private Rigidbody2D BodyOf(TopDownCarController car)
    {
        if (!_bodies.TryGetValue(car, out Rigidbody2D body)) _bodies[car] = body = car.GetComponent<Rigidbody2D>();
        return body;
    }

    private float AimDistance(float speed) => _progress.Distance + Mathf.Clamp(6f + speed * 0.3f, 8f, 24f);

    /// <summary>
    /// Aims at a point some distance ahead
    /// </summary>
    private float Steering(float speed)
    {
        float ahead = AimDistance(speed);
        float lane = Mathf.Clamp(_line.OffsetAt(ahead) + _fromLine, -MaxLane, MaxLane);
        Vector2 target = _path.PointAt(ahead) + _line.Right(ahead) * lane;

        float angle = Vector2.SignedAngle(transform.up, target - _rb.position);
        float turnPerSecond = _car.TurnFactor / Time.fixedDeltaTime;
        return Mathf.Clamp(-angle / (turnPerSecond * 0.12f), -1f, 1f);
    }

    /// <summary>
    /// Brakes early enough for the bends ahead and for a car it cannot pass
    /// </summary>
    private float Gas(float speed)
    {
        float allowed = Mathf.Min(SpeedForBends(), _speedOfCarAhead);
        if (speed > allowed * 1.04f + 0.5f) return -1f;
        if (speed > allowed) return Coasting;

        float topSpeed = _nitro.IsNitroActive ? _topSpeedForNitro : _topSpeed;
        if (_level.WaitsForPlayer && _progress.Distance - _playerProgress.Distance > 100f) topSpeed *= 0.93f;
        if (speed < topSpeed) return _throttle;

        // Like a player it keeps the speed of a nitro for a while, without gas the car slows down
        return Time.time - _lastNitroTime < _level.NitroCarry ? Coasting : 0f;
    }

    private float SpeedForBends()
    {
        RollMistake();
        float cornering = Time.time < _mistakeUntil ? Mathf.Min(1.1f, _cornering * 1.25f) : _cornering;
        float turnPerSecond = _car.TurnFactor / Time.fixedDeltaTime * Mathf.Deg2Rad;
        float braking = _car.AccelerationFactor * _level.Braking;
        float besideLine = Mathf.Clamp01(Mathf.Abs(_fromLine) / CarWidth);

        float allowed = float.MaxValue;
        for (float distance = 0f; distance < BrakingLookAhead; distance += 4f)
        {
            // Beside the racing line a bend is as tight as the road itself
            float place = _progress.Distance + distance;
            float onLine = _line.RadiusAt(place);
            float radius = Mathf.Lerp(onLine, Mathf.Min(onLine, _path.RadiusAt(place)), besideLine);

            float turnSpeed = Mathf.Max(8f, turnPerSecond * radius * cornering);
            allowed = Mathf.Min(allowed, Mathf.Sqrt(turnSpeed * turnSpeed + 2f * braking * distance));
        }
        return allowed;
    }

    private void RollMistake()
    {
        if (Time.time < _nextMistakeTime) return;

        if (_nextMistakeTime > 0f && Random.value < _level.MistakeChance) _mistakeUntil = Time.time + MistakeSeconds;
        _nextMistakeTime = Time.time + Random.Range(8f, 14f);
    }

    /// <summary>
    /// Drives on the racing line, unless it passes a car, blocks the player or has a car at its side
    /// </summary>
    private void ChooseLane(float speed)
    {
        float line = _line.OffsetAt(AimDistance(speed));
        float wanted = line + _homeLane;

        if (!PassCarAhead(speed, ref wanted)) BlockPlayer(ref wanted);
        LeaveRoomAtSides(ref wanted);

        wanted = Mathf.Clamp(wanted, -MaxLane, MaxLane);
        _fromLine = Mathf.MoveTowards(_fromLine, wanted - line, SidewaysSpeed * Time.fixedDeltaTime);
    }

    /// <summary>
    /// Where another car is, seen along the road
    /// </summary>
    private void Locate(TopDownCarController other, out float ahead, out float lane)
    {
        Vector2 offset = BodyOf(other).position - _rb.position;
        ahead = Vector2.Dot(offset, _path.DirectionAt(_progress.Distance));
        lane = _lane + Vector2.Dot(offset, _line.Right(_progress.Distance));
    }

    private bool PassCarAhead(float speed, ref float wanted)
    {
        _speedOfCarAhead = float.MaxValue;
        float nearest = float.MaxValue;
        float laneOfNearest = 0f;

        foreach (TopDownCarController other in _allCars)
        {
            if (other == _car) continue;

            Locate(other, out float ahead, out float lane);
            if (ahead < CarLength * 0.6f) continue;

            float otherSpeed = Vector2.Dot(BodyOf(other).linearVelocity, _path.DirectionAt(_progress.Distance));
            float closing = Mathf.Max(0f, speed - otherSpeed);
            if (ahead > 14f + closing * 1.5f) continue;

            // Right behind it, so it must not drive into it
            if (Mathf.Abs(lane - _lane) < CarWidth * 0.85f)
            {
                float room = Mathf.Max(0f, ahead - CarLength - speed * FollowingSeconds);
                float safe = Mathf.Max(0f, otherSpeed) + Mathf.Sqrt(_car.AccelerationFactor * room);
                _speedOfCarAhead = Mathf.Min(_speedOfCarAhead, safe);
            }

            bool isInTheWay = Mathf.Abs(lane - wanted) < CarWidth || Mathf.Abs(lane - _lane) < CarWidth;
            if (!isInTheWay || ahead >= nearest) continue;
            nearest = ahead;
            laneOfNearest = lane;
        }

        if (nearest == float.MaxValue)
        {
            _passingSide = 0;
            return false;
        }

        float bestCost = float.MaxValue;
        int bestSide = 0;
        for (int side = -1; side <= 1; side += 2)
        {
            float lane = laneOfNearest + side * PassingGap;
            if (Mathf.Abs(lane) > MaxLane || !IsFree(lane, nearest)) continue;

            // The side that is close, and good for the bend that comes
            float cost = Mathf.Abs(lane - _lane) + 0.5f * Mathf.Abs(lane - _line.OffsetAt(_progress.Distance + 40f));
            if (side == _passingSide) cost -= 3f;
            if (cost >= bestCost) continue;
            bestCost = cost;
            bestSide = side;
        }

        _passingSide = bestSide;
        if (bestSide != 0) wanted = laneOfNearest + bestSide * PassingGap;
        return true;
    }

    private bool IsFree(float lane, float distanceToPassed)
    {
        foreach (TopDownCarController other in _allCars)
        {
            if (other == _car) continue;

            Locate(other, out float ahead, out float otherLane);
            if (ahead > -CarLength && ahead < distanceToPassed + CarLength && Mathf.Abs(otherLane - lane) < CarWidth) return false;
        }
        return true;
    }

    /// <summary>
    /// Moves once in front of a player who comes close from behind, and stays there for a while
    /// </summary>
    private void BlockPlayer(ref float wanted)
    {
        Locate(_playerCar, out float ahead, out float playerLane);
        bool isBehind = ahead < -CarLength && ahead > -25f && _playerCar != _car;

        if (Time.time >= _nextBlockTime && isBehind)
        {
            _nextBlockTime = Time.time + BlockSeconds * 2f;
            if (Random.value < _level.BlockChance)
            {
                _blockUntil = Time.time + BlockSeconds;
                _blockingLane = Mathf.Clamp(playerLane, -MaxLane * 0.7f, MaxLane * 0.7f);
            }
        }

        // In a bend the racing line already covers the inside
        if (Time.time < _blockUntil && isBehind && IsStraight(60f)) wanted = _blockingLane;
    }

    private bool IsStraight(float length)
    {
        for (float distance = 0f; distance < length; distance += 8f)
        {
            if (_path.RadiusAt(_progress.Distance + distance) < 80f) return false;
        }
        return true;
    }

    private void LeaveRoomAtSides(ref float wanted)
    {
        foreach (TopDownCarController other in _allCars)
        {
            if (other == _car) continue;

            Locate(other, out float ahead, out float lane);
            if (Mathf.Abs(ahead) > CarLength * 1.2f) continue;

            if (lane > _lane) wanted = Mathf.Min(wanted, lane - CarWidth);
            else wanted = Mathf.Max(wanted, lane + CarWidth);
        }
    }

    /// <summary>
    /// Uses the nitro when there is room for it, at once if that helps to pass or to stay in front
    /// </summary>
    private void UseNitro()
    {
        bool isReady = _nitro.IsReady;
        if (_nitro.IsNitroActive) _lastNitroTime = Time.time;
        if (isReady && !_wasNitroReady) _nextNitroTime = Time.time + Random.Range(0f, _level.NitroDelay);
        _wasNitroReady = isReady;

        if (!isReady || _speedOfCarAhead < _topSpeed) return;
        if (Time.time < _nextNitroTime && (_level.WaitsForPlayer || !IsFighting())) return;
        if (SpeedForBends() < _topSpeedForNitro) return;

        _nitro.Activate();
    }

    private bool IsFighting()
    {
        if (_playerCar == _car) return false;

        float lead = _progress.Distance - _playerProgress.Distance;
        return lead > -40f && lead < 20f;
    }

    private void ReturnIfStuck()
    {
        bool isStuck = _rb.linearVelocity.sqrMagnitude < 9f || _progress.SecondsOffRoute > 0f;
        _stuckTime = isStuck ? _stuckTime + Time.fixedDeltaTime : 0f;
        if (_stuckTime < StuckSeconds) return;

        _stuckTime = 0f;
        _fromLine = _homeLane;
        SinglePlayerRace.PutBackOnRoute(_car, _path, _progress, _line.OffsetAt(_progress.Distance) + _homeLane);
    }
}
