using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Races;

/// <summary>What is happening in a race.</summary>
public enum RacePhase
{
    /// <summary>Waiting for the start signal; the glider can't move yet.</summary>
    Countdown,

    /// <summary>The clock is running.</summary>
    Racing,

    /// <summary>All laps are done.</summary>
    Finished,

    /// <summary>The glider was destroyed before the finish.</summary>
    Destroyed,
}

/// <summary>
/// One glider against the clock. Advances in fixed steps, and the same inputs always lead to the same result.
/// </summary>
public sealed class TimeTrial
{
    /// <summary>Steps per second.</summary>
    public const int StepRate = 120;

    /// <summary>Length of one step in seconds.</summary>
    public const float StepSeconds = 1f / StepRate;

    private const int CountdownSteps = 3 * StepRate;
    private const float StartDistance = -12; // just behind the line

    private readonly LapTimer _timer;
    private int _step;

    /// <summary>Sets up a race.</summary>
    /// <param name="track">The track.</param>
    /// <param name="tuning">How the glider handles.</param>
    /// <param name="laps">Laps until the finish.</param>
    public TimeTrial(Track track, GliderTuning tuning, int laps = 3)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(laps);
        Track = track;
        Laps = laps;
        Glider = new Glider(track, tuning, StartDistance);
        _timer = new LapTimer(track, Glider.Distance);
    }

    /// <summary>The track.</summary>
    public Track Track { get; }

    /// <summary>Laps until the finish.</summary>
    public int Laps { get; }

    /// <summary>The player's glider.</summary>
    public Glider Glider { get; }

    /// <summary>What is happening.</summary>
    public RacePhase Phase { get; private set; }

    /// <summary>Seconds until the start signal, rounded up; 0 once racing.</summary>
    public int Countdown =>
        Phase == RacePhase.Countdown ? (CountdownSteps - _step + StepRate - 1) / StepRate : 0;

    /// <summary>Time since the start signal; stops at the finish, or when the glider is destroyed.</summary>
    public TimeSpan Time { get; private set; }

    /// <summary>Time since the current lap began.</summary>
    public TimeSpan LapTime => _timer.CurrentLap(Time);

    /// <summary>The fastest lap so far.</summary>
    public TimeSpan? BestLap => _timer.Best;

    /// <summary>Times of the finished laps.</summary>
    public IReadOnlyList<TimeSpan> LapTimes => _timer.Laps;

    /// <summary>The lap being driven, starting at 1.</summary>
    public int CurrentLap => Math.Min(_timer.Laps.Count + 1, Laps);

    /// <summary>Advances by one step of <see cref="StepSeconds"/>.</summary>
    /// <param name="input">What the pilot does. Ignored before the start; after the finish the glider coasts.</param>
    public void Step(in GliderInput input)
    {
        _step++;
        switch (Phase)
        {
            case RacePhase.Countdown when _step >= CountdownSteps:
                Phase = RacePhase.Racing;
                break;
            case RacePhase.Racing:
                Glider.Step(input, StepSeconds);
                Time = TimeSpan.FromTicks(
                    (_step - CountdownSteps) * TimeSpan.TicksPerSecond / StepRate
                );
                _timer.Update(Glider.Distance, Time);
                if (_timer.Laps.Count >= Laps)
                {
                    Phase = RacePhase.Finished;
                    Glider.Hull.IsProtected = true;
                }
                else if (Glider.Hull.IsDestroyed)
                {
                    Phase = RacePhase.Destroyed;
                }
                else if (_timer.Laps.Count > 0)
                {
                    Glider.Turbo.IsUnlocked = true;
                }

                break;
            case RacePhase.Finished:
                Glider.Step(new GliderInput(input.Steer, Brake: 0.3f), StepSeconds);
                break;
            case RacePhase.Destroyed:
                Glider.Step(default, StepSeconds);
                break;
        }
    }
}
