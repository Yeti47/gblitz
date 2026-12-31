namespace GBlitz.Simulation.Gliders;

/// <summary>
/// The push from a booster pad on the track, or a booster ring above it. It lasts a little longer than the contact, costs nothing, and is the same for
/// every glider.
/// </summary>
public sealed class PadBoost
{
    /// <summary>How much faster than their top speed gliders can get, in m/s. About as much as with a turbo.</summary>
    public const float Speed = 50;

    /// <summary>Additional forward acceleration, in m/s².</summary>
    public const float Acceleration = 95;

    private const float Seconds = 0.9f; // since the last contact

    private float _secondsLeft;
    private bool _wasOnPad;

    /// <summary>It is pushing right now.</summary>
    public bool IsActive => _secondsLeft > 0;

    /// <summary>How many pads and rings were hit. When this rises, it has just happened.</summary>
    public int Uses { get; private set; }

    /// <summary>Advances by one step.</summary>
    /// <param name="isOnPad">The glider hovers above a pad.</param>
    /// <param name="seconds">Length of the step.</param>
    internal void Update(bool isOnPad, float seconds)
    {
        _secondsLeft = isOnPad ? Seconds : MathF.Max(0, _secondsLeft - seconds);
        if (isOnPad && !_wasOnPad)
        {
            Uses++;
        }

        _wasOnPad = isOnPad;
    }

    /// <summary>Flew through a ring: starts a push, or the same one all over again.</summary>
    internal void Trigger()
    {
        _secondsLeft = Seconds;
        Uses++;
    }

    /// <summary>Ends a push early.</summary>
    internal void Stop() => _secondsLeft = 0;
}
