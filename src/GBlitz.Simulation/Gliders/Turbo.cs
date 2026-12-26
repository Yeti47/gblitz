namespace GBlitz.Simulation.Gliders;

/// <summary>
/// A short burst of speed, paid for with health. It fires once per press, and refuses when it would destroy the glider.
/// </summary>
/// <param name="tuning">How strong it is, and what it costs.</param>
public sealed class Turbo(GliderTuning tuning)
{
    private float _secondsLeft;
    private bool _wasPressed;

    /// <summary>It may be used. A race allows it after the first lap.</summary>
    public bool IsUnlocked { get; internal set; }

    /// <summary>It is firing right now.</summary>
    public bool IsActive => _secondsLeft > 0;

    /// <summary>How often it was used. When this rises, it has just been fired.</summary>
    public int Uses { get; private set; }

    /// <summary>Whether a hull is healthy enough to pay for it.</summary>
    /// <param name="hull">The hull.</param>
    /// <returns>True if something would be left afterwards.</returns>
    public bool IsAffordable(Hull hull) => hull.Health > tuning.TurboCost;

    /// <summary>Advances by one step.</summary>
    /// <param name="isPressed">The pilot holds the button. Holding it down doesn't fire again.</param>
    /// <param name="hull">Pays for it.</param>
    /// <param name="seconds">Length of the step.</param>
    internal void Update(bool isPressed, Hull hull, float seconds)
    {
        _secondsLeft = MathF.Max(0, _secondsLeft - seconds);
        var isNewPress = isPressed && !_wasPressed;
        _wasPressed = isPressed;
        if (isNewPress && IsUnlocked && !IsActive && IsAffordable(hull))
        {
            hull.Spend(tuning.TurboCost);
            _secondsLeft = tuning.TurboTime;
            Uses++;
        }
    }

    /// <summary>Ends a burst early.</summary>
    internal void Stop() => _secondsLeft = 0;
}
