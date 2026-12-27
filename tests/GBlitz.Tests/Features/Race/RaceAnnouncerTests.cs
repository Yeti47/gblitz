using GBlitz.Features.Race;
using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Races;
using GBlitz.Simulation.Tracks;
using GBlitz.Tests.CrossCutting.Audio;

namespace GBlitz.Tests.Features.Race;

public sealed class RaceAnnouncerTests
{
    private static readonly Track Track = new(FrostlineRing.Layout);
    private static readonly GliderTuning Tuning = new();

    private readonly FakeAnnouncer _voice = new();
    private readonly RaceAnnouncer _announcer;

    public RaceAnnouncerTests() => _announcer = new RaceAnnouncer(_voice);

    [Theory]
    [InlineData(1, "finish")]
    [InlineData(2, "turbo_unlocked", "final_lap", "finish")]
    [InlineData(3, "turbo_unlocked", "final_lap", "finish")]
    public void Race_IsCommentedFromStartToFinish(int laps, params string[] expected)
    {
        var race = new TimeTrial(Track, Tuning, laps);
        var pilot = new Autopilot(Track, Tuning);
        while (race.Phase != RacePhase.Finished && race.Time.TotalMinutes < 10)
        {
            Step(race, pilot.Decide(race.Glider));
        }

        Assert.Equal(["three", "two", "one", "go", .. expected], _voice.Said);
    }

    [Fact]
    public void Countdown_StartsOver_WithANewRace()
    {
        Play(new TimeTrial(Track, Tuning), 0.5f);

        Play(new TimeTrial(Track, Tuning), 0.5f);

        Assert.Equal(["three", "three"], _voice.Said);
    }

    [Fact]
    public void CriticalHealth_IsSaidOnce_AfterTheLineBefore()
    {
        var race = Started();
        _voice.IsSpeaking = true;
        race.Glider.Hull.Hit(ImpactKind.Rail, 1000);
        race.Glider.Hull.Hit(ImpactKind.Rail, 1000);
        Play(race, 1);
        Assert.Empty(_voice.Said);

        _voice.IsSpeaking = false;
        Play(race, 1);

        Assert.Equal(["health_critical"], _voice.Said);
    }

    [Fact]
    public void Destruction_IsSaidAfterTheBlast_AndReplacesOldNews()
    {
        var race = Started();
        _voice.IsSpeaking = true;
        race.Glider.Hull.Hit(ImpactKind.Rail, 1000);
        race.Glider.Hull.Hit(ImpactKind.Rail, 1000);
        Play(race, 0.1f);
        _voice.IsSpeaking = false;
        race.Glider.Hull.Hit(ImpactKind.Rail, 1000);
        Play(race, 0.5f);
        Assert.Empty(_voice.Said);

        Play(race, 1);

        Assert.Equal(["glider_destroyed"], _voice.Said);
    }

    [Fact]
    public void Fall_IsSaidOnce_WhileTheGliderDissolves()
    {
        var race = Started();
        Play(race, 2, new GliderInput(Throttle: 1));
        Play(race, 1, new GliderInput(Throttle: 1, LeftTrigger: true, RightTrigger: true));
        while (race.Glider.Falls == 0)
        {
            Step(race, new GliderInput(Steer: 1, Throttle: 1)); // jumps over the rail
        }

        Assert.Equal(["off_track"], _voice.Said);
        Assert.False(race.Glider.Teleport.HasMoved);

        Play(race, 3);
        Assert.Equal(["off_track"], _voice.Said);
    }

    private TimeTrial Started()
    {
        var race = new TimeTrial(Track, Tuning);
        Play(race, 3.1f);
        _voice.Said.Clear();
        return race;
    }

    private void Play(TimeTrial race, float seconds, GliderInput input = default)
    {
        for (var time = 0f; time < seconds; time += TimeTrial.StepSeconds)
        {
            Step(race, input);
        }
    }

    private void Step(TimeTrial race, GliderInput input)
    {
        race.Step(input);
        _announcer.Update(race, TimeTrial.StepSeconds);
    }
}
