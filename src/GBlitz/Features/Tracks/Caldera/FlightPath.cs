using System.Numerics;

namespace GBlitz.Features.Tracks.Caldera;

/// <summary>
/// A closed, smooth way through the air. Each of the points it goes through belongs to a place on the lap: that is where to
/// be when the player is there.
/// </summary>
internal sealed class FlightPath
{
    private const int Samples = 48; // between two points

    private readonly Vector3[] _places;
    private readonly float[] _ways; // along the path, at each of the samples
    private readonly float[] _distances; // on the lap, at each of the points
    private readonly float _lap;

    /// <summary>Lays the path.</summary>
    /// <param name="points">The points, in order. Their distances rise from 0.</param>
    /// <param name="lap">Length of the lap.</param>
    public FlightPath(ReadOnlySpan<(float Distance, Vector3 Place)> points, float lap)
    {
        var count = points.Length;
        _lap = lap;
        _distances = new float[count];
        _places = new Vector3[count * Samples + 1];
        _ways = new float[_places.Length];
        for (var i = 0; i < count; i++)
        {
            _distances[i] = points[i].Distance;
            var before = points[(i + count - 1) % count].Place;
            var from = points[i].Place;
            var to = points[(i + 1) % count].Place;
            var after = points[(i + 2) % count].Place;
            for (var k = 0; k < Samples; k++)
            {
                _places[i * Samples + k] = CatmullRom(before, from, to, after, (float)k / Samples);
            }
        }

        _places[^1] = _places[0];
        for (var i = 1; i < _places.Length; i++)
        {
            _ways[i] = _ways[i - 1] + Vector3.Distance(_places[i - 1], _places[i]);
        }
    }

    /// <summary>A smooth curve from the second point to the third.</summary>
    private static Vector3 CatmullRom(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) =>
        0.5f
        * (
            2 * b
            + (c - a) * t
            + (2 * a - 5 * b + 4 * c - d) * (t * t)
            + (3 * b - a - 3 * c + d) * (t * t * t)
        );

    /// <summary>Once around.</summary>
    public float Length => _ways[^1];

    /// <summary>The place at a way along the path, which may be more than once around, or negative.</summary>
    public Vector3 At(float way)
    {
        way = Wrap(way);
        var found = Array.BinarySearch(_ways, way);
        var next = Math.Clamp(found < 0 ? ~found : found + 1, 1, _ways.Length - 1);
        var share = (way - _ways[next - 1]) / MathF.Max(_ways[next] - _ways[next - 1], 1e-4f);
        return Vector3.Lerp(_places[next - 1], _places[next], share);
    }

    /// <summary>Where along the path to be, for a player at a distance on the lap.</summary>
    public float WayFor(float distance)
    {
        distance = (distance % _lap + _lap) % _lap;
        var i = _distances.Length - 1;
        while (i > 0 && _distances[i] > distance)
        {
            i--;
        }

        var isLast = i == _distances.Length - 1;
        var end = isLast ? _lap : _distances[i + 1];
        var share = (distance - _distances[i]) / (end - _distances[i]);
        return float.Lerp(_ways[i * Samples], _ways[(i + 1) * Samples], share);
    }

    /// <summary>A way along the path, brought to the first round.</summary>
    public float Wrap(float way) => (way % Length + Length) % Length;
}
