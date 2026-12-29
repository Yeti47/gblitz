using System.Numerics;

namespace GBlitz.Features.Tracks.Rocks;

/// <summary>
/// The light that lamps, towers, and embers shed on rock. There are hundreds of them, and none ever moves, so it is computed
/// once, for every vertex. They cast no shadows.
/// </summary>
internal sealed class BakedLight
{
    private const float CellSize = 120;

    // by the cells that a light reaches: most of them are far away from any given place
    private readonly Dictionary<(int, int), List<Source>> _cells = [];

    /// <summary>Adds a light.</summary>
    /// <param name="place">Where it is.</param>
    /// <param name="color">Its colour and strength, in linear HDR.</param>
    /// <param name="range">Where it ends, in metres.</param>
    public void Add(Vector3 place, Vector3 color, float range)
    {
        var source = new Source(place, color, range);
        var (low, high) = (
            CellOf(place.X - range, place.Z - range),
            CellOf(place.X + range, place.Z + range)
        );
        for (var x = low.X; x <= high.X; x++)
        {
            for (var z = low.Z; z <= high.Z; z++)
            {
                if (!_cells.TryGetValue((x, z), out var sources))
                {
                    _cells[(x, z)] = sources = [];
                }

                sources.Add(source);
            }
        }
    }

    /// <summary>What arrives at a surface.</summary>
    /// <param name="place">A place on it.</param>
    /// <param name="normal">Where it faces.</param>
    /// <returns>The light, to be multiplied with the surface's colour.</returns>
    public Vector3 At(Vector3 place, Vector3 normal)
    {
        var sum = Vector3.Zero;
        if (!_cells.TryGetValue(CellOf(place.X, place.Z), out var sources))
        {
            return sum;
        }

        foreach (var source in sources)
        {
            var way = source.Place - place;
            var distance = way.Length();
            if (distance >= source.Range || distance < 0.01f)
            {
                continue;
            }

            // wraps around a little: rough ground catches even light that only grazes it
            var facing = MathF.Max(0, (Vector3.Dot(way / distance, normal) + 0.25f) / 1.25f);
            var share = distance / source.Range;
            var fade = (1 - share) * (1 - share) / (1 + 12 * share * share);
            sum += source.Color * (facing * fade);
        }

        return sum;
    }

    private static (int X, int Z) CellOf(float x, float z) =>
        ((int)MathF.Floor(x / CellSize), (int)MathF.Floor(z / CellSize));

    private readonly record struct Source(Vector3 Place, Vector3 Color, float Range);
}
