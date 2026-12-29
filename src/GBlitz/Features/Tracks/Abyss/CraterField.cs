using System.Numerics;
using GBlitz.Features.Tracks.Rocks;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Abyss;

/// <summary>The ground: craters of all sizes, a huge one below the leap, and jagged ridges in the distance.</summary>
internal sealed class CraterField
{
    /// <summary>Altitude of the plain between the craters.</summary>
    public const float Level = -14;

    private const int Craters = 230;
    private const float Margin = 900; // beyond the track
    private const float CellSize = 11;
    private const float OuterGrowth = 1.22f; // farther out, the cells get larger and larger
    private const float Reach = 6000; // the haze has swallowed the ground well before its edge
    private const float PitDepth = 135;
    private const float TrackRoom = 7; // below the track's centre line
    private const float SampleSpacing = 10; // along the track

    // where the track is upside down, the ground is all that there is to see
    private const float CeilingCraterSpacing = 105;
    private const float HotShare = 0.3f; // of the larger craters
    private const float HotRadius = 38;

    private readonly Rift _rift;
    private readonly Crater[] _craters;
    private readonly Vector3[] _line; // the track, where it is near the ground
    private readonly Vector2 _low;
    private readonly Vector2 _high;

    /// <summary>Decides where the craters are.</summary>
    /// <param name="track">The track, which has to stay above the ground.</param>
    /// <param name="rift">The rift, which needs a hole in it.</param>
    public CraterField(Track track, Rift rift)
    {
        _rift = rift;
        var line = Enumerable
            .Range(0, (int)(track.Length / SampleSpacing))
            .Select(i => track.FrameAt(i * SampleSpacing).Position)
            .ToArray();
        _low = line.Select(Flat).Aggregate(Vector2.Min) - new Vector2(Margin);
        _high = line.Select(Flat).Aggregate(Vector2.Max) + new Vector2(Margin);
        _line = [.. line.Where(place => place.Y > Level + TrackRoom - 2)];

        var gap = track.Layout.Gaps.MaxBy(gap => gap.Length);
        var middle = track.FrameAt(gap.Start + gap.Length / 2).Position;
        Pit = new Vector3(middle.X, Level - PitDepth, middle.Z);
        PitRadius = gap.Length * 0.52f;

        var random = new Random(8);
        _craters =
        [
            .. CratersAbove(track, random),
            .. Enumerable
                .Range(0, Craters)
                .Select(_ => new Crater(
                    _low + (_high - _low) * new Vector2(random.NextSingle(), random.NextSingle()),
                    24 + 170 * MathF.Pow(random.NextSingle(), 3),
                    random.NextSingle() < HotShare
                )),
        ];
    }

    /// <summary>The bottom of the huge crater below the leap.</summary>
    public Vector3 Pit { get; }

    /// <summary>Its size.</summary>
    public float PitRadius { get; }

    /// <summary>Corners of the area with craters, seen from above.</summary>
    public (Vector2 Low, Vector2 High) Area => (_low, _high);

    /// <summary>The ground at a place outside the rift.</summary>
    /// <param name="place">The place, seen from above.</param>
    /// <returns>The altitude.</returns>
    public float HeightAt(Vector2 place)
    {
        var height = Level + 13 * Noise.Layers(new Vector3(place.X, 0, place.Y) / 260, 5);
        foreach (var crater in _craters)
        {
            height +=
                Bowl(Vector2.Distance(place, crater.Center) / crater.Radius)
                * MathF.Min(crater.Radius * 0.30f, 32);
        }

        height += RidgeAt(place);

        // even around the rift, so that its lip fits
        var toRift = _rift.DistanceTo(place);
        height = float.Lerp(Level - 1.5f, height, SmoothStep(18, 75, toRift));

        // the pit wins over everything else
        var toPit = Vector2.Distance(place, Flat(Pit)) / PitRadius;
        if (toPit < 1.25f)
        {
            var depth = SmoothStep(1, 0.45f, toPit) * PitDepth;
            var rough = 9 * Noise.Layers(new Vector3(place.X, 7, place.Y) / 48, 4);
            var pit = Level - depth + rough + 6 * MathF.Exp(-MathF.Pow((toPit - 1.04f) / 0.08f, 2));
            height = float.Lerp(pit, height, SmoothStep(1.05f, 1.25f, toPit));
        }

        // below the track, and rising gently to its sides
        foreach (var point in _line)
        {
            var aside = Vector2.Distance(place, Flat(point));
            height = MathF.Min(height, point.Y - TrackRoom + MathF.Max(0, aside - 24) * 0.45f);
        }

        return height;
    }

    /// <summary>Adds the ground.</summary>
    /// <param name="rock">The mesh.</param>
    public void AddTo(RockMesh rock)
    {
        var (xs, zs) = (Lines(_low.X, _high.X), Lines(_low.Y, _high.Y));
        var places = new Vector3[xs.Length, zs.Length];
        var isInside = new bool[xs.Length, zs.Length];
        Parallel.For(0, xs.Length, row =>
        {
            for (var column = 0; column < zs.Length; column++)
            {
                var place = new Vector2(xs[row], zs[column]);
                places[row, column] = new Vector3(place.X, HeightAt(place), place.Y);
                isInside[row, column] = _rift.DistanceTo(place) < 2;
            }
        });

        // rows lead to +X and columns to +Z, so that the front is above
        rock.AddGrid(
            places,
            (row, column) =>
                new Exposure(OpennessAt(places, row, column), HeatAt(Flat(places[row, column]))),
            (row, column) =>
                isInside[row, column]
                || isInside[row + 1, column]
                || isInside[row, column + 1]
                || isInside[row + 1, column + 1]
        );
    }

    /// <summary>The light of everything molten.</summary>
    /// <param name="light">Receives it.</param>
    /// <param name="color">Its colour.</param>
    public void AddGlow(BakedLight light, Vector3 color)
    {
        light.Add(Pit + Vector3.UnitY * 28, color * 1.6f, 330);
        foreach (var crater in _craters.Where(crater => crater.IsMolten))
        {
            var height = HeightAt(crater.Center) + crater.Radius * 0.25f;
            light.Add(
                new Vector3(crater.Center.X, height, crater.Center.Y),
                color * 0.8f,
                crater.Radius * 2.1f
            );
        }
    }

    /// <summary>How molten the ground is: only at the bottom of some craters, and of the huge one.</summary>
    private float HeatAt(Vector2 place)
    {
        var heat = 0.95f * SmoothStep(0.62f, 0.12f, Vector2.Distance(place, Flat(Pit)) / PitRadius);
        foreach (var crater in _craters)
        {
            if (crater.IsMolten)
            {
                var way = Vector2.Distance(place, crater.Center) / crater.Radius;
                heat = MathF.Max(heat, 0.85f * SmoothStep(0.8f, 0.1f, way));
            }
        }

        return heat;
    }

    /// <summary>Hollows see less of the sky than ridges.</summary>
    private static float OpennessAt(Vector3[,] places, int row, int column)
    {
        const int reach = 3;
        var (rows, columns) = (places.GetLength(0), places.GetLength(1));
        var around =
            places[Math.Max(row - reach, 0), column].Y
            + places[Math.Min(row + reach, rows - 1), column].Y
            + places[row, Math.Max(column - reach, 0)].Y
            + places[row, Math.Min(column + reach, columns - 1)].Y;
        return Math.Clamp(1 - (around / 4 - places[row, column].Y) / 14, 0.25f, 1);
    }

    /// <summary>Mountains that begin where the craters end.</summary>
    private float RidgeAt(Vector2 place)
    {
        var outside = Vector2.Max(_low - place, place - _high);
        var way = MathF.Max(outside.X, outside.Y) + Margin * 0.45f;
        if (way <= 0)
        {
            return 0;
        }

        var sharp = 1 - MathF.Abs(Noise.Layers(new Vector3(place.X, 3, place.Y) / 520, 4)) * 2.6f;
        return SmoothStep(0, 1100, way) * MathF.Max(0, sharp) * 430;
    }

    /// <summary>A crater's shape: -1 at the bottom, a raised rim at 1, and nothing far outside.</summary>
    private static float Bowl(float place) =>
        place > 1.8f
            ? 0
            : MathF.Min(0, place * place - 1) * 0.9f
                + 0.34f * MathF.Exp(-MathF.Pow((place - 1.02f) / 0.24f, 2));

    private static float[] Lines(float low, float high)
    {
        var count = (int)MathF.Ceiling((high - low) / CellSize);
        var lines = Enumerable.Range(0, count + 1).Select(i => low + i * CellSize).ToList();
        for (var (step, way) = (CellSize * OuterGrowth, 0f); way < Reach; step *= OuterGrowth)
        {
            way += step;
            lines.Insert(0, low - way);
            lines.Add(low + count * CellSize + way);
        }

        return [.. lines];
    }

    private static float SmoothStep(float from, float to, float value)
    {
        var t = Math.Clamp((value - from) / (to - from), 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static Vector2 Flat(Vector3 place) => new(place.X, place.Z);

    /// <summary>Large craters along the stretches where the ground is above the glider, alternating between both sides.</summary>
    private static IEnumerable<Crater> CratersAbove(Track track, Random random)
    {
        var side = 1;
        for (var distance = 0f; distance < track.Length; distance += CeilingCraterSpacing)
        {
            var frame = track.FrameAt(distance);
            if (frame.GravityUp.Y < -0.9f)
            {
                side = -side;
                var aside = side * (15 + 55 * random.NextSingle());
                yield return new Crater(
                    Flat(frame.Position + frame.Right * aside),
                    42 + 34 * random.NextSingle(),
                    IsHot: true
                );
            }
        }
    }

    private readonly record struct Crater(Vector2 Center, float Radius, bool IsHot)
    {
        public bool IsMolten => IsHot && Radius > HotRadius;
    }
}
