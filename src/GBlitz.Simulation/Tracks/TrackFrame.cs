using System.Numerics;

namespace GBlitz.Simulation.Tracks;

/// <summary>The track's position and orientation at one point of the centre line.</summary>
/// <param name="Position">On the centre line, at surface level.</param>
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
    /// <summary>Towards the right edge.</summary>
    public Vector3 Right => Vector3.Cross(Forward, Up);
}

/// <summary>A point in space, as seen from the track.</summary>
/// <param name="Distance">Along the centre line, from the start line.</param>
/// <param name="Lateral">Across the track; positive is right.</param>
/// <param name="Height">Above the surface.</param>
/// <param name="Frame">The track there.</param>
public readonly record struct TrackLocation(
    float Distance,
    float Lateral,
    float Height,
    TrackFrame Frame
);
