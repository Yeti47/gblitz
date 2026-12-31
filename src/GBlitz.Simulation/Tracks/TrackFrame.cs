using System.Numerics;

namespace GBlitz.Simulation.Tracks;

/// <summary>The track's position and orientation at one point of its surface.</summary>
/// <param name="Position">On the surface.</param>
/// <param name="Forward">Racing direction.</param>
/// <param name="Up">Away from the surface.</param>
/// <param name="Curvature">1 / radius in 1/m; positive bends to the right.</param>
/// <param name="HasSurface">False inside a gap.</param>
/// <param name="GravityUp">
/// The opposite of where things fall: straight up on ordinary stretches, away from the track where it holds gliders.
/// </param>
public readonly record struct TrackFrame(
    Vector3 Position,
    Vector3 Forward,
    Vector3 Up,
    float Curvature,
    bool HasSurface,
    Vector3 GravityUp
)
{
    // less than a radius of 10 km is flat, and dividing by it would only lose precision
    private const float MinCurl = 1e-4f;
    private const float ClosedTolerance = 0.01f; // radians

    /// <summary>Towards the right edge.</summary>
    public Vector3 Right => Vector3.Cross(Forward, Up);

    /// <summary>
    /// How much the surface bends across the track, as 1 / radius in 1/m. 0 is flat; above, the edges curl upwards, as
    /// they do in a tube.
    /// </summary>
    public float Curl { get; init; }

    /// <summary>Distance from the middle to either edge, measured along the surface.</summary>
    public float HalfWidth { get; init; }

    /// <summary>Whether the surface bends across.</summary>
    public bool IsCurled => Curl > MinCurl;

    /// <summary>The edges meet overhead: there are no edges any more.</summary>
    public bool IsClosed => IsCurled && Curl * HalfWidth > MathF.PI - ClosedTolerance;

    /// <summary>The surface beside this place. Only meaningful for a frame in the middle of the track.</summary>
    /// <param name="lateral">How far to the right, along the surface.</param>
    /// <returns>The frame there, tilted with the surface.</returns>
    public TrackFrame At(float lateral)
    {
        if (!IsCurled)
        {
            return this with { Position = Position + Right * lateral };
        }

        var angle = lateral * Curl;
        var (sin, cos) = MathF.SinCos(angle);
        // turning about the racing direction leads to the right, and the walls on the right face left
        var tilt = Quaternion.CreateFromAxisAngle(Forward, -angle);
        return this with
        {
            Position = Position + (Right * sin + Up * (1 - cos)) / Curl,
            Up = Up * cos - Right * sin,
            GravityUp = Vector3.Transform(GravityUp, tilt),
        };
    }

    /// <summary>
    /// The inverse of <see cref="At"/>, for a point near this cross-section. Only meaningful for a frame in the middle of
    /// the track.
    /// </summary>
    /// <param name="point">The point.</param>
    /// <returns>How far right of the middle it is along the surface, and how high above the surface.</returns>
    public (float Lateral, float Height) Project(Vector3 point)
    {
        var offset = point - Position;
        var across = Vector3.Dot(offset, Right);
        var above = Vector3.Dot(offset, Up);
        if (!IsCurled)
        {
            return (across, above);
        }

        var radius = 1 / Curl;
        var toAxis = radius - above;
        return (
            MathF.Atan2(across, toAxis) * radius,
            radius - MathF.Sqrt(across * across + toAxis * toAxis)
        );
    }

    /// <summary>How far apart two places across the track are. In a closed tube, the shorter way around counts.</summary>
    /// <param name="from">Lateral position.</param>
    /// <param name="to">Another one.</param>
    /// <returns>The distance, positive when the second is to the right.</returns>
    public float Across(float from, float to) =>
        IsClosed ? MathF.IEEERemainder(to - from, MathF.Tau / Curl) : to - from;
}

/// <summary>A point in space, as seen from the track.</summary>
/// <param name="Distance">Along the centre line, from the start line.</param>
/// <param name="Lateral">Across the track, along its surface; positive is right.</param>
/// <param name="Height">Above the surface.</param>
/// <param name="Frame">The surface right below: tilted with it, and positioned on it.</param>
/// <param name="Road">Which road it is on: 0 is the lap itself, 1 its first shortcut, and so on.</param>
public readonly record struct TrackLocation(
    float Distance,
    float Lateral,
    float Height,
    TrackFrame Frame,
    int Road = 0
);
