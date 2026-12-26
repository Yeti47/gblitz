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
    public required IReadOnlyList<Vector3> Points { get; init; }

    /// <summary>Distance from the centre line to either edge.</summary>
    public float HalfWidth { get; init; } = 13;

    /// <summary>Stretches without a surface, to be jumped across.</summary>
    public IReadOnlyList<TrackGap> Gaps { get; init; } = [];

    /// <summary>Things in the way, to be avoided or jumped over.</summary>
    public IReadOnlyList<Obstacle> Obstacles { get; init; } = [];

    /// <summary>Stretches that restore a glider's health.</summary>
    public IReadOnlyList<RechargeStrip> RechargeStrips { get; init; } = [];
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
);

/// <summary>A lane on the surface that restores the health of gliders driving on it.</summary>
/// <param name="Start">Where it begins, in metres from the start line.</param>
/// <param name="Length">Size along the track.</param>
/// <param name="Lateral">Its centre across the track; positive is right.</param>
/// <param name="Width">Size across the track.</param>
public readonly record struct RechargeStrip(float Start, float Length, float Lateral, float Width);
