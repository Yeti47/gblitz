namespace GBlitz.Simulation.Tracks;

/// <summary>
/// Lightning that stands between two prongs, as a rectangle in the plane across the track. Flying through costs health and
/// a little speed, but doesn't stop a glider. A low one is to be jumped over, a high one to be passed below, and a narrow one
/// to be passed by.
/// <para>
/// It can go out and come back in a rhythm, and wander around the wall of a tube. Both depend on the race time alone, as for
/// a <see cref="Blade"/>.
/// </para>
/// </summary>
public readonly record struct ElectricField
{
    /// <summary>How long before it comes back its prongs give it away.</summary>
    public const float WarningSeconds = 0.8f;

    private const float MaxJump = 3; // as for an obstacle

    /// <summary>Where it is along the track, in metres from the start line.</summary>
    public required float Distance { get; init; }

    /// <summary>Its middle across the track at the start signal; positive is right.</summary>
    public float Lateral { get; init; }

    /// <summary>Size across the track.</summary>
    public required float Width { get; init; }

    /// <summary>Height of its lower edge above the surface.</summary>
    public float Bottom { get; init; }

    /// <summary>Height of its upper edge.</summary>
    public required float Top { get; init; }

    /// <summary>From one time it comes on to the next, in seconds. 0 if it never goes out.</summary>
    public float Period { get; init; }

    /// <summary>How long it stays on in every period.</summary>
    public float Lit { get; init; }

    /// <summary>When it comes on, in seconds after the start signal. It does so every period, before and after that.</summary>
    public float First { get; init; }

    /// <summary>How fast it moves to the right, in m/s. Only for closed tubes, where that leads around the wall.</summary>
    public float Drift { get; init; }

    /// <summary>Low enough to fly over with a jump.</summary>
    public bool IsJumpable => Top <= MaxJump;

    /// <summary>Its middle across the track. In a tube, this goes on counting after a full turn.</summary>
    /// <param name="time">Seconds since the start signal.</param>
    /// <returns>The place; compare it with <see cref="TrackFrame.Across"/>.</returns>
    public float LateralAt(float time) => Lateral + Drift * time;

    /// <summary>Whether it is on.</summary>
    /// <param name="time">Seconds since the start signal.</param>
    /// <returns>True if it hurts.</returns>
    public bool IsLitAt(float time) => Period <= 0 || Into(time) < Lit;

    /// <summary>How close it is to coming on: 0 until the warning begins, 1 for as long as it is on.</summary>
    /// <param name="time">Seconds since the start signal.</param>
    /// <returns>The share.</returns>
    public float ThreatAt(float time) =>
        IsLitAt(time) ? 1 : Math.Clamp(1 - (Period - Into(time)) / WarningSeconds, 0, 1);

    /// <summary>How long it takes until it is off.</summary>
    /// <param name="time">Seconds since the start signal.</param>
    /// <returns>0 if it is off already, and infinity if it never is.</returns>
    public float SecondsUntilDark(float time) =>
        Period <= 0 ? float.PositiveInfinity : MathF.Max(0, Lit - Into(time));

    /// <summary>Seconds since it last came on.</summary>
    private float Into(float time)
    {
        var into = (time - First) % Period;
        return into < 0 ? into + Period : into;
    }
}
