using System.Numerics;

namespace GBlitz.Simulation.Tracks;

/// <summary>How a track is laid out: what a designer decides. <see cref="Track"/> turns it into a surface.</summary>
public sealed record TrackLayout
{
    /// <summary>The track's name, as shown to players.</summary>
    public required string Name { get; init; }

    /// <summary>
    /// The centre line, as a closed curve through these points. The start line is at the first one, and
    /// gliders race towards the second.
    /// </summary>
    public required IReadOnlyList<TrackPoint> Points { get; init; }

    /// <summary>Distance from the centre line to either edge.</summary>
    public float HalfWidth { get; init; } = 13;

    /// <summary>Stretches that curl up into a tube, which gliders drive through on the inside.</summary>
    public IReadOnlyList<Tube> Tubes { get; init; } = [];

    /// <summary>Stretches where the track is wider.</summary>
    public IReadOnlyList<WideStretch> WideStretches { get; init; } = [];

    /// <summary>Roads that leave the lap, and come back to it further on.</summary>
    public IReadOnlyList<Shortcut> Shortcuts { get; init; } = [];

    /// <summary>Stretches without a surface, to be jumped across.</summary>
    public IReadOnlyList<TrackGap> Gaps { get; init; } = [];

    /// <summary>Things in the way, to be avoided or jumped over.</summary>
    public IReadOnlyList<Obstacle> Obstacles { get; init; } = [];

    /// <summary>Blades that swing across the track.</summary>
    public IReadOnlyList<Blade> Blades { get; init; } = [];

    /// <summary>Fans that turn inside of tubes.</summary>
    public IReadOnlyList<Fan> Fans { get; init; } = [];

    /// <summary>Stretches that restore a glider's health.</summary>
    public IReadOnlyList<RechargeStrip> RechargeStrips { get; init; } = [];

    /// <summary>Places that speed a glider up.</summary>
    public IReadOnlyList<BoosterPad> BoosterPads { get; init; } = [];

    /// <summary>Surfaces that burn whoever drives on them.</summary>
    public IReadOnlyList<HazardStrip> HazardStrips { get; init; } = [];

    /// <summary>Lightning in the way.</summary>
    public IReadOnlyList<ElectricField> ElectricFields { get; init; } = [];

    /// <summary>Surfaces that hold gliders back.</summary>
    public IReadOnlyList<MagneticStrip> MagneticStrips { get; init; } = [];

    /// <summary>Rings in the air that speed up whoever flies through them.</summary>
    public IReadOnlyList<BoosterRing> BoosterRings { get; init; } = [];

    /// <summary>Rocks in the air, usually above a gap, to be flown around.</summary>
    public IReadOnlyList<FloatingRock> Rocks { get; init; } = [];
}

/// <summary>A place that the centre line passes through.</summary>
/// <param name="X">To the left of a glider at the start line, in metres.</param>
/// <param name="Y">Altitude.</param>
/// <param name="Z">In the racing direction at the start line.</param>
public readonly record struct TrackPoint(float X, float Y, float Z)
{
    /// <summary>
    /// Away from the surface, where the track holds gliders by itself: on walls, in loops, and upside down. There, they
    /// fall towards the track, wherever that is. Null for an ordinary stretch with ordinary gravity.
    /// </summary>
    public Vector3? Up { get; init; }

    /// <summary>The place.</summary>
    public Vector3 Position => new(X, Y, Z);
}

/// <summary>
/// A stretch where the surface curls up until its edges meet overhead, and unrolls again. Inside, "down" is towards the
/// wall, so a glider can drive all the way around.
/// </summary>
/// <param name="Start">Where it begins to curl, in metres from the start line.</param>
/// <param name="Length">From there to where it is flat again, including both transitions.</param>
/// <param name="Radius">
/// Of the closed tube, from its axis to the wall. 12 m is about 75 m around, almost three times the width of a flat track.
/// </param>
public readonly record struct Tube(float Start, float Length, float Radius = 12)
{
    /// <summary>
    /// How far it takes to close, and again to open. Shorter, and the walls rise too fast to follow. Wide tubes need more.
    /// </summary>
    public float CurlLength { get; init; } = 150;

    /// <summary>Where it is flat again.</summary>
    public float End => Start + Length;

    /// <summary>How far the surface has curled up at a distance from the start line: 0 is flat, 1 is closed.</summary>
    public float ClosureAt(float distance)
    {
        var share = Math.Clamp(MathF.Min(distance - Start, End - distance) / CurlLength, 0, 1);
        return share * share * (3 - 2 * share);
    }
}

/// <summary>A stretch where the track is wider, like a slope to ski down.</summary>
/// <param name="Start">Where it begins to widen, in metres from the start line.</param>
/// <param name="Length">From there to where it is as narrow as before, including both transitions.</param>
/// <param name="HalfWidth">Distance from the centre line to either edge, between the transitions.</param>
public readonly record struct WideStretch(float Start, float Length, float HalfWidth)
{
    /// <summary>
    /// How far it takes to widen, and again to narrow. Shorter, and the rails close in faster than a glider can move aside.
    /// </summary>
    public const float EaseLength = 180;

    /// <summary>Where the track is as narrow as before.</summary>
    public float End => Start + Length;

    /// <summary>How much of the additional width there is at a distance from the start line, from 0 to 1.</summary>
    public float ShareAt(float distance)
    {
        var share = Math.Clamp(MathF.Min(distance - Start, End - distance) / EaseLength, 0, 1);
        return share * share * (3 - 2 * share);
    }
}

/// <summary>
/// A road that leaves the lap, and comes back to it further on. It is as smooth and as level as possible: straight, if both
/// ends lie on a line. Where it branches off, the lap should have <see cref="WideStretch"/>es, to make room for both.
/// Progress on it counts like that on the stretch it skips.
/// </summary>
/// <param name="Start">Where it leaves, in metres from the start line. The lap has to be level there.</param>
/// <param name="End">Where it is back.</param>
/// <param name="Lateral">Its centre across the lap at both ends; positive is right.</param>
/// <param name="HalfWidth">Distance from its centre line to either edge.</param>
public readonly record struct Shortcut(float Start, float End, float Lateral, float HalfWidth)
{
    /// <summary>Within this distance of either end, the lap doesn't lean into its bends, so that both surfaces meet.</summary>
    public const float JunctionLength = 200;

    private const float EndMargin = 12; // several steps, even at the highest speed
    private const float EaseLength = 100; // how long it takes to lean again

    /// <summary>Whether a place is far enough from both ends to still be on it a moment later.</summary>
    /// <param name="distance">Progress on the lap.</param>
    public bool IsWellInside(float distance) =>
        distance > Start + EndMargin && distance < End - EndMargin;

    /// <summary>How level the lap has to be at a distance from the start line, from 0 to 1.</summary>
    public float LevelAt(float distance)
    {
        var toStart = distance < Start ? Start - distance : distance - Start - JunctionLength;
        var toEnd = distance > End ? distance - End : End - JunctionLength - distance;
        var share = Math.Clamp(1 - MathF.Min(toStart, toEnd) / EaseLength, 0, 1);
        return share * share * (3 - 2 * share);
    }
}

/// <summary>A hole across the whole width of the track.</summary>
/// <param name="Start">Where it begins, in metres from the start line.</param>
/// <param name="Length">How far it is to the other side.</param>
public readonly record struct TrackGap(float Start, float Length)
{
    /// <summary>Where the surface begins again.</summary>
    public float End => Start + Length;
}

/// <summary>A block standing on the track.</summary>
/// <param name="Distance">Its centre along the track, in metres from the start line.</param>
/// <param name="Lateral">Its centre across the track; positive is right.</param>
/// <param name="Length">Size along the track.</param>
/// <param name="Width">Size across the track.</param>
/// <param name="Height">How high it reaches above the surface.</param>
public readonly record struct Obstacle(
    float Distance,
    float Lateral,
    float Length,
    float Width,
    float Height
)
{
    private const float MaxJump = 3; // a full charge lifts a glider about 5 m, but only for a moment

    /// <summary>Low enough to fly over with a jump. Anything taller is meant to be passed by.</summary>
    public bool IsJumpable => Height <= MaxJump;
}

/// <summary>A lane on the surface that restores the health of gliders driving on it.</summary>
/// <param name="Start">Where it begins, in metres from the start line.</param>
/// <param name="Length">Size along the track.</param>
/// <param name="Lateral">Its centre across the track; positive is right.</param>
/// <param name="Width">Size across the track.</param>
public readonly record struct RechargeStrip(float Start, float Length, float Lateral, float Width);

/// <summary>A field on the surface that pushes gliders forward when they drive over it.</summary>
/// <param name="Start">Where it begins, in metres from the start line.</param>
/// <param name="Length">Size along the track.</param>
/// <param name="Lateral">Its centre across the track; positive is right.</param>
/// <param name="Width">Size across the track.</param>
public readonly record struct BoosterPad(float Start, float Length, float Lateral, float Width);

/// <summary>A field on the surface that costs gliders health while they drive on it. Flying over it is harmless.</summary>
/// <param name="Start">Where it begins, in metres from the start line.</param>
/// <param name="Length">Size along the track. On a shortcut, both count as progress on the lap.</param>
/// <param name="Lateral">Its centre across the road; positive is right.</param>
/// <param name="Width">Size across the road.</param>
/// <param name="Road">Which road it is on: 0 is the lap, 1 the first shortcut.</param>
public readonly record struct HazardStrip(
    float Start,
    float Length,
    float Lateral,
    float Width,
    int Road = 0
);

/// <summary>
/// A magnetic field on the surface. It slows gliders down, and pulls at those above it: jumps are lower and shorter there.
/// Its force fades with the height, and the hover-boosters work against some of it.
/// </summary>
/// <param name="Start">Where it begins, in metres from the start line.</param>
/// <param name="Length">Size along the track. On a shortcut, both count as progress on the lap.</param>
/// <param name="Lateral">Its centre across the road; positive is right.</param>
/// <param name="Width">Size across the road.</param>
/// <param name="Road">Which road it is on: 0 is the lap, 1 the first shortcut.</param>
public readonly record struct MagneticStrip(
    float Start,
    float Length,
    float Lateral,
    float Width,
    int Road = 0
);

/// <summary>A ring in the air. Whoever flies through it is pushed forward, as if by a booster pad. It is always upright.</summary>
/// <param name="Distance">Its centre along the track, in metres from the start line.</param>
/// <param name="Lateral">Its centre across the track; positive is right.</param>
/// <param name="Height">Its centre above the centre line, which continues through gaps.</param>
/// <param name="Radius">Of its opening.</param>
public readonly record struct BoosterRing(
    float Distance,
    float Lateral,
    float Height,
    float Radius
);

/// <summary>A rock that floats in place. Only gliders in the air can hit it: it has to be high enough to drive below.</summary>
/// <param name="Distance">Its centre along the track, in metres from the start line.</param>
/// <param name="Lateral">Its centre across the track; positive is right.</param>
/// <param name="Height">Its centre above the centre line, which continues through gaps.</param>
/// <param name="Radius">Its size.</param>
public readonly record struct FloatingRock(
    float Distance,
    float Lateral,
    float Height,
    float Radius
);
