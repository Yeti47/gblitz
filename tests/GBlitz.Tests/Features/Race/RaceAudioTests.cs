using GBlitz.CrossCutting.Audio;
using GBlitz.Features.Race;
using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Tests.Features.Race;

public sealed class RaceAudioTests
{
    private const float Frame = 1 / 60f;

    private readonly FakeSounds _sounds = new();
    private readonly RaceSession _session = new(
        new Track(FrostlineRing.Layout),
        new GliderTuning(),
        3,
        isDemo: false
    );
    private readonly RaceAudio _audio;

    public RaceAudioTests()
    {
        _audio = new RaceAudio(new FakeMusic(), _sounds);
        Play(default, 3.1f); // the countdown
    }

    [Fact]
    public void Engine_RisesWithSpeed_AndWindJoinsIn()
    {
        var idle = _sounds.Loops["engine"];
        Assert.True(_sounds.Loops["wind"].Volume < 0.01f);

        Play(new GliderInput(Throttle: 1), 3);

        Assert.True(_sounds.Loops["engine"].Pitch > idle.Pitch * 1.8f);
        Assert.True(_sounds.Loops["wind"].Volume > 0.15f);
        Assert.True(_sounds.Loops["thrust"].Volume > 0.3f);
        Play(new GliderInput(Brake: 1), 0.5f);
        Assert.True(_sounds.Loops["thrust"].Volume < 0.1f);
    }

    [Fact]
    public void Jump_IsHeardOnce_AndSoIsTheLanding()
    {
        Play(new GliderInput(Throttle: 1, LeftTrigger: true, RightTrigger: true), 1);
        Assert.True(_sounds.Loops["charge"].Volume > 0.3f);
        Assert.Empty(_sounds.Played);

        Play(new GliderInput(Throttle: 1), 2);

        Assert.Equal(["jump", "land"], _sounds.Played);
        Assert.True(_sounds.Loops["charge"].Volume < 0.01f);
    }

    [Fact]
    public void Rail_IsHeardOnItsSide()
    {
        Play(new GliderInput(Throttle: 1), 1.5f);
        while (_session.Race.Glider.Scraping == 0)
        {
            Play(new GliderInput(Steer: 1, Throttle: 1), Frame);
        }

        Assert.Contains("impact_light", _sounds.Played);
        Assert.True(_sounds.LastPan > 0.3f);
    }

    [Fact]
    public void CriticalHealth_SoundsTheAlarm_UntilTheGliderExplodes()
    {
        var hull = _session.Race.Glider.Hull;
        hull.Hit(ImpactKind.Rail, 1000);
        hull.Hit(ImpactKind.Rail, 1000);
        Play(default, 2);
        Assert.InRange(_sounds.Played.Count(name => name == "alarm"), 2, 3);

        hull.Hit(ImpactKind.Rail, 1000);
        _sounds.Played.Clear();
        Play(new GliderInput(Throttle: 1), 2);

        Assert.Equal(["explosion"], _sounds.Played);
        Assert.All(_sounds.Loops.Values, loop => Assert.Equal(0, loop.Volume, tolerance: 0.001f));
    }

    [Fact]
    public void Turbo_IsHeardOncePerBurst()
    {
        _session.Race.Glider.Turbo.IsUnlocked = true;

        Play(new GliderInput(Throttle: 1, Turbo: true), 2);

        Assert.Equal(["turbo"], _sounds.Played);
    }

    [Fact]
    public void SideThrust_IsHeardFromTheOppositeWing()
    {
        Play(new GliderInput(LeftTrigger: true), 0.05f);
        Play(default, 0.05f);
        Play(new GliderInput(LeftTrigger: true), 0.5f);

        Assert.Equal(["side_thrust"], _sounds.Played);
        Assert.True(_sounds.LastPan > 0.3f);
    }

    [Fact]
    public void Fall_IsHeardWhenTheGliderDissolves_AndWhenItComesBack()
    {
        // jumps, and leaves the track over the rail
        Play(new GliderInput(Throttle: 1), 2);
        Play(new GliderInput(Throttle: 1, LeftTrigger: true, RightTrigger: true), 1);
        while (_session.Race.Glider.Falls == 0)
        {
            Play(new GliderInput(Steer: 1, Throttle: 1), Frame);
        }

        Play(default, Teleport.DissolveSeconds + 0.4f);
        Assert.Equal("dissolve", _sounds.Played[^1]);
        _sounds.Played.Clear();
        Assert.True(_sounds.Loops["engine"].Volume < 0.05f);

        Play(default, 2);
        Assert.Equal(["materialize"], _sounds.Played);
        Assert.True(_sounds.Loops["engine"].Volume > 0.2f);
    }

    [Fact]
    public void Pause_SilencesEverything()
    {
        Play(new GliderInput(Throttle: 1), 2);

        _audio.Pause();

        Assert.All(_sounds.Loops.Values, loop => Assert.Equal(0, loop.Volume));
    }

    private void Play(GliderInput input, float seconds)
    {
        for (var time = 0f; time < seconds; time += Frame)
        {
            _session.Advance(input, Frame);
            _audio.Update(_session, Frame);
        }
    }

    private sealed class FakeMusic : IMusicPlayer
    {
        public void Loop(string file) { }

        public void ToggleMute() { }
    }

    private sealed class FakeSounds : ISoundPlayer
    {
        private readonly List<string> _names = [];

        public Dictionary<string, (float Volume, float Pitch)> Loops { get; } = [];

        public List<string> Played { get; } = [];

        public float LastPan { get; private set; }

        public int AddLoop(string file) => Add(file);

        public int AddEffect(string file) => Add(file);

        public void SetLoop(int loop, float volume, float pitch = 1, float pan = 0) =>
            Loops[_names[loop]] = (volume, pitch);

        public void Play(int effect, float volume, float pitch = 1, float pan = 0)
        {
            Played.Add(_names[effect]);
            LastPan = pan;
        }

        private int Add(string file)
        {
            _names.Add(Path.GetFileNameWithoutExtension(file));
            return _names.Count - 1;
        }
    }
}
