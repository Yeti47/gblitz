using System.Numerics;

namespace GBlitz.Simulation.Tracks;

/// <summary>
/// A katana that a statue swings across the track, again and again. It turns about a point, in the plane across the track.
/// Where it is depends on the race time alone, so its rhythm can be learned, and ghosts and replays meet it again.
/// <para>
/// Every cycle begins with the strike. Then the blade stays down, rises, and rests until the next one.
/// </para>
/// </summary>
public readonly record struct Blade
{
    /// <summary>How long it takes to come down.</summary>
    public const float StrikeSeconds = 0.45f;

    /// <summary>How long it takes to go back up.</summary>
    public const float ReturnSeconds = 0.9f;

    /// <summary>How long before a strike the statue gives it away.</summary>
    public const float WarningSeconds = 0.9f;

    // how far the blade is drawn back before it strikes, in degrees
    private const float WindUp = 8;

    /// <summary>Where it is along the track, in metres from the start line.</summary>
    public required float Distance { get; init; }

    /// <summary>The point it turns about, across the track; positive is right.</summary>
    public required float Pivot { get; init; }

    /// <summary>The height of that point above the surface.</summary>
    public required float Height { get; init; }

    /// <summary>From that point to the tip, in metres.</summary>
    public required float Length { get; init; }

    /// <summary>Its direction at rest, in degrees from straight up; positive is towards the right.</summary>
    public required float Raised { get; init; }

    /// <summary>Its direction after a strike.</summary>
    public required float Lowered { get; init; }

    /// <summary>From one strike to the next, in seconds.</summary>
    public required float Period { get; init; }

    /// <summary>When the first strike after the start signal begins, in seconds.</summary>
    public required float First { get; init; }

    /// <summary>How long it stays down.</summary>
    public required float Hold { get; init; }

    /// <summary>Its direction, in degrees from straight up.</summary>
    /// <param name="time">Seconds since the start signal.</param>
    /// <returns>The angle.</returns>
    public float AngleAt(float time)
    {
        var into = Into(time);
        if (into < 0)
        {
            return Raised; // before the first strike
        }

        if (into < StrikeSeconds)
        {
            var share = into / StrikeSeconds;
            return float.Lerp(Drawn, Lowered, share * share); // faster and faster
        }

        if (into < StrikeSeconds + Hold)
        {
            return Lowered;
        }

        var back = (into - StrikeSeconds - Hold) / ReturnSeconds;
        if (back < 1)
        {
            return float.Lerp(Lowered, Raised, Smooth(back));
        }

        var until = Period - into;
        return until < WarningSeconds
            ? float.Lerp(Raised, Drawn, Smooth(1 - until / WarningSeconds))
            : Raised;
    }

    /// <summary>How close the next strike is: 0 until the warning begins, 1 from the strike until the blade rises.</summary>
    /// <param name="time">Seconds since the start signal.</param>
    /// <returns>The share.</returns>
    public float ThreatAt(float time)
    {
        var into = Into(time);
        if (into >= 0 && into < StrikeSeconds + Hold)
        {
            return 1;
        }

        var until = into < 0 ? First - time : Period - into;
        return Math.Clamp(1 - until / WarningSeconds, 0, 1);
    }

    /// <summary>Whether it cuts into a box in the plane it swings in.</summary>
    /// <param name="low">The box's left edge and its bottom: across the track, and above the surface.</param>
    /// <param name="high">Its right edge and its top.</param>
    /// <param name="time">Seconds since the start signal.</param>
    /// <returns>True if it does.</returns>
    public bool Cuts(Vector2 low, Vector2 high, float time)
    {
        var (sin, cos) = MathF.SinCos(AngleAt(time) * MathF.PI / 180);
        var start = new Vector2(Pivot, Height);
        var way = new Vector2(sin, cos) * Length;

        // the part of the blade within the box's width, and the part within its height, have to overlap
        var (from, to) = (0f, 1f);
        return Clip(start.X, way.X, low.X, high.X, ref from, ref to)
            && Clip(start.Y, way.Y, low.Y, high.Y, ref from, ref to);
    }

    private float Drawn => Raised - MathF.Sign(Lowered - Raised) * WindUp;

    /// <summary>Seconds since the latest strike began; negative before the first one.</summary>
    private float Into(float time) => time < First ? -1 : (time - First) % Period;

    private static float Smooth(float share) => share * share * (3 - 2 * share);

    private static bool Clip(
        float start,
        float way,
        float low,
        float high,
        ref float from,
        ref float to
    )
    {
        if (MathF.Abs(way) < 1e-5f)
        {
            return start >= low && start <= high;
        }

        var (a, b) = ((low - start) / way, (high - start) / way);
        from = MathF.Max(from, MathF.Min(a, b));
        to = MathF.Min(to, MathF.Max(a, b));
        return from <= to;
    }
}
