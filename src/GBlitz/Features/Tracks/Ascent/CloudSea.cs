using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Rendering;
using GBlitz.Features.Tracks.Rocks;

namespace GBlitz.Features.Tracks.Ascent;

/// <summary>
/// The surfaces of the clouds, above and below. They only give the layer a shape: what hides the land, and the road in
/// between, is the <see cref="CloudLayer"/> itself, which is drawn as haze.
/// </summary>
internal static class CloudSea
{
    /// <summary>The layer. The road crosses it on the way down, and on the way up.</summary>
    public static CloudLayer Layer { get; } =
        new(Base: 1130, Top: 1345, Density: 0.024f, Color: new Vector3(0.92f, 0.62f, 0.44f));

    private const float UpperLevel = 1296;
    private const float LowerLevel = 1172;
    private const float Billow = 95; // height of the largest ones
    private const float Cell = 55;
    private const float FarCell = 420;
    private const float Fine = 2700; // from the middle of the lap
    private const float Reach = 7600;

    /// <summary>Builds both sides.</summary>
    /// <returns>Their blocks.</returns>
    public static IEnumerable<MeshData> Build() =>
        [.. Side("Clouds above", isUpper: true), .. Side("Clouds below", isUpper: false)];

    /// <summary>The surface at a place.</summary>
    /// <param name="place">The place, seen from above.</param>
    /// <param name="isUpper">The side that is seen from above.</param>
    /// <returns>Its altitude.</returns>
    public static float HeightAt(Vector2 place, bool isUpper)
    {
        var at = new Vector3(place.X, isUpper ? 23 : 71, place.Y);
        // folded noise is round on one side, and creased on the other: heaps with valleys between them
        var heaps = MathF.Abs(Noise.Layers(at / 640, 4)) * 2 - 0.35f;
        if (!isUpper)
        {
            return LowerLevel - 0.5f * Billow * heaps;
        }

        // they pile up against the mountain
        var mountain = Vector2.Distance(place, LandField.Peak);
        return UpperLevel + Billow * heaps + 60 * Math.Clamp(1 - (mountain - 250) / 500, 0, 1);
    }

    private static IEnumerable<MeshData> Side(string name, bool isUpper)
    {
        var mesh = new MeshBuilder();
        var (xs, zs) = (Lines(LandField.Peak.X), Lines(LandField.Peak.Y));
        var indices = new uint[xs.Length, zs.Length];
        for (var i = 0; i < xs.Length; i++)
        {
            for (var j = 0; j < zs.Length; j++)
            {
                const float step = 20;
                var place = new Vector2(xs[i], zs[j]);
                var height = HeightAt(place, isUpper);
                var slope =
                    new Vector2(
                        HeightAt(place + Vector2.UnitX * step, isUpper) - height,
                        HeightAt(place + Vector2.UnitY * step, isUpper) - height
                    ) / step;
                var normal = Vector3.Normalize(new Vector3(-slope.X, 1, -slope.Y));
                indices[i, j] = mesh.Add(
                    new Vertex(
                        new Vector3(place.X, height, place.Y),
                        isUpper ? normal : -normal,
                        Vector4.UnitX,
                        Vector2.Zero
                    )
                );
            }
        }

        for (var i = 0; i + 1 < xs.Length; i++)
        {
            for (var j = 0; j + 1 < zs.Length; j++)
            {
                var (a, b, c, d) = (
                    indices[i, j],
                    indices[i, j + 1],
                    indices[i + 1, j + 1],
                    indices[i + 1, j]
                );
                if (isUpper)
                {
                    mesh.Triangle(a, b, c);
                    mesh.Triangle(a, c, d);
                }
                else
                {
                    mesh.Triangle(a, c, b);
                    mesh.Triangle(a, d, c);
                }
            }
        }

        return Blocks.Split(mesh.Build(name, new MaterialData { Surface = SurfaceKind.Cloud }));
    }

    private static float[] Lines(float middle)
    {
        var lines = new List<float> { middle };
        for (var (way, cell) = (0f, Cell); way < Reach; )
        {
            cell = way < Fine ? Cell : MathF.Min(cell * 1.2f, FarCell);
            way += cell;
            lines.Add(middle - way);
            lines.Add(middle + way);
        }

        return [.. lines.Order()];
    }
}
