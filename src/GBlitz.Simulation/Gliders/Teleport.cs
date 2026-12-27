namespace GBlitz.Simulation.Gliders;

/// <summary>
/// The way back onto the track for a glider that fell off: it dissolves, is moved, and materializes again. The pause after
/// the move gives the camera time to follow.
/// </summary>
/// <param name="Seconds">Time since it began; 0 when there is none.</param>
public readonly record struct Teleport(float Seconds)
{
    /// <summary>How long the glider takes to dissolve.</summary>
    public const float DissolveSeconds = 0.9f;

    /// <summary>How long it is gone.</summary>
    public const float TravelSeconds = 0.7f;

    /// <summary>How long it takes to materialize.</summary>
    public const float MaterializeSeconds = 0.9f;

    private const float ReturnSeconds = DissolveSeconds + TravelSeconds;

    /// <summary>The glider is on its way, and can't be controlled.</summary>
    public bool IsActive => Seconds > 0;

    /// <summary>The glider is already where it will appear again.</summary>
    public bool HasMoved => Seconds >= DissolveSeconds;

    /// <summary>The glider is gone, and hasn't begun to come back.</summary>
    public bool IsTravelling => HasMoved && Seconds < ReturnSeconds;

    /// <summary>The glider is coming back.</summary>
    public bool IsMaterializing => Seconds >= ReturnSeconds;

    /// <summary>How much of the glider is gone: rises from 0 to 1, stays there, and falls back to 0.</summary>
    public float Absence =>
        HasMoved
            ? Math.Clamp(1 - (Seconds - ReturnSeconds) / MaterializeSeconds, 0, 1)
            : Seconds / DissolveSeconds;

    /// <summary>How far the way between both places is done, from 0 to 1.</summary>
    public float Travel => Math.Clamp((Seconds - DissolveSeconds) / TravelSeconds, 0, 1);

    /// <summary>Lets time pass. Begins if there is none yet, and ends by itself.</summary>
    /// <param name="seconds">Length of the step.</param>
    /// <returns>The teleport after that.</returns>
    public Teleport Advance(float seconds) =>
        Seconds + seconds < ReturnSeconds + MaterializeSeconds
            ? new Teleport(Seconds + seconds)
            : default;

    /// <summary>A moment between two others.</summary>
    /// <param name="a">The earlier one.</param>
    /// <param name="b">The later one.</param>
    /// <param name="amount">0 for the earlier, 1 for the later one.</param>
    /// <returns>The moment.</returns>
    public static Teleport Lerp(Teleport a, Teleport b, float amount) =>
        // when it is over, the time jumps back to 0: there is nothing in between
        b.IsActive
            ? new Teleport(float.Lerp(a.Seconds, b.Seconds, amount))
            : default;
}
