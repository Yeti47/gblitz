using System.Numerics;
using GBlitz.Features.Tracks.Rocks;

namespace GBlitz.Features.Tracks.Peak;

/// <summary>
/// Where the glacier is: a long wall of ice between two hills, which it flows from. It keeps gliders from flying from the
/// hairpin right to the finish line.
/// </summary>
internal sealed class GlacierShape
{
    /// <summary>Metres between two places along its middle.</summary>
    public const float Spacing = 3;

    private const float HalfWidth = 35; // where it flows out of the hills
    private const float Waist = 21; // beside the hairpin, where gliders swing out wide when they hover around it
    private const float Top = 76; // altitude: well above any jump from the hairpin or the straight before it
    private const float Roughness = 9; // of its crest

    // The ends lie deep inside the hills. In between, it runs along the start straight, and as close to it as it can: every
    // metre is room to fly in on the other side.
    private static readonly Vector2[] Course =
    [
        new(330, -165),
        new(235, -175),
        new(150, -165),
        new(90, -110),
        new(57, -20),
        new(41, 90),
        new(40, 260),
        new(41, 420),
        new(68, 520),
        new(126, 600),
        new(196, 672),
        new(290, 705),
        new(390, 710),
    ];

    private readonly Slice[] _slices;

    /// <summary>Lays it out.</summary>
    public GlacierShape()
    {
        var line = new List<Vector2>();
        for (var i = 0; i < Course.Length - 1; i++)
        {
            var (a, b) = (Course[Math.Max(i - 1, 0)], Course[i]);
            var (c, d) = (Course[i + 1], Course[Math.Min(i + 2, Course.Length - 1)]);
            var steps = (int)MathF.Round(Vector2.Distance(b, c) / Spacing);
            for (var step = 0; step < steps; step++)
            {
                var t = (float)step / steps;
                // Catmull-Rom
                line.Add(
                    0.5f
                        * (
                            2 * b
                            + (c - a) * t
                            + (2 * a - 5 * b + 4 * c - d) * (t * t)
                            + (3 * b - a - 3 * c + d) * (t * t * t)
                        )
                );
            }
        }

        _slices = new Slice[line.Count];
        for (var i = 0; i < line.Count; i++)
        {
            var ahead = line[Math.Min(i + 1, line.Count - 1)] - line[Math.Max(i - 1, 0)];
            var forward = Vector2.Normalize(ahead);
            var top = Top + Roughness * 1.8f * Noise.Layers(new Vector3(i * Spacing / 85, 0, 4), 3);
            // slim beside the hairpin, whose tip is at about z = 260
            var away = Math.Clamp((MathF.Abs(line[i].Y - 260) - 190) / 150, 0, 1);
            var halfWidth = float.Lerp(Waist, HalfWidth, away * away * (3 - 2 * away));
            _slices[i] = new Slice(line[i], new Vector2(-forward.Y, forward.X), halfWidth, top);
        }
    }

    /// <summary>Its cross-sections, from one end to the other.</summary>
    public IReadOnlyList<Slice> Slices => _slices;

    /// <summary>The surface of its ice.</summary>
    /// <param name="place">A place, seen from above.</param>
    /// <returns>The altitude, or a very low one beside it.</returns>
    public float HeightAt(Vector2 place)
    {
        var (nearest, best) = (0, float.MaxValue);
        for (var i = 0; i < _slices.Length; i += 2)
        {
            var distance = Vector2.DistanceSquared(place, _slices[i].Middle);
            if (distance < best)
            {
                (nearest, best) = (i, distance);
            }
        }

        var slice = _slices[nearest];
        var share = MathF.Sqrt(best) / slice.HalfWidth;
        // like the sides that Glacier draws: steep at the foot, and round at the top
        return share < 1
            ? float.Lerp(PeakField.LakeLevel, slice.Top, MathF.Pow(1 - MathF.Pow(share, 6), 0.4f))
            : float.MinValue;
    }

    /// <summary>A cross-section.</summary>
    /// <param name="Middle">Its middle, seen from above.</param>
    /// <param name="Side">Across it.</param>
    /// <param name="HalfWidth">From there to either side.</param>
    /// <param name="Top">Altitude of its crest.</param>
    internal readonly record struct Slice(Vector2 Middle, Vector2 Side, float HalfWidth, float Top);
}
