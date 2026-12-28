using GBlitz.CrossCutting.Platform;
using GBlitz.Features.Tracks;

namespace GBlitz.Features.TrackSelection;

/// <summary>What pressing a button in the track selection led to.</summary>
internal enum TrackStep
{
    /// <summary>Nothing.</summary>
    None,

    /// <summary>Another track.</summary>
    Moved,

    /// <summary>The race can start.</summary>
    Finished,

    /// <summary>Back to the glider.</summary>
    Returned,

    /// <summary>The player wants to close the game.</summary>
    Quit,
}

/// <summary>The player's way to a track. Remembers the last one for as long as the game runs.</summary>
internal sealed class TrackSelection
{
    /// <summary>Which track is selected, in the order of the roster.</summary>
    public int Index { get; private set; }

    /// <summary>The selected track.</summary>
    public TrackDesign Current => TrackRoster.All[Index];

    /// <summary>Reacts to the player.</summary>
    /// <param name="input">What was pressed.</param>
    /// <returns>What that led to.</returns>
    public TrackStep Handle(in MenuInput input)
    {
        if (input.Quit)
        {
            return TrackStep.Quit;
        }

        if (input.Back || input.Escape)
        {
            return TrackStep.Returned;
        }

        if (input.Confirm)
        {
            return TrackStep.Finished;
        }

        if (input.Horizontal == 0)
        {
            return TrackStep.None;
        }

        var count = TrackRoster.All.Count;
        Index = (Index + input.Horizontal + count) % count;
        return TrackStep.Moved;
    }
}
