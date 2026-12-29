using System.Numerics;
using GBlitz.Features.Tracks.Rocks;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Caldera;

/// <summary>
/// The ground of Ember Caldera: a volcano with its crater below the great leap, walls all around, and the floor of the
/// caldera between them, which lies under lava. The track is cut into all of it.
/// </summary>
internal sealed class CalderaField
{
    /// <summary>Altitude of the lava.</summary>
    public const float LavaLevel = 0;

    /// <summary>How far from the middle of its crater the volcano reaches.</summary>
    public const float VolcanoRadius = 760;

    /// <summary>Size of the crater at its rim.</summary>
    public const float CraterRadius = 300;

    private const float CrestHeight = 215;
    private const float FloorDepth = 9; // below the lava, on average
    private const float WallHeight = 330;
    private const float WallRun = 520; // from the foot of the walls to their crest
    private const float TrackRoom = 6; // below the track's centre line
    private const float TiltedDip = 2; // how far an edge may lie below the middle before it is looked after itself
    private const float Trench = 30; // to each side of the track, the ground stays below it
    private const float TrenchSlope = 1.2f; // and rises like this beyond
    private const float RidgeDrop = 14; // high above the lava, the track runs along a ridge this far below it
    private const float RidgeSlope = 1.1f;
    private const float FlightRoom = 190; // to each side of the leap, nothing rises
    private const float FlightFloor = 26;
    private const float SampleSpacing = 8; // along the track
    private const float BucketSize = 128;
    private const float Reach = 320; // farther from the track than this, it shapes nothing

    private readonly Dictionary<(int, int), List<Vector3>> _line = [];
    private readonly List<Vector3> _lowEdges = [];
    private readonly Vector2 _low;
    private readonly Vector2 _high;
    private readonly Vector2 _leapStart;
    private readonly Vector2 _leapEnd;

    /// <summary>Shapes the ground around a track.</summary>
    /// <param name="track">The track, which has to stay above it.</param>
    public CalderaField(Track track)
    {
        var (low, high) = (new Vector2(float.MaxValue), new Vector2(float.MinValue));
        for (var distance = 0f; distance < track.Length; distance += SampleSpacing)
        {
            var frame = track.FrameAt(distance);
            var flat = Flat(frame.Position);
            (low, high) = (Vector2.Min(low, flat), Vector2.Max(high, flat));
            if (!frame.HasSurface)
            {
                continue;
            }

            var bucket = Bucket(flat);
            if (!_line.TryGetValue(bucket, out var places))
            {
                _line[bucket] = places = [];
            }

            places.Add(frame.Position);

            // where the road is tilted, its low edge reaches into the rock
            var dip = frame.Right * track.Layout.HalfWidth;
            if (MathF.Abs(dip.Y) > TiltedDip)
            {
                _lowEdges.Add(frame.Position - dip * MathF.Sign(dip.Y));
            }
        }

        (_low, _high) = (low, high);
        var leap = track.Layout.Gaps.MaxBy(gap => gap.Length);
        _leapStart = Flat(track.FrameAt(leap.Start).Position);
        _leapEnd = Flat(track.FrameAt(leap.End).Position);
        var middle = (_leapStart + _leapEnd) / 2;
        Crater = new Vector3(middle.X, LavaLevel, middle.Y);
    }

    /// <summary>The middle of the crater, on its lava.</summary>
    public Vector3 Crater { get; }

    /// <summary>Corners of the area the track covers, seen from above.</summary>
    public (Vector2 Low, Vector2 High) Area => (_low, _high);

    /// <summary>The ground at a place, which is below <see cref="LavaLevel"/> where there is lava.</summary>
    /// <param name="place">The place, seen from above.</param>
    /// <returns>The altitude.</returns>
    public float HeightAt(Vector2 place)
    {
        var at = new Vector3(place.X, 0, place.Y);
        // black islands in the lake, here and there
        var height = -FloorDepth + 34 * Noise.Layers(at / 170, 3);

        var rough = Noise.Layers(at / 95, 3); // no finer: the ground's grid couldn't show it
        var jagged = 1 - MathF.Abs(Noise.Layers(at / 240, 3)) * 2.4f;
        height = MathF.Max(height, VolcanoAt(place, rough, jagged));

        // the walls stand well clear of the track, and unevenly
        var outside = Vector2.Max(_low - place, place - _high);
        var way =
            Vector2.Max(outside, Vector2.Zero).Length()
            + MathF.Min(MathF.Max(outside.X, outside.Y), 0)
            - 150
            + 130 * Noise.Layers(at / 410, 3);
        if (way > 0)
        {
            var rise = SmoothStep(0, WallRun, way);
            height = MathF.Max(
                height,
                rise * WallHeight * (0.55f + 0.6f * MathF.Max(0, jagged)) + rough * 60 * rise
            );
        }

        // what flies must not hit anything
        var toLeap = DistanceToLeap(place);
        if (toLeap < FlightRoom * 1.6f)
        {
            var share = SmoothStep(FlightRoom, FlightRoom * 1.6f, toLeap);
            height = MathF.Min(height, float.Lerp(FlightFloor + 14 * rough, height, share));
        }

        return CutTrack(place, height, rough);
    }

    /// <summary>
    /// What gliders collide with. That is the ground, except where the road is tilted: there the rock is left to poke
    /// through it, which looks good, but must not count, or landing on that stretch would end like falling into it.
    /// </summary>
    /// <param name="place">The place, seen from above.</param>
    /// <returns>The altitude.</returns>
    public float SolidHeightAt(Vector2 place)
    {
        var height = HeightAt(place);
        foreach (var edge in _lowEdges)
        {
            var beyond = MathF.Max(0, Vector2.Distance(place, Flat(edge)) - Trench);
            height = MathF.Min(height, edge.Y - TrackRoom + beyond * TrenchSlope);
        }

        return height;
    }

    /// <summary>How far a place is from the middle of the crater, seen from above.</summary>
    public float FromCrater(Vector2 place) => Vector2.Distance(place, Flat(Crater));

    private float VolcanoAt(Vector2 place, float rough, float jagged)
    {
        var from = FromCrater(place);
        if (from >= VolcanoRadius)
        {
            return float.MinValue;
        }

        if (from >= CraterRadius)
        {
            // gullies run down its flanks
            var away = place - Flat(Crater);
            var around = MathF.Atan2(away.Y, away.X);
            var gully = MathF.Abs(MathF.Sin(around * 14 + rough * 6));
            var share = 1 - (from - CraterRadius) / (VolcanoRadius - CraterRadius);
            return share * MathF.Sqrt(share) * CrestHeight * (0.82f + 0.3f * jagged)
                + share * (26 * gully + 30 * rough)
                - 6;
        }

        // inside, it drops steeply into the lava
        var inner = SmoothStep(CraterRadius * 0.55f, CraterRadius, from);
        return float.Lerp(-FloorDepth, CrestHeight * (0.82f + 0.3f * jagged), inner)
            + 24 * rough * inner;
    }

    /// <summary>Lowers the ground where the track is in the way, and raises a ridge below it where it runs high.</summary>
    private float CutTrack(Vector2 place, float height, float rough)
    {
        var (column, row) = Bucket(place);
        const int reach = (int)(Reach / BucketSize) + 1;
        var (ridge, limit) = (float.MinValue, float.MaxValue);
        for (var x = column - reach; x <= column + reach; x++)
        {
            for (var z = row - reach; z <= row + reach; z++)
            {
                if (!_line.TryGetValue((x, z), out var points))
                {
                    continue;
                }

                foreach (var point in points)
                {
                    var aside = Vector2.Distance(place, Flat(point));
                    var beyond = MathF.Max(0, aside - Trench);
                    limit = MathF.Min(limit, point.Y - TrackRoom + beyond * TrenchSlope);
                    ridge = MathF.Max(ridge, point.Y - RidgeDrop - beyond * RidgeSlope);
                }
            }
        }

        if (ridge > LavaLevel)
        {
            height = MathF.Max(height, ridge + 14 * rough);
        }

        return MathF.Min(height, limit);
    }

    private float DistanceToLeap(Vector2 place)
    {
        var way = _leapEnd - _leapStart;
        var share = Math.Clamp(Vector2.Dot(place - _leapStart, way) / way.LengthSquared(), 0, 1);
        return Vector2.Distance(place, _leapStart + way * share);
    }

    private static (int, int) Bucket(Vector2 place) =>
        ((int)MathF.Floor(place.X / BucketSize), (int)MathF.Floor(place.Y / BucketSize));

    private static float SmoothStep(float from, float to, float value)
    {
        var t = Math.Clamp((value - from) / (to - from), 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static Vector2 Flat(Vector3 place) => new(place.X, place.Z);
}
