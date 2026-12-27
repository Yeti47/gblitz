using System.Numerics;

namespace GBlitz.Features.Factions;

/// <summary>A faction's sign, made of strokes like a drawing. Shown in menus, and as light on the floor.</summary>
/// <param name="Strokes">The strokes, within -1 to 1. X points to the right and Y down.</param>
public sealed record Crest(IReadOnlyList<CrestStroke> Strokes);

/// <summary>A curved stroke that gets thinner towards its end.</summary>
/// <param name="Points">Points along the stroke.</param>
/// <param name="Width">Its width at the start.</param>
/// <param name="EndWidth">Its width at the end.</param>
public sealed record CrestStroke(IReadOnlyList<Vector2> Points, float Width, float EndWidth)
{
    private const int Segments = 14;

    /// <summary>A smooth stroke.</summary>
    /// <param name="start">Where it starts.</param>
    /// <param name="bend">Where it is drawn to on its way.</param>
    /// <param name="end">Where it ends.</param>
    /// <param name="width">Its width at the start.</param>
    /// <param name="endWidth">Its width at the end.</param>
    /// <returns>The stroke.</returns>
    public static CrestStroke Curve(
        Vector2 start,
        Vector2 bend,
        Vector2 end,
        float width,
        float endWidth
    ) =>
        new(
            [
                .. Enumerable
                    .Range(0, Segments + 1)
                    .Select(i => (float)i / Segments)
                    .Select(t =>
                        Vector2.Lerp(Vector2.Lerp(start, bend, t), Vector2.Lerp(bend, end, t), t)
                    ),
            ],
            width,
            endWidth
        );

    /// <summary>The stroke's two edges at one of its points.</summary>
    /// <param name="index">The point's index.</param>
    /// <param name="border">How much wider than usual the stroke is on either side.</param>
    /// <returns>A point on each edge.</returns>
    public (Vector2 Left, Vector2 Right) EdgesAt(int index, float border = 0)
    {
        var last = Points.Count - 1;
        var along = Vector2.Normalize(
            Points[Math.Min(index + 1, last)] - Points[Math.Max(index - 1, 0)]
        );
        var width = float.Lerp(Width, EndWidth, (float)index / last);
        var side = new Vector2(-along.Y, along.X) * (width / 2 + border);
        return (Points[index] - side, Points[index] + side);
    }
}
