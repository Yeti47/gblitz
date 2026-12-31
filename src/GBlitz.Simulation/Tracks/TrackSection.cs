using System.Numerics;

namespace GBlitz.Simulation.Tracks;

/// <summary>
/// A stretch of track, described by how it bends instead of where it goes. Much easier than coordinates for loops, dives,
/// and twists. All angles are in degrees, relative to where the stretch begins, and build up and end gently.
/// </summary>
/// <param name="Length">In metres.</param>
public readonly record struct TrackSection(float Length)
{
    // of a section: how much of it a bend takes to build up, and again to end
    private const float Easing = 0.3f;
    private const float Step = 1; // metres
    private const float PointSpacing = 15; // a loop's bends are still round at this distance

    /// <summary>How far it bends to the right, as seen from the track.</summary>
    public float Turn { get; init; }

    /// <summary>How far it bends upwards, as seen from the track. A loop has 360 degrees.</summary>
    public float Climb { get; init; }

    /// <summary>
    /// How far the surface twists to the right about itself, while bends and climbs stay relative to the level ground: a
    /// corkscrew. Unlike with <see cref="Roll"/>, the way it goes doesn't change. Needs <see cref="IsHeld"/>, and should add
    /// up to full turns, or whatever comes next starts from a tilted surface. Together with <see cref="Climb"/>, it winds the
    /// surface around a loop.
    /// </summary>
    public float Twist { get; init; }

    /// <summary>How far it twists to the right.</summary>
    public float Roll { get; init; }

    /// <summary>
    /// How far it turns to the right about a vertical axis, keeping its slope and the tilt of its surface: a spiral stair.
    /// Rolled onto its side first, with the surface facing away from the axis, it climbs the wall of a tower. Unlike with
    /// <see cref="Turn"/>, the bend is as strong from beginning to end, so it is a circle as seen from above. The radius
    /// follows from the length. Needs <see cref="IsHeld"/>.
    /// </summary>
    public float Spiral { get; init; }

    /// <summary>How far it moves to the right without turning there, in metres. Keeps a loop's end off its beginning.</summary>
    public float Drift { get; init; }

    /// <summary>The track holds gliders here, whichever way is up. See <see cref="TrackPoint.Up"/>.</summary>
    public bool IsHeld { get; init; }

    /// <summary>Finds the points of consecutive sections.</summary>
    /// <param name="start">Where the first one begins, heading for +Z.</param>
    /// <param name="sections">The sections.</param>
    /// <returns>Points along them. The end of the last section is not included.</returns>
    public static IEnumerable<TrackPoint> Plot(Vector3 start, IReadOnlyList<TrackSection> sections)
    {
        var position = start;
        var (forward, up) = (Vector3.UnitZ, Vector3.UnitY);
        foreach (var section in sections)
        {
            if (!section.IsHeld)
            {
                // ordinary stretches are level across, except for the banking that the track adds itself
                up = Vector3.Normalize(Vector3.UnitY - forward * forward.Y);
            }

            var steps = (int)MathF.Ceiling(section.Length / Step);
            var length = section.Length / steps;
            var stride = Math.Max(1, (int)(PointSpacing / length));
            var twist = 0f;
            for (var i = 0; i < steps; i++)
            {
                // not too close to the next section's first point, which would dent the curve
                if (i % stride == 0 && (i == 0 || steps - i > stride / 2))
                {
                    yield return new TrackPoint(position.X, position.Y, position.Z)
                    {
                        Up = section.IsHeld ? Rotate(up, forward, twist) : null,
                    };
                }

                if (section.Turn != 0 && (section.Twist != 0 || !section.IsHeld))
                {
                    // Turning about a tilted axis would tilt the whole bend: down in its first half, and up again in the
                    // second. Keeping the axis level across keeps the slope.
                    up = Vector3.Normalize(Vector3.UnitY - forward * forward.Y);
                }

                var share = Strength((i + 0.5f) / steps) / steps;
                var right = Vector3.Cross(forward, up);
                var bend =
                    section.Spiral != 0
                        ? Rotation(Vector3.UnitY, -section.Spiral / steps)
                        : Rotation(up, -section.Turn * share)
                            * Rotation(right, section.Climb * share)
                            * Rotation(forward, section.Roll * share);
                var next = Vector3.Normalize(Vector3.Transform(forward, bend));
                position +=
                    Vector3.Normalize(forward + next) * length + right * (section.Drift * share);
                up = Vector3.Transform(up, bend);
                up = Vector3.Normalize(up - next * Vector3.Dot(up, next));
                forward = next;
                twist += section.Twist * share;
            }
        }
    }

    /// <summary>How strong a bend is at a share of the section: 1 on average.</summary>
    private static float Strength(float share) =>
        Math.Clamp(MathF.Min(share, 1 - share) / Easing, 0, 1) / (1 - Easing);

    private static Vector3 Rotate(Vector3 vector, Vector3 axis, float degrees) =>
        degrees == 0 ? vector : Vector3.Transform(vector, Rotation(axis, degrees));

    private static Quaternion Rotation(Vector3 axis, float degrees) =>
        Quaternion.CreateFromAxisAngle(axis, degrees * MathF.PI / 180);
}
