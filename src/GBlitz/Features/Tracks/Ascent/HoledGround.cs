using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks.Ascent;

/// <summary>Level ground with round holes in it.</summary>
/// <param name="holes">Their centres, as X and Z. No two of them may be in line, or their squares would overlap.</param>
/// <param name="radius">Of every hole.</param>
internal sealed class HoledGround(IReadOnlyList<Vector2> holes, float radius)
{
    private const float Reach = 7000; // about as far as the camera sees
    private const float Border = 40; // of the square that is left out around a hole, and filled up to the circle
    private const int StepsPerSide = 16;

    /// <summary>Builds it.</summary>
    /// <param name="mesh">Receives it.</param>
    /// <param name="altitude">Where it is.</param>
    public void AddTo(MeshBuilder mesh, float altitude)
    {
        var half = radius + Border;
        var columns = Lines(hole => hole.X);
        var rows = Lines(hole => hole.Y);
        for (var i = 0; i + 1 < columns.Length; i++)
        {
            for (var j = 0; j + 1 < rows.Length; j++)
            {
                var (low, high) = (
                    new Vector2(columns[i], rows[j]),
                    new Vector2(columns[i + 1], rows[j + 1])
                );
                var middle = (low + high) / 2;
                if (holes.Any(hole => Vector2.Distance(hole, middle) < 1))
                {
                    continue;
                }

                mesh.Quad(
                    Place(low),
                    Place(new(high.X, low.Y)),
                    Place(high),
                    Place(new(low.X, high.Y)),
                    Vector3.UnitY
                );
            }
        }

        foreach (var hole in holes)
        {
            for (var i = 0; i < 4 * StepsPerSide; i++)
            {
                var (from, to) = (Direction(i), Direction(i + 1));
                mesh.Quad(
                    Place(hole + Vector2.Normalize(from) * radius),
                    Place(hole + Vector2.Normalize(to) * radius),
                    Place(hole + to * half),
                    Place(hole + from * half),
                    Vector3.UnitY
                );
            }
        }

        float[] Lines(Func<Vector2, float> axis) =>
            [
                .. holes
                    .SelectMany(hole => (float[])[axis(hole) - half, axis(hole) + half])
                    .Append(holes.Average(axis) - Reach)
                    .Append(holes.Average(axis) + Reach)
                    .Distinct()
                    .Order(),
            ];

        Vector3 Place(Vector2 place) => new(place.X, altitude, place.Y);
    }

    /// <summary>Around the edge of a square that reaches from -1 to 1.</summary>
    private static Vector2 Direction(int step)
    {
        var way = (float)(step % StepsPerSide) / StepsPerSide * 2 - 1;
        return (step / StepsPerSide % 4) switch
        {
            0 => new(way, -1),
            1 => new(1, way),
            2 => new(-way, 1),
            _ => new(-1, -way),
        };
    }
}
