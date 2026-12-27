using System.Numerics;

namespace GBlitz.Features.Factions;

/// <summary>A faction's sign. Menus show it as a drawing, and the faction's home as simple shapes of light.</summary>
/// <param name="Name">Name of its folder in <c>assets/factions</c>.</param>
/// <param name="Shade">Its dark tone, as shown on screen (sRGB). The light one is the faction's accent.</param>
/// <param name="Shapes">The simple shapes, within -1 to 1. X points to the right and Y down.</param>
public sealed record Crest(string Name, Vector3 Shade, IReadOnlyList<CrestShape> Shapes);

/// <summary>The area between two edges.</summary>
/// <param name="First">Points along one edge.</param>
/// <param name="Second">As many points along the other edge, in the same direction.</param>
public sealed record CrestShape(IReadOnlyList<Vector2> First, IReadOnlyList<Vector2> Second)
{
    private const int Segments = 14;

    /// <summary>The area between two curves.</summary>
    /// <param name="first">Where the first curve starts, where it is drawn to on its way, and where it ends.</param>
    /// <param name="second">The same for the second curve.</param>
    /// <returns>The shape.</returns>
    public static CrestShape Between(
        (Vector2 Start, Vector2 Bend, Vector2 End) first,
        (Vector2 Start, Vector2 Bend, Vector2 End) second
    ) => new(Curve(first), Curve(second));

    /// <summary>The same shape on the other side.</summary>
    /// <returns>The shape, with left and right swapped.</returns>
    public CrestShape Mirror() => new([.. First.Select(Flip)], [.. Second.Select(Flip)]);

    private static Vector2 Flip(Vector2 point) => point with { X = -point.X };

    private static Vector2[] Curve((Vector2 Start, Vector2 Bend, Vector2 End) curve) =>
        [
            .. Enumerable
                .Range(0, Segments + 1)
                .Select(i => (float)i / Segments)
                .Select(t =>
                    Vector2.Lerp(
                        Vector2.Lerp(curve.Start, curve.Bend, t),
                        Vector2.Lerp(curve.Bend, curve.End, t),
                        t
                    )
                ),
        ];
}
