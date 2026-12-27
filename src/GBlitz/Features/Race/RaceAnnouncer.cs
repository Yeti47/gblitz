using GBlitz.CrossCutting.Audio;
using GBlitz.Simulation.Races;

namespace GBlitz.Features.Race;

/// <summary>
/// Comments on the race. The start signal and the finish are said at that very moment; everything else waits until
/// the line before is over.
/// </summary>
/// <param name="announcer">The voice.</param>
internal sealed class RaceAnnouncer(IAnnouncer announcer)
{
    private const float BlastSeconds = 0.9f; // the loud part of the explosion

    // by the number that is counted, starting at 1
    private readonly int[] _countdown =
    [
        announcer.AddLine("announcer/one.wav"),
        announcer.AddLine("announcer/two.wav"),
        announcer.AddLine("announcer/three.wav"),
    ];
    private readonly int _go = announcer.AddLine("announcer/go.wav");
    private readonly int _turboUnlocked = announcer.AddLine("announcer/turbo_unlocked.wav");
    private readonly int _finalLap = announcer.AddLine("announcer/final_lap.wav");
    private readonly int _healthCritical = announcer.AddLine("announcer/health_critical.wav");
    private readonly int _offTrack = announcer.AddLine("announcer/off_track.wav");
    private readonly int _finish = announcer.AddLine("announcer/finish.wav");
    private readonly int _destroyed = announcer.AddLine("announcer/glider_destroyed.wav");

    private readonly Queue<int> _waiting = new(capacity: 4);
    private TimeTrial? _race;
    private Situation _last;
    private float _pause;

    /// <summary>Says what is new.</summary>
    /// <param name="race">The race. When it is another one than before, everything starts over.</param>
    /// <param name="seconds">Time since the last update.</param>
    public void Update(TimeTrial race, float seconds)
    {
        if (!ReferenceEquals(race, _race))
        {
            _race = race;
            _last = default;
            _waiting.Clear();
            _pause = 0;
        }

        var now = Situation.Of(race);
        if (now.Phase != _last.Phase)
        {
            Enter(now.Phase);
        }
        else if (now.Countdown != _last.Countdown)
        {
            SayNow(_countdown[now.Countdown - 1]);
        }

        if (now.Phase == RacePhase.Racing)
        {
            Comment(now);
        }

        _last = now;
        _pause -= seconds;
        if (_waiting.Count > 0 && _pause <= 0 && !announcer.IsSpeaking)
        {
            announcer.Say(_waiting.Dequeue());
        }
    }

    private void Enter(RacePhase phase)
    {
        switch (phase)
        {
            case RacePhase.Racing:
                SayNow(_go);
                break;
            case RacePhase.Finished:
                SayNow(_finish);
                break;
            case RacePhase.Destroyed:
                _waiting.Clear();
                _waiting.Enqueue(_destroyed);
                _pause = BlastSeconds;
                break;
        }
    }

    private void Comment(in Situation now)
    {
        if (now.Falls > _last.Falls)
        {
            _waiting.Enqueue(_offTrack);
        }

        if (now.HasTurbo && !_last.HasTurbo)
        {
            _waiting.Enqueue(_turboUnlocked);
        }

        if (now.IsFinalLap && !_last.IsFinalLap)
        {
            _waiting.Enqueue(_finalLap);
        }

        if (now.IsCritical && !_last.IsCritical)
        {
            _waiting.Enqueue(_healthCritical);
        }
    }

    private void SayNow(int line)
    {
        _waiting.Clear(); // old news by now
        announcer.Say(line);
    }

    /// <summary>What there is to comment on. The default is a race that hasn't begun.</summary>
    private readonly record struct Situation(
        RacePhase Phase,
        int Countdown,
        bool HasTurbo,
        bool IsFinalLap,
        bool IsCritical,
        int Falls
    )
    {
        public static Situation Of(TimeTrial race) =>
            new(
                race.Phase,
                race.Countdown,
                race.Glider.Turbo.IsUnlocked,
                race.Laps > 1 && race.CurrentLap == race.Laps,
                race.Glider.Hull.IsCritical,
                race.Glider.Falls
            );
    }
}
