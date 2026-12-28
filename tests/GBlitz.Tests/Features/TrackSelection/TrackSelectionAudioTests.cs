using GBlitz.CrossCutting.Platform;
using GBlitz.Features.TrackSelection;
using GBlitz.Tests.CrossCutting.Audio;

namespace GBlitz.Tests.Features.TrackSelection;

public sealed class TrackSelectionAudioTests
{
    private readonly FakeAnnouncer _voice = new();
    private readonly GBlitz.Features.TrackSelection.TrackSelection _selection = new();
    private readonly TrackSelectionAudio _audio;

    public TrackSelectionAudioTests()
    {
        _audio = new TrackSelectionAudio(new FakeMusicPlayer(), new FakeSoundPlayer(), _voice);
        _audio.Start();
    }

    [Fact]
    public void Announcer_AsksOnce_WhenTheTrackIsVisible()
    {
        _audio.Follow(hasArrived: false);
        Assert.Empty(_voice.Said);

        _audio.Follow(hasArrived: true);
        _audio.Follow(hasArrived: true);

        Assert.Equal(["choose_track"], _voice.Said);
    }

    [Fact]
    public void Question_WaitsForTheGlidersName()
    {
        _voice.IsSpeaking = true;
        _audio.Follow(hasArrived: true);
        Assert.Empty(_voice.Said);

        _voice.IsSpeaking = false;
        _audio.Follow(hasArrived: true);

        Assert.Equal(["choose_track"], _voice.Said);
    }

    [Fact]
    public void Choice_IsCalledByItsName_AndNotAskedForAnymore()
    {
        Press(new MenuInput { Horizontal = 1 });
        Press(new MenuInput { Confirm = true });
        _audio.Follow(hasArrived: true);

        Assert.Equal(["dark_abyss"], _voice.Said);
    }

    private void Press(MenuInput input) => _audio.Play(_selection.Handle(input), _selection);
}
