namespace GBlitz.Simulation.Tracks;

/// <summary>
/// A big fan that turns inside of a tube, about its axis. Its blades reach from there to the wall, and are as solid as any
/// other <see cref="Obstacle"/>. Where they are depends on the race time alone, as for a <see cref="Blade"/>.
/// </summary>
/// <param name="Distance">Where it is along the track, in metres from the start line. The tube has to be closed there.</param>
/// <param name="Radius">Of the tube.</param>
/// <param name="Width">Of a blade, measured along the wall. Towards the axis, it is narrower.</param>
/// <param name="Thickness">Size along the track.</param>
/// <param name="Period">Seconds for a full turn. As seen while racing towards it, it goes from the floor to the right.</param>
public readonly record struct Fan(
    float Distance,
    float Radius,
    float Width,
    float Thickness,
    float Period
)
{
    /// <summary>How many blades it has, evenly spaced.</summary>
    public const int Blades = 3;

    /// <summary>Which way the first blade points.</summary>
    /// <param name="time">Seconds since the start signal.</param>
    /// <returns>The angle in radians: 0 is towards the floor, and positive is to the right of it.</returns>
    public float AngleAt(float time) => time % Period / Period * MathF.Tau;

    /// <summary>A blade as an obstacle, where it is at a moment.</summary>
    /// <param name="blade">Which one, from 0.</param>
    /// <param name="time">Seconds since the start signal.</param>
    /// <returns>The obstacle.</returns>
    public Obstacle BladeAt(int blade, float time)
    {
        var angle = AngleAt(time) + blade * MathF.Tau / Blades;
        var lateral = MathF.IEEERemainder(angle, MathF.Tau) * Radius;
        return new Obstacle(Distance, lateral, Thickness, Width, Radius);
    }
}
