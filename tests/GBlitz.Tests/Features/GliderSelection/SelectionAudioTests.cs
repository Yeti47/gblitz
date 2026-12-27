using GBlitz.CrossCutting.Platform;
using GBlitz.Features.GliderSelection;
using GBlitz.Tests.CrossCutting.Audio;

namespace GBlitz.Tests.Features.GliderSelection;

public sealed class SelectionAudioTests
{
    private readonly FakeAnnouncer _voice = new();
    private readonly GBlitz.Features.GliderSelection.GliderSelection _selection = new();
    private readonly SelectionAudio _audio;

    public SelectionAudioTests()
    {
        _audio = new SelectionAudio(new FakeMusicPlayer(), new FakeSoundPlayer(), _voice);
        _audio.Start();
    }

    [Fact]
    public void Announcer_AsksOnce_WhenTheCameraHasArrived()
    {
        _audio.Follow(hasArrived: false);
        Assert.Empty(_voice.Said);

        _audio.Follow(hasArrived: true);
        _audio.Follow(hasArrived: false); // on the way to another faction
        _audio.Follow(hasArrived: true);

        Assert.Equal(["choose_glider"], _voice.Said);
    }

    [Fact]
    public void Choice_IsCalledByItsName_AndNotAskedForAnymore()
    {
        Press(new MenuInput { Vertical = 1 });
        Press(new MenuInput { Horizontal = -1 });
        Press(new MenuInput { Confirm = true });
        _audio.Follow(hasArrived: true);

        Assert.Equal(["pump_and_dump"], _voice.Said);
    }

    private void Press(MenuInput input) => _audio.Play(_selection.Handle(input), _selection);
}
