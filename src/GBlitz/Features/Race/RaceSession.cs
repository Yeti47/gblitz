using System.Numerics;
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
/// <param name="takesShortcuts">The autopilot takes every shortcut.</param>
internal sealed class RaceSession(
    Track track,
    GliderTuning tuning,
    int laps,
    bool isDemo,
    bool takesShortcuts = false
)
{
    // After a long pause, continue where we were instead of catching up. Also when a computer is too slow.
    private const double MaxFrameSeconds = 0.1;
    private const float LandingResponse = 9; // per second
    private const float ClimbResponse = 10; // likewise, for the nose following the flight path

    private readonly Autopilot _autopilot = new(track, tuning) { TakesShortcuts = takesShortcuts };
    private GliderPose _previous;
    private GliderPose _current;
    private Quaternion _landing = Quaternion.Identity;
    private float _climbRate;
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
        _landing = Quaternion.Identity;
        _climbRate = 0;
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

            var hadMoved = Race.Glider.Teleport.HasMoved;
            var wasAirborne = Race.Glider.IsAirborne;
            Race.Step(input);
            var isPowered =
                Race.Phase is RacePhase.Countdown or RacePhase.Racing
                && !Race.Glider.Teleport.IsActive;
            Throttle = isPowered ? input.Throttle : 0;
            _previous = _current;
            _current = Settle(Climb(GliderPose.Of(Race.Glider)), wasAirborne);
            if (Race.Glider.Teleport.HasMoved && !hadMoved)
            {
                _landing = Quaternion.Identity;
                _climbRate = 0;
                _current = GliderPose.Of(Race.Glider);
                _previous = _current; // moved back to the track: don't glide there
            }
        }
    }

    /// <summary>
    /// The climb rate begins and ends at once, on a ramp with a lot of it. The nose, which follows it, takes a moment.
    /// </summary>
    private GliderPose Climb(in GliderPose pose)
    {
        var share = 1 - MathF.Exp(-ClimbResponse * TimeTrial.StepSeconds);
        _climbRate = float.Lerp(_climbRate, pose.ClimbRate, share);
        return pose with { ClimbRate = _climbRate };
    }

    /// <summary>
    /// The physics line a glider up with the track the moment it lands. Shows it as a quick, smooth movement instead.
    /// </summary>
    private GliderPose Settle(in GliderPose pose, bool wasAirborne)
    {
        if (Race.Glider.IsAirborne)
        {
            _landing = Quaternion.Identity;
            return pose;
        }

        if (wasAirborne)
        {
            _landing = _current.Rotation * Quaternion.Inverse(pose.Rotation);
        }

        var share = 1 - MathF.Exp(-LandingResponse * TimeTrial.StepSeconds);
        _landing = Quaternion.Slerp(_landing, Quaternion.Identity, share);
        return pose with { Rotation = _landing * pose.Rotation };
    }
}
