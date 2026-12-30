using System.Numerics;
using GBlitz.Features.Tracks.Rocks;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Peak;

/// <summary>
/// The ground of Blizzard Peak: a frozen lake with rocky, snow-covered shores, two hills with the glacier between them, and
/// the mountain that the track climbs and leads through. The track is cut into all of it.
/// </summary>
internal sealed class PeakField
{
    /// <summary>Altitude of the lake's ice. The track's lowest point is just below 0.</summary>
    public const float LakeLevel = -12;

    /// <summary>Where the spirit sits.</summary>
    public static readonly Vector2 Throne = new(-400, 2000);

    /// <summary>The middle of the mountain.</summary>
    public static readonly Vector2 Summit = new(1490, 905);

    /// <summary>How high the seat of the spirit is.</summary>
    public const float ThroneAltitude = 144;

    private const float SummitHeight = 540;
    private const float SummitReach = 415;
    private const float ThroneSeat = 235; // around its middle, the hill is flat
    private const float ThroneReach = 260; // farther down, on the slopes

    private const float TrackRoom = 8; // below the track's surface, where it runs on pillars
    private const float SnowRoom = 3.4f; // where it lies in the snow; less, and landing gliders would already touch it
    private const float Trench = 9; // beside the track's edges, before the ground may rise
    private const float TrenchSlope = 0.55f;
    private const float BankSlope = 0.6f; // down from a track that lies in the snow
    private const float MouthHeight = 29; // of the rock right above both ends of the cave
    private const float MouthSlope = 1.7f;
    private const float MouthReach = 190;
    private const float CaveCover = 40; // above the track, everywhere along the cave

    private const float SampleSpacing = 6; // along the track
    private const float BucketSize = 96;
    private const float Reach = 200; // farther from the track than this, it shapes nothing
    private const float WallRise = 250;
    private const float WallRun = 900; // from the foot of the mountains all around to their crest

    // Open ice, far below the track: around the hairpin, to fly across it and to swing out wide around its tip, and
    // under the straight behind it, where those who jump from the bend before it come down.
    private static readonly (Vector2 Low, Vector2 High)[] OpenIce =
    [
        (new(60, 60), new(900, 480)),
        (new(620, -260), new(880, 120)),
    ];

    private readonly Dictionary<(int, int), List<Sample>> _line = [];
    private readonly Mouth[] _mouths;

    /// <summary>Shapes the ground around a track.</summary>
    /// <param name="track">The track, which has to stay above it.</param>
    public PeakField(Track track)
    {
        const float start = BlizzardPeak.CaveStart;
        const float end = BlizzardPeak.CaveEnd;
        Cave = new CaveShape(track, start, end);
        _mouths =
        [
            new(
                track.FrameAt(start).Position,
                Vector2.Normalize(Flat(track.FrameAt(start).Forward))
            ),
            new(track.FrameAt(end).Position, -Vector2.Normalize(Flat(track.FrameAt(end).Forward))),
        ];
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
            if (!_line.TryGetValue(bucket, out var samples))
            {
                _line[bucket] = samples = [];
            }

            samples.Add(
                new Sample(
                    frame.Position,
                    frame.Forward,
                    frame.Right,
                    frame.HalfWidth,
                    IsInCave: distance is > start and < end,
                    Embedding: EmbeddingAt(distance)
                )
            );
        }

        Area = (low, high);
    }

    /// <summary>The glacier.</summary>
    public GlacierShape Glacier { get; } = new();

    /// <summary>The cave through the mountain.</summary>
    public CaveShape Cave { get; }

    /// <summary>Corners of the area that the track covers, seen from above.</summary>
    public (Vector2 Low, Vector2 High) Area { get; }

    /// <summary>Whether a face of the ground would close one of the cave's ends.</summary>
    /// <param name="corners">Its corners, seen from above.</param>
    /// <returns>True if there has to be a hole instead.</returns>
    public bool IsMouth(ReadOnlySpan<Vector2> corners)
    {
        const float halfWidth = 19;
        const float depth = 14;
        foreach (var mouth in _mouths)
        {
            var (isBefore, isBehind, isNear) = (false, false, false);
            foreach (var corner in corners)
            {
                var inward = Vector2.Dot(corner - Flat(mouth.Place), mouth.Inward);
                var aside = MathF.Abs(Cross(corner - Flat(mouth.Place), mouth.Inward));
                isBefore |= inward <= 0;
                isBehind |= inward > 0;
                isNear |= aside < halfWidth && MathF.Abs(inward) < depth;
            }

            if (isBefore && isBehind && isNear)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The ground at a place, which is below <see cref="LakeLevel"/> where there is the lake. Without the glacier.
    /// </summary>
    /// <param name="place">The place, seen from above.</param>
    /// <returns>The altitude.</returns>
    public float HeightAt(Vector2 place)
    {
        var at = new Vector3(place.X, 0, place.Y);
        var rough = Noise.Layers(at / 70, 3); // no finer: the ground's grid couldn't show it
        var jagged = MathF.Max(0, 1 - MathF.Abs(Noise.Layers(at / 210, 4)) * 3.2f);

        // shores and islands
        var height = LakeLevel - 11 + 74 * Noise.Layers(at / 360, 3) + 7 * rough;
        // crags on some of them
        var crags = Math.Clamp(Noise.Layers(at / 520 + new Vector3(3, 0, 8), 2) * 3.5f, 0, 1);
        height += crags * jagged * jagged * 46;

        // the hills that the glacier comes from
        height = MathF.Max(height, Hill(place, new(385, -150), 205, 112) + 14 * rough);
        height = MathF.Max(height, Hill(place, new(440, 700), 215, 116) + 14 * rough);

        // the mountain
        var fromSummit = Vector2.Distance(place, Summit);
        var shape = MathF.Exp(-MathF.Pow(fromSummit / SummitReach, 2));
        var peak = SummitHeight * shape;
        // ridges run down its flanks, with gullies full of snow between them
        var away = place - Summit;
        var around = MathF.Atan2(away.Y, away.X);
        var flank = MathF.Abs(MathF.Sin(around * 3.5f + 2.2f * Noise.Layers(at / 300, 3)));
        peak *= 0.84f + 0.26f * (1 - flank) + 0.16f * jagged;
        height = MathF.Max(height, peak + 46 * rough * MathF.Min(1, shape * 4) - 14);

        // mountains all around, open towards the spirit
        var outside = Vector2.Max(Vector2.Max(Area.Low - place, place - Area.High), Vector2.Zero);
        var way = outside.Length() - 170 + 260 * Noise.Layers(at / 620, 2);
        if (way > 0)
        {
            // wider and smoother than what is close by: out there, the ground's grid is coarse
            var ridge = MathF.Max(0, 1 - MathF.Abs(Noise.Layers(at / 560, 3)) * 2.6f);
            var rise = SmoothStep(0, WallRun, way) * ClosureAt(place);
            height = MathF.Max(height, rise * WallRise * (0.28f + ridge * ridge) - 14);
        }

        var fromSeat = MathF.Max(0, Vector2.Distance(place, Throne) - ThroneSeat);
        var fall = MathF.Exp(-fromSeat * fromSeat / (ThroneReach * ThroneReach));
        var hill = LakeLevel - 6 + (ThroneAltitude - LakeLevel + 6) * fall;
        height = MathF.Max(height, hill + 30 * rough * MathF.Min(1, fromSeat / 100));

        height = MathF.Min(height, float.Lerp(LakeLevel - 2, height, FromOpenIce(place)));

        return CutTrack(place, height, rough);
    }

    /// <summary>What gliders can't get through: the ground, the glacier, or the lake.</summary>
    /// <param name="place">The place, seen from above.</param>
    /// <returns>The altitude of the highest of them.</returns>
    public float SolidAt(Vector2 place) =>
        MathF.Max(MathF.Max(HeightAt(place), Glacier.HeightAt(place)), LakeLevel);

    /// <summary>How far the track lies in the snow, from 0 (on pillars) to 1.</summary>
    private static float EmbeddingAt(float distance)
    {
        const float climb = BlizzardPeak.ClimbStart;
        const float run = 260;
        return SmoothStep(climb, climb + run, distance)
            * (1 - SmoothStep(BlizzardPeak.SlopeEnd - run, BlizzardPeak.SlopeEnd, distance));
    }

    /// <summary>Whether mountains may stand in this direction, from 0 to 1: nothing hides the spirit.</summary>
    private static float ClosureAt(Vector2 place)
    {
        var from = new Vector2(150, 300);
        var axis = Throne - from;
        var share = Vector2.Dot(place - from, axis) / axis.LengthSquared();
        if (share is < 0 or > 1.25f)
        {
            return 1;
        }

        var aside = MathF.Abs(Cross(place - from, Vector2.Normalize(axis)));
        return SmoothStep(330, 700, aside);
    }

    /// <summary>How far away a place is from the ice that has to stay open: 0 is on it, and 1 well outside.</summary>
    /// <param name="place">The place, seen from above.</param>
    /// <returns>The share.</returns>
    public static float FromOpenIce(Vector2 place)
    {
        const float fade = 90;
        var closest = float.MaxValue;
        foreach (var (low, high) in OpenIce)
        {
            var outside = Vector2.Max(Vector2.Max(low - place, place - high), Vector2.Zero);
            closest = MathF.Min(closest, outside.Length());
        }

        return SmoothStep(0, fade, closest);
    }

    /// <summary>Lowers the ground where the track is in the way, and raises it where the track lies in the snow.</summary>
    private float CutTrack(Vector2 place, float height, float rough)
    {
        var (inside, overMouth) = MouthAt(place);
        var (column, row) = Bucket(place);
        const int reach = (int)(Reach / BucketSize) + 1;
        var (ridge, limit) = (float.MinValue, float.MaxValue);
        for (var x = column - reach; x <= column + reach; x++)
        {
            for (var z = row - reach; z <= row + reach; z++)
            {
                if (!_line.TryGetValue((x, z), out var samples))
                {
                    continue;
                }

                foreach (var sample in samples)
                {
                    var (surface, beyond) = sample.Beside(place);
                    if (sample.IsInCave)
                    {
                        ridge = MathF.Max(ridge, surface + CaveCover - beyond * 0.9f);
                        continue;
                    }

                    var clear = MathF.Max(0, beyond - Trench);
                    var room = float.Lerp(TrackRoom, SnowRoom, sample.Embedding);
                    limit = MathF.Min(limit, surface - room + clear * TrenchSlope);
                    if (sample.Embedding > 0)
                    {
                        var drop = float.Lerp(45, SnowRoom, sample.Embedding);
                        ridge = MathF.Max(ridge, surface - drop - clear * BankSlope);
                    }
                }
            }
        }

        if (inside)
        {
            limit = MathF.Max(limit, overMouth);
        }

        height = MathF.Max(height, ridge + 2 * rough);
        return MathF.Min(height, limit);
    }

    /// <summary>
    /// Whether a place is above the cave rather than before one of its ends, where the ground is cut away. Right behind a
    /// mouth, it is just high enough to go over it.
    /// </summary>
    private (bool Inside, float Height) MouthAt(Vector2 place)
    {
        foreach (var mouth in _mouths)
        {
            var offset = place - Flat(mouth.Place);
            var inward = Vector2.Dot(offset, mouth.Inward);
            var aside = MathF.Abs(Cross(offset, mouth.Inward));
            if (inward is > 0 and < MouthReach && aside < MouthReach)
            {
                // right behind the arch it has to stay low, or the arch couldn't cover the hole
                var behind = MathF.Max(0, inward - 11);
                var rough = MathF.Max(
                    0,
                    0.2f + Noise.Layers(new Vector3(place.X, 60, place.Y) / 34, 3)
                );
                var height =
                    mouth.Place.Y
                    + MouthHeight
                    + behind * MouthSlope
                    + aside * 0.3f
                    + rough * MathF.Min(16, behind);
                return (true, height);
            }
        }

        return (false, 0);
    }

    private static float Hill(Vector2 place, Vector2 middle, float reach, float height) =>
        (height - LakeLevel) * MathF.Exp(-Vector2.DistanceSquared(place, middle) / (reach * reach))
        + LakeLevel
        - 6;

    private static float SmoothStep(float from, float to, float value)
    {
        var t = Math.Clamp((value - from) / (to - from), 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    private static (int, int) Bucket(Vector2 place) =>
        ((int)MathF.Floor(place.X / BucketSize), (int)MathF.Floor(place.Y / BucketSize));

    private static Vector2 Flat(Vector3 place) => new(place.X, place.Z);

    /// <summary>One of the cave's ends.</summary>
    /// <param name="Place">On the track.</param>
    /// <param name="Inward">Into the mountain, seen from above.</param>
    private readonly record struct Mouth(Vector3 Place, Vector2 Inward);

    private readonly record struct Sample(
        Vector3 Position,
        Vector3 Forward,
        Vector3 Right,
        float HalfWidth,
        bool IsInCave,
        float Embedding
    )
    {
        /// <summary>The altitude of the track where it is closest to a place, and how far that is beyond its edge.</summary>
        public (float Surface, float Beyond) Beside(Vector2 place)
        {
            var offset = place - Flat(Position);
            var (right, forward) = (Flat(Right), Flat(Forward));
            var across = Vector2.Dot(offset, right) / right.LengthSquared();
            var along = Vector2.Dot(offset, forward) / forward.LengthSquared();
            across = Math.Clamp(across, -HalfWidth, HalfWidth);
            along = Math.Clamp(along, -SampleSpacing, SampleSpacing);
            var beyond = (offset - right * across - forward * along).Length();
            return (Position.Y + Right.Y * across + Forward.Y * along, beyond);
        }
    }
}

/// <summary>What gliders can't fall through: snow, ice, and the walls of the cave.</summary>
/// <param name="field">The ground.</param>
internal sealed class PeakGround(PeakField field) : IGround
{
    /// <inheritdoc />
    public float ClearanceAt(Vector3 place) =>
        field.Cave.TryGetRoom(place, out var room)
            ? room
            : place.Y - field.SolidAt(new Vector2(place.X, place.Z));
}
