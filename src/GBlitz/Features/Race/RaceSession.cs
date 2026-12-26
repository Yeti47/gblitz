using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Races;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Race;

/// <summary>
/// Connects the simulation's fixed steps with frames of any length: runs as many steps as fit, and shows the
/// glider in between the last two.
/// </summary>
/// <param name="track">The track.</param>
/// <param name="tuning">How the glider handles.</param>
/// <param name="laps">Laps until the finish.</param>
/// <param name="isDemo">The autopilot drives instead of the player.</param>
internal sealed class RaceSession(Track track, GliderTuning tuning, int laps, bool isDemo)
{
    // After a long pause, continue where we were instead of catching up. Also when a computer is too slow.
    private const double MaxFrameSeconds = 0.1;

    private readonly Autopilot _autopilot = new(track, tuning);
    private GliderPose _previous;
    private GliderPose _current;
    private double _pending;
    private bool _isStarted;

    /// <summary>The race.</summary>
    public TimeTrial Race { get; private set; } = new(track, tuning, laps);

    /// <summary>The glider, right now.</summary>
    public GliderPose Pose =>
        GliderPose.Lerp(_previous, _current, (float)(_pending / TimeTrial.StepSeconds));

    /// <summary>Throttle in the last step, for the jets.</summary>
    public float Throttle { get; private set; }

    /// <summary>Starts over.</summary>
    public void Restart()
    {
        Race = new TimeTrial(track, tuning, laps);
        _isStarted = false;
        _pending = 0;
    }

    /// <summary>Lets time pass.</summary>
    /// <param name="input">What the player does.</param>
    /// <param name="seconds">Time since the last frame.</param>
    public void Advance(GliderInput input, double seconds)
    {
        if (!_isStarted)
        {
            _previous = _current = GliderPose.Of(Race.Glider);
            _isStarted = true;
        }

        _pending += Math.Min(seconds, MaxFrameSeconds);
        while (_pending >= TimeTrial.StepSeconds)
        {
            _pending -= TimeTrial.StepSeconds;
            if (isDemo)
            {
                input = _autopilot.Decide(Race.Glider);
            }

            var falls = Race.Glider.Falls;
            Race.Step(input);
            Throttle = Race.Phase == RacePhase.Finished ? 0 : input.Throttle;
            _previous = _current;
            _current = GliderPose.Of(Race.Glider);
            if (Race.Glider.Falls != falls)
            {
                _previous = _current; // put back on the track: don't glide there
            }
        }
    }
}
