using System.Numerics;
using GBlitz.Features.Tracks.Rocks;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Ascent;

/// <summary>
/// The land below the clouds: wooded hills, a river with a lake, and one mountain in the middle of the lap whose peak
/// stands above the clouds. Where the road goes through the ground, it is level.
/// </summary>
internal sealed class LandField
{
    /// <summary>Altitude of the river and the lake.</summary>
    public const float WaterLevel = -7;

    /// <summary>The mountain's peak, seen from above.</summary>
    public static readonly Vector2 Peak = new(-1350, 650);

    private const float PeakHeight = 1960;
    private const float PeakReach = 1680;
    private const float ShelfRadius = 62; // level around a hole, with room for the stones
    private const float ShelfReach = 190; // from here on, the hills are as they like
    private const float RiverBed = -16;
    private const float RiverWidth = 21; // to either side
    private const float ValleyWidth = 170;
    private const float RimStart = 3400; // the hills all around, which close off the view
    private const float RimEnd = 6400;

    // It passes the place where the dive ends, so that everyone sees it turn.
    private static readonly Vector2[] River =
    [
        new(-7200, -2300),
        new(-5400, -1500),
        new(-4500, -500),
        new(-3950, 250),
        new(-3560, 760),
        new(-3330, 1180),
        new(-3270, 1520),
        new(-2960, 1790),
        new(-2520, 1990),
        new(-2280, 2480),
        new(-2420, 3200),
        new(-1900, 4300),
        new(-1500, 7200),
    ];

    private static readonly Vector2 Lake = new(-3900, 330);
    private static readonly Vector2 LakeSize = new(210, 330);

    /// <summary>Shapes the land.</summary>
    /// <param name="track">The track that leads through it.</param>
    public LandField(Track track)
    {
        Entry = HoleAt(track, GlorysAscent.GroundEntry);
        Exit = HoleAt(track, GlorysAscent.GroundExit);
    }

    /// <summary>The middle of the hole that the dive leads into, seen from above.</summary>
    public Vector2 Entry { get; }

    /// <summary>The middle of the hole that the road comes out of.</summary>
    public Vector2 Exit { get; }

    /// <summary>The ground at a place. It is below <see cref="WaterLevel"/> where there is water.</summary>
    /// <param name="place">The place, seen from above.</param>
    /// <returns>The altitude.</returns>
    public float HeightAt(Vector2 place)
    {
        var at = new Vector3(place.X, 3, place.Y);
        var hills = 26 + 95 * Noise.Layers(at / 760, 4);
        var height = MathF.Max(hills, 4 + 0.15f * hills);

        var outside = Vector2.Distance(place, Peak);
        var rim = SmoothStep(RimStart, RimEnd, outside);
        height += rim * (260 + 520 * MathF.Abs(Noise.Layers(at / 1500, 4)));

        height = float.Lerp(
            RiverBed,
            height,
            SmoothStep(RiverWidth * 0.6f, ValleyWidth, DistanceToWater(place, at))
        );
        height += MountainAt(outside, at);

        var hole = MathF.Min(Vector2.Distance(place, Entry), Vector2.Distance(place, Exit));
        return height * SmoothStep(ShelfRadius, ShelfReach, hole);
    }

    /// <summary>How much of a place is under trees, from 0 to 1.</summary>
    /// <param name="place">The place, seen from above.</param>
    /// <param name="height">Its altitude.</param>
    /// <param name="steepness">Rise over run.</param>
    public float WoodsAt(Vector2 place, float height, float steepness)
    {
        const float treeLine = 830;
        var at = new Vector3(place.X, 11, place.Y);
        var woods = 0.82f + 1.1f * Noise.Layers(at / 420, 3);
        woods *= 1 - SmoothStep(treeLine - 260, treeLine, height + 160 * Noise.At(at / 130));
        woods *= SmoothStep(WaterLevel + 1.5f, WaterLevel + 9, height + 3 * Noise.At(at / 40));
        woods *= 1 - SmoothStep(0.75f, 1.15f, steepness);
        // a clearing around the holes, with the first trees right behind the stones
        var hole = MathF.Min(Vector2.Distance(place, Entry), Vector2.Distance(place, Exit));
        var edge = 88 + 22 * Noise.At(at / 35);
        return Math.Clamp(MathF.Max(woods, 1 - SmoothStep(170, 330, hole)), 0, 1)
            * SmoothStep(edge - 8, edge + 8, hole)
            * SmoothStep(WaterLevel + 1.5f, WaterLevel + 6, height);
    }

    /// <summary>How much snow lies at a place, from 0 to 1.</summary>
    /// <param name="height">Its altitude.</param>
    public static float SnowAt(float height) => SmoothStep(820, 1420, height);

    private static float MountainAt(float outside, Vector3 at)
    {
        var share = 1 - outside / PeakReach;
        if (share <= 0)
        {
            return 0;
        }

        // Ridges run down from the peak, which itself stays where it is: folded noise has sharp edges. It is bent, so that
        // they branch and don't lie in rows.
        var bent =
            at
            + new Vector3(
                Noise.Layers(at / 300, 2),
                0,
                Noise.Layers((at / 300) + new Vector3(9, 4, 7), 2)
            ) * 130;
        var ridges = 1 - 3.2f * MathF.Abs(Noise.Layers(bent / 560, 5));
        var cliffs = 1 - 3.2f * MathF.Abs(Noise.Layers(bent / 210, 4));
        var free = SmoothStep(0, 0.14f, outside / PeakReach);
        var cone = PeakHeight * MathF.Pow(share, 1.6f);
        var rough = (250 * ridges + 85 * cliffs) * free * SmoothStep(0, 0.35f, share);
        return MathF.Max(0, cone + rough);
    }

    private static float DistanceToWater(Vector2 place, Vector3 at)
    {
        var nearest = float.MaxValue;
        for (var i = 0; i + 1 < River.Length; i++)
        {
            var way = River[i + 1] - River[i];
            var share = Math.Clamp(Vector2.Dot(place - River[i], way) / way.LengthSquared(), 0, 1);
            nearest = MathF.Min(nearest, Vector2.Distance(place, River[i] + way * share));
        }

        // it meanders, which also rounds the corners between its pieces
        nearest = MathF.Max(0, nearest + 60 * Noise.Layers(at / 230, 3));
        var lake = (((place - Lake) / LakeSize).Length() - 1) * LakeSize.X;
        return MathF.Min(nearest, MathF.Max(0, lake + 45 * Noise.Layers(at / 160, 3)));
    }

    /// <summary>Where the tube's axis goes through the ground.</summary>
    private static Vector2 HoleAt(Track track, float distance)
    {
        var frame = track.FrameAt(distance);
        var axis = frame.Position + frame.Up * GlorysAscent.TubeRadius;
        return new Vector2(axis.X, axis.Z);
    }

    private static float SmoothStep(float from, float to, float value)
    {
        var share = Math.Clamp((value - from) / (to - from), 0, 1);
        return share * share * (3 - 2 * share);
    }
}
