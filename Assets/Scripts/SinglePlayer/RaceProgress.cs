using UnityEngine;

/// <summary>
/// RaceProgress // Follows how far one car got along the route.
/// Shortcuts do not count, longer ways around do
/// </summary>
public sealed class RaceProgress
{
    private const float RouteWidth = 18f; // a car further from the route than this has left it
    private const int PointsBack = 15;
    private const float ForcedReturnSeconds = 10f; // a lost player is put back after this time

    private readonly RacePath _path;
    private Vector2 _lastPosition;
    private float _drivenOffRoute;

    /// <summary>
    /// Distance driven along the route, 0 is the finish line at the start of the race
    /// </summary>
    public float Distance { get; private set; }
    public float SecondsOffRoute { get; private set; }
    public float SecondsWrongWay { get; private set; }

    public bool IsOffRoute => SecondsOffRoute > 0.5f;
    public bool IsWrongWay => SecondsWrongWay > 1f;

    /// <summary>
    /// Time a lost player has left before the car is put back on the road
    /// </summary>
    public float SecondsUntilReturn => ForcedReturnSeconds - Mathf.Max(SecondsOffRoute, SecondsWrongWay);
    public bool MustReturn => SecondsUntilReturn <= 0f;

    public int Lap => Mathf.Max(0, Mathf.FloorToInt(Distance / _path.Length)) + 1;

    public RaceProgress(RacePath path, Vector2 position, float distance)
    {
        _path = path;
        _lastPosition = position;
        Distance = distance;
    }

    public void Track(Vector2 position, float deltaTime)
    {
        Vector2 movement = position - _lastPosition;
        _drivenOffRoute += movement.magnitude;
        _lastPosition = position;

        // The car can be ahead only by as much as it has really driven, so a shortcut never counts
        int current = Mathf.FloorToInt(Distance / _path.Step);
        int pointsAhead = Mathf.Min(_path.Count / 2, Mathf.CeilToInt((_drivenOffRoute + 20f) / _path.Step));

        int nearest = current;
        float nearestDistance = float.MaxValue;
        for (int i = current - PointsBack; i <= current + pointsAhead; i++)
        {
            float distance = (_path[i] - position).sqrMagnitude;
            if (distance >= nearestDistance) continue;
            nearestDistance = distance;
            nearest = i;
        }

        if (nearestDistance > RouteWidth * RouteWidth)
        {
            SecondsOffRoute += deltaTime;
            SecondsWrongWay = 0f;
            return;
        }

        SecondsOffRoute = 0f;
        _drivenOffRoute = 0f;
        Vector2 along = (_path[nearest + 1] - _path[nearest]).normalized;
        Distance = nearest * _path.Step + Mathf.Clamp(Vector2.Dot(position - _path[nearest], along), -_path.Step, _path.Step);
        CheckDirection(movement / deltaTime, along, deltaTime);
    }

    private void CheckDirection(Vector2 velocity, Vector2 along, float deltaTime)
    {
        float speedAlongRoute = Vector2.Dot(velocity, along);
        if (speedAlongRoute > 3f) SecondsWrongWay = 0f;
        // Once it is clear, the time runs on even if the car stops, until it drives the right way again
        else if (speedAlongRoute < -6f || IsWrongWay) SecondsWrongWay += deltaTime;
    }

    /// <summary>
    /// Call after moving the car back to the route
    /// </summary>
    public void Returned(Vector2 position)
    {
        _lastPosition = position;
        _drivenOffRoute = 0f;
        SecondsOffRoute = 0f;
        SecondsWrongWay = 0f;
    }
}
