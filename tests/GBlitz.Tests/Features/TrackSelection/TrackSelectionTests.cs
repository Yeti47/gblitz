using GBlitz.CrossCutting.Platform;
using GBlitz.Features.Tracks;
using GBlitz.Features.TrackSelection;

namespace GBlitz.Tests.Features.TrackSelection;

using TrackSelection = GBlitz.Features.TrackSelection.TrackSelection;

public sealed class TrackSelectionTests
{
    private readonly TrackSelection _selection = new();

    [Fact]
    public void LeftAndRight_GoAroundAllTracks()
    {
        Assert.Same(TrackRoster.All[0], _selection.Current);

        Assert.Equal(TrackStep.Moved, _selection.Handle(new(Horizontal: -1)));
        Assert.Same(TrackRoster.All[^1], _selection.Current);

        Assert.Equal(TrackStep.Moved, _selection.Handle(new(Horizontal: 1)));
        Assert.Same(TrackRoster.All[0], _selection.Current);
    }

    [Fact]
    public void Confirming_KeepsTheTrackForTheNextTime()
    {
        _selection.Handle(new(Horizontal: 1));

        Assert.Equal(TrackStep.Chosen, _selection.Handle(new(Confirm: true)));
        _selection.Start();
        Assert.Same(TrackRoster.All[1], _selection.Current);
        Assert.False(_selection.IsChosen);
    }

    [Fact]
    public void Choice_IsFinal_AndConfirmingAgainSkipsTheWait()
    {
        _selection.Handle(new(Confirm: true));

        Assert.Equal(TrackStep.None, _selection.Handle(new(Horizontal: 1)));
        Assert.Equal(TrackStep.None, _selection.Handle(new(Back: true)));
        Assert.Same(TrackRoster.All[0], _selection.Current);
        Assert.Equal(TrackStep.Finished, _selection.Handle(new(Confirm: true)));
    }

    [Fact]
    public void BackAndEscape_ReturnToTheGlider_AndOnlyClosingTheWindowQuits()
    {
        Assert.Equal(TrackStep.Returned, _selection.Handle(new(Back: true)));
        Assert.Equal(TrackStep.Returned, _selection.Handle(new(Escape: true)));
        Assert.Equal(TrackStep.Quit, _selection.Handle(new(Quit: true)));
        Assert.Equal(TrackStep.None, _selection.Handle(new MenuInput()));
    }
}
