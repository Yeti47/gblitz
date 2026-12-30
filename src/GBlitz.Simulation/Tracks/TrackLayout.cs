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

    /// <summary>Stretches without a surface, to be jumped across.</summary>
    public IReadOnlyList<TrackGap> Gaps { get; init; } = [];

    /// <summary>Things in the way, to be avoided or jumped over.</summary>
    public IReadOnlyList<Obstacle> Obstacles { get; init; } = [];

    /// <summary>Blades that swing across the track.</summary>
    public IReadOnlyList<Blade> Blades { get; init; } = [];

    /// <summary>Stretches that restore a glider's health.</summary>
    public IReadOnlyList<RechargeStrip> RechargeStrips { get; init; } = [];

    /// <summary>Places that speed a glider up.</summary>
    public IReadOnlyList<BoosterPad> BoosterPads { get; init; } = [];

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
    /// <summary>How far it takes to close, and again to open. Shorter, and the walls rise too fast to follow.</summary>
    public const float CurlLength = 150;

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
