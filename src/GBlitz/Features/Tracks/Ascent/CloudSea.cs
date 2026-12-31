using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Rendering;
using GBlitz.Features.Tracks.Rocks;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Ascent;

/// <summary>
/// The surfaces of the clouds, above and below. What hides the land, and the road in between, is the <see cref="CloudLayer"/>
/// itself, which is drawn as haze. Its surfaces stay inside of it where the road goes through; away from the road, they pile
/// up far above it.
/// </summary>
internal sealed class CloudSea
{
    private const float UpperLevel = 1288;
    private const float LowerLevel = 1172;
    private const float LowerBillow = 28;
    private const float NearBillow = 105; // height of the largest heaps below the road
    private const float FarBillow = 430; // and of those far away from it
    private const float Cell = 45;
    private const float FarCell = 330;
    private const float Fine = 2700; // from the middle of the lap
    private const float Reach = 7600;
    private const float RoadStep = 50;

    private readonly LandField _land;
    private readonly Vector2[] _road;

    /// <summary>Shapes them around a road.</summary>
    /// <param name="track">The road.</param>
    /// <param name="land">What is below them.</param>
    public CloudSea(Track track, LandField land)
    {
        _land = land;
        var road = new List<Vector2>();
        for (var at = 0f; at < track.Length; at += RoadStep)
        {
            var place = track.FrameAt(at).Position;
            if (place.Y > Layer.Top)
            {
                road.Add(new Vector2(place.X, place.Z));
            }
        }

        _road = [.. road];
    }

    /// <summary>The layer. The road crosses it on the way down, and on the way up.</summary>
    public static CloudLayer Layer { get; } =
        new(Base: 1130, Top: 1345, Density: 0.024f, Color: new Vector3(0.88f, 0.47f, 0.29f))
        {
            Veil = new Vector2(0.0042f, 42),
        };

    /// <summary>Builds both sides.</summary>
    /// <param name="sun">The direction to the sun, for the shadows that the heaps cast on each other.</param>
    /// <returns>Their blocks.</returns>
    public IEnumerable<MeshData> Build(Vector3 sun) =>
        [.. Side("Clouds above", isUpper: true, sun), .. Side("Clouds below", isUpper: false, sun)];

    /// <summary>The surface at a place.</summary>
    /// <param name="place">The place, seen from above.</param>
    /// <param name="isUpper">The side that is seen from above.</param>
    /// <returns>Its altitude.</returns>
    public float HeightAt(Vector2 place, bool isUpper)
    {
        if (!isUpper)
        {
            return LowerLevel - LowerBillow * Heaps(new Vector3(place.X, 71, place.Y) / 640);
        }

        var at = new Vector3(place.X, 23, place.Y);
        var away = float.MaxValue;
        foreach (var road in _road)
        {
            away = MathF.Min(away, Vector2.DistanceSquared(place, road));
        }

        // some regions tower above the others
        var towers = SmoothStep(-0.25f, 0.35f, Noise.Layers(at / 2100, 2));
        var far = SmoothStep(200, 1500, MathF.Sqrt(away));
        var billow = float.Lerp(NearBillow, FarBillow * (0.35f + 0.65f * towers), far);
        var height = UpperLevel + billow * Heaps(at / 780);
        // they pile up against the mountain
        height += 60 * Math.Clamp(1 - (Vector2.Distance(place, LandField.Peak) - 250) / 500, 0, 1);

        var hole = MathF.Min(
            Vector2.Distance(place, _land.Entry),
            Vector2.Distance(place, _land.Exit)
        );
        return float.Lerp(MathF.Min(height, Layer.Top - 20), height, SmoothStep(90, 420, hole));
    }

    /// <summary>Folded noise is round on one side, and creased on the other: heaps with valleys between them.</summary>
    private static float Heaps(Vector3 at)
    {
        var (sum, weight) = (-0.35f, 0.95f);
        for (var i = 0; i < 3; i++)
        {
            var flat = 1 - Math.Clamp(1.6f * MathF.Abs(Noise.At(at)), 0, 1);
            sum += weight * (1 - flat * flat); // round tops
            at = at * 2.03f + new Vector3(17.1f, 5.7f, 9.3f);
            weight *= 0.36f;
        }

        return sum;
    }

    /// <summary>How much sun reaches a place on the upper side (X), and how open it is to the sky (Y).</summary>
    private Vector2 LightAt(Vector2 place, float height, Vector3 sun)
    {
        const float soft = 55; // light gets through the edges of clouds
        const float wide = 130;
        var level = new Vector2(sun.X, sun.Z);
        var climb = sun.Y / level.Length();
        level = Vector2.Normalize(level);
        var shadow = 0f;
        for (var way = 60f; way < 1100; way *= 1.45f)
        {
            var blocked = HeightAt(place + level * way, isUpper: true) - height - way * climb;
            shadow = MathF.Max(shadow, blocked / soft);
        }

        var around = 0f;
        foreach (var side in (ReadOnlySpan<Vector2>)[new(1, 0), new(-1, 0), new(0, 1), new(0, -1)])
        {
            around += HeightAt(place + side * wide, isUpper: true) / 4;
        }

        return new Vector2(
            1 - Math.Clamp(shadow, 0, 1),
            Math.Clamp(0.75f - (around - height) / 90, 0, 1)
        );
    }

    private IEnumerable<MeshData> Side(string name, bool isUpper, Vector3 sun)
    {
        const float step = 20;
        var mesh = new MeshBuilder();
        var (xs, zs) = (Lines(LandField.Peak.X), Lines(LandField.Peak.Y));
        var vertices = new Vertex[xs.Length, zs.Length];
        Parallel.For(0, xs.Length, i =>
        {
            for (var j = 0; j < zs.Length; j++)
            {
                var place = new Vector2(xs[i], zs[j]);
                var height = HeightAt(place, isUpper);
                var slope =
                    new Vector2(
                        HeightAt(place + Vector2.UnitX * step, isUpper) - height,
                        HeightAt(place + Vector2.UnitY * step, isUpper) - height
                    ) / step;
                var normal = Vector3.Normalize(new Vector3(-slope.X, 1, -slope.Y));
                vertices[i, j] = new Vertex(
                    new Vector3(place.X, height, place.Y),
                    isUpper ? normal : -normal,
                    Vector4.UnitX,
                    isUpper ? LightAt(place, height, sun) : Vector2.One
                );
            }
        });

        var indices = new uint[xs.Length, zs.Length];
        for (var i = 0; i < xs.Length; i++)
        {
            for (var j = 0; j < zs.Length; j++)
            {
                indices[i, j] = mesh.Add(vertices[i, j]);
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

    private static float SmoothStep(float from, float to, float value)
    {
        var share = Math.Clamp((value - from) / (to - from), 0, 1);
        return share * share * (3 - 2 * share);
    }
}
