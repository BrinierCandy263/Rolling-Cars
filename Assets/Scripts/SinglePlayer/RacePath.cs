using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// RacePath script // The route of a track as a closed line of evenly spaced points,
/// starting at the finish line and going in the racing direction
/// </summary>
public sealed class RacePath : MonoBehaviour
{
    /// <summary>
    /// A bend that is sharp enough to be announced
    /// </summary>
    public struct Turn
    {
        public float Distance; // where its middle is, counted from the finish line
        public bool IsRight;
    }

    private const float SharpRadius = 60f;
    private const float SharpAngle = 45f;
    private const float PassedTurnBy = 6f;

    [SerializeField] private Vector2[] points;

    private float _step;
    private float[] _radius;
    private readonly List<Turn> _turns = new List<Turn>();

    public IReadOnlyList<Turn> Turns => _turns;

    public int Count => points.Length;
    public float Step => _step;
    public float Length => _step * points.Length;

    private void Awake() => Prepare();

    /// <summary>
    /// Measures the route. Called by the race too, because cars are created before Awake may have run here
    /// </summary>
    public void Prepare()
    {
        if (_radius != null) return;

        float length = 0f;
        for (int i = 0; i < points.Length; i++) length += Vector2.Distance(points[i], this[i + 1]);
        _step = length / points.Length;

        // How tight the road bends at every point, as the radius of the turn
        const int span = 4;
        _radius = new float[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            float turn = Vector2.Angle(this[i] - this[i - span], this[i + span] - this[i]) * Mathf.Deg2Rad;
            _radius[i] = turn < 0.001f ? 10000f : span * _step / turn;
        }

        FindTurns();
    }

    private void FindTurns()
    {
        for (int i = 0; i < points.Length; i++)
        {
            if (_radius[i] > SharpRadius) continue;

            int end = i;
            while (end + 1 < points.Length && _radius[end + 1] <= SharpRadius) end++;

            float angle = Vector2.SignedAngle(this[i] - this[i - 4], this[end + 4] - this[end]);
            if (Mathf.Abs(angle) > SharpAngle) _turns.Add(new Turn { Distance = (i + end) * 0.5f * _step, IsRight = angle < 0f });
            i = end;
        }
    }

    /// <summary>
    /// The next turn after this place on the route, and the one after it
    /// </summary>
    public Turn NextTurn(float routeDistance, out float distanceToTurn, out Turn following)
    {
        float onLap = Mathf.Repeat(routeDistance - PassedTurnBy, Length);
        int index = _turns.FindIndex(turn => turn.Distance > onLap);
        float lap = 0f;
        if (index < 0)
        {
            index = 0;
            lap = Length;
        }

        distanceToTurn = Mathf.Max(0f, _turns[index].Distance + lap - onLap - PassedTurnBy);
        following = _turns[(index + 1) % _turns.Count];
        return _turns[index];
    }

    /// <summary>
    /// Point by number, any number is allowed because the route is a loop
    /// </summary>
    public Vector2 this[int index] => points[Wrap(index)];

    public Vector2 PointAt(float distance)
    {
        float position = distance / _step;
        int index = Mathf.FloorToInt(position);
        return Vector2.Lerp(this[index], this[index + 1], position - index);
    }

    public Vector2 DirectionAt(float distance)
    {
        int index = Mathf.FloorToInt(distance / _step);
        return (this[index + 2] - this[index - 1]).normalized;
    }

    public float RadiusAt(float distance) => _radius[Wrap(Mathf.FloorToInt(distance / _step))];

    private int Wrap(int index) => (index % points.Length + points.Length) % points.Length;
}
