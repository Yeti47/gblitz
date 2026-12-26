namespace GBlitz.Simulation.Gliders;

/// <summary>
/// A dash to one side, triggered by pressing the trigger of that side twice in quick succession. Free of charge, but it
/// takes a moment until the next one.
/// </summary>
/// <param name="tuning">How far and how fast it goes.</param>
public sealed class SideThrust(GliderTuning tuning)
{
    private const float DoubleTapSeconds = 0.3f; // from one press to the next

    private bool _wasLeft;
    private bool _wasRight;
    private int _tapped; // side of the last press, 0 if it can't be the first half of a double tap
    private float _sinceTap;
    private float _secondsLeft;
    private float _pause;

    /// <summary>The glider is dashing right now.</summary>
    public bool IsActive => _secondsLeft > 0;

    /// <summary>Where the current or last dash goes: -1 is left, 1 is right.</summary>
    public int Direction { get; private set; }

    /// <summary>What is left of its force, from 1 at the start down to 0.</summary>
    public float Strength => _secondsLeft / tuning.SideThrustTime;

    /// <summary>Sideways speed in m/s; positive is right.</summary>
    // Falls evenly from its peak to zero, so the average is half the peak.
    public float Speed =>
        Direction * Strength * 2 * tuning.SideThrustDistance / tuning.SideThrustTime;

    /// <summary>How often it was used. When this rises, a dash has just begun.</summary>
    public int Uses { get; private set; }

    /// <summary>Advances by one step.</summary>
    /// <param name="input">What the pilot does.</param>
    /// <param name="seconds">Length of the step.</param>
    internal void Update(in GliderInput input, float seconds)
    {
        _secondsLeft = MathF.Max(0, _secondsLeft - seconds);
        _pause = MathF.Max(0, _pause - seconds);
        _sinceTap += seconds;
        var side = PressedSide(input);
        if (side == 0)
        {
            return;
        }

        if (side == _tapped && _sinceTap <= DoubleTapSeconds && _pause == 0)
        {
            Direction = side;
            _secondsLeft = tuning.SideThrustTime;
            _pause = tuning.SideThrustTime + tuning.SideThrustPause;
            _tapped = 0;
            Uses++;
            return;
        }

        _tapped = side;
        _sinceTap = 0;
    }

    /// <summary>Ends a dash early, because something is in the way.</summary>
    internal void Stop() => _secondsLeft = 0;

    /// <summary>The side whose trigger was pressed in this step, or 0.</summary>
    private int PressedSide(in GliderInput input)
    {
        var isLeft = input.LeftTrigger && !_wasLeft;
        var isRight = input.RightTrigger && !_wasRight;
        _wasLeft = input.LeftTrigger;
        _wasRight = input.RightTrigger;
        if (input.Pads)
        {
            // Both triggers are for the pads. They are never pressed at exactly the same time, so forget the first one.
            _tapped = 0;
            return 0;
        }

        return isLeft ? -1
            : isRight ? 1
            : 0;
    }
}
