using UnityEngine;

/// <summary>
/// RacingLine // The fastest way around a track for the computer drivers:
/// wide into a bend, close to its inside, wide out again. Measured as an offset from the route, right is positive
/// </summary>
public sealed class RacingLine
{
    private const float HalfWidth = 4.5f;  // how far from the middle of the road the line may go
    private const int Passes = 150;
    private const int RadiusSpan = 4;

    // From long bends to short ones, so every size is smoothed in a few passes
    private static readonly float[] Spacings = { 48f, 24f, 12f, 6f };

    private readonly float[] _offsets; // one for every point of the route
    private readonly float[] _radius;

    public RacePath Path { get; }

    public RacingLine(RacePath path)
    {
        Path = path;
        _offsets = new float[path.Count];
        foreach (float spacing in Spacings) Smooth(spacing);

        Vector2[] points = new Vector2[path.Count];
        for (int i = 0; i < points.Length; i++) points[i] = path[i] + Right(i * path.Step) * _offsets[i];

        _radius = new float[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            Vector2 before = points[i] - points[Wrap(i - RadiusSpan, points.Length)];
            Vector2 after = points[Wrap(i + RadiusSpan, points.Length)] - points[i];
            float turn = Vector2.Angle(before, after) * Mathf.Deg2Rad;
            _radius[i] = turn < 0.001f ? 10000f : (before.magnitude + after.magnitude) * 0.5f / turn;
        }
    }

    public float RadiusAt(float distance) => _radius[Wrap(Mathf.FloorToInt(distance / Path.Step), _radius.Length)];

    public float OffsetAt(float distance)
    {
        float position = distance / Path.Step;
        int index = Mathf.FloorToInt(position);
        return Mathf.Lerp(_offsets[Wrap(index, _offsets.Length)], _offsets[Wrap(index + 1, _offsets.Length)], position - index);
    }

    /// <summary>
    /// Direction to the right side of the road
    /// </summary>
    public Vector2 Right(float distance)
    {
        Vector2 direction = Path.DirectionAt(distance);
        return new Vector2(direction.y, -direction.x);
    }

    /// <summary>
    /// Bends the line as little as the road allows, looking only at points this far from each other
    /// </summary>
    private void Smooth(float spacing)
    {
        int count = Mathf.RoundToInt(Path.Length / spacing);
        float step = Path.Length / count;

        Vector2[] middle = new Vector2[count];
        Vector2[] right = new Vector2[count];
        Vector2[] line = new Vector2[count];
        float[] offsets = new float[count];
        for (int i = 0; i < count; i++)
        {
            middle[i] = Path.PointAt(i * step);
            right[i] = Right(i * step);
            offsets[i] = OffsetAt(i * step);
            line[i] = middle[i] + right[i] * offsets[i];
        }

        for (int pass = 0; pass < Passes; pass++)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 near = line[Wrap(i - 1, count)] + line[Wrap(i + 1, count)];
                Vector2 far = line[Wrap(i - 2, count)] + line[Wrap(i + 2, count)];
                Vector2 smoothest = (near * 4f - far) / 6f;
                offsets[i] = Mathf.Clamp(Vector2.Dot(smoothest - middle[i], right[i]), -HalfWidth, HalfWidth);
                line[i] = middle[i] + right[i] * offsets[i];
            }
        }

        for (int i = 0; i < _offsets.Length; i++)
        {
            float position = i * Path.Step / step;
            int index = Mathf.FloorToInt(position);
            _offsets[i] = Mathf.Lerp(offsets[Wrap(index, count)], offsets[Wrap(index + 1, count)], position - index);
        }
    }

    private static int Wrap(int index, int count) => (index % count + count) % count;
}
