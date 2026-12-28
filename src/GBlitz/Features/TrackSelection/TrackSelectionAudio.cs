using GBlitz.CrossCutting.Audio;

namespace GBlitz.Features.TrackSelection;

/// <summary>The sounds of the track selection.</summary>
/// <param name="music">Keeps playing what the glider selection has started.</param>
/// <param name="sounds">Plays everything else.</param>
internal sealed class TrackSelectionAudio(IMusicPlayer music, ISoundPlayer sounds)
{
    private const float Volume = 0.6f; // as in the glider selection

    private readonly int _move = sounds.AddEffect("sounds/menu_move.wav");
    private readonly int _confirm = sounds.AddEffect("sounds/menu_confirm.wav");
    private readonly int _back = sounds.AddEffect("sounds/menu_back.wav");

    /// <summary>Turns the music off or on.</summary>
    public void ToggleMusic() => music.ToggleMute();

    /// <summary>Makes a step audible.</summary>
    /// <param name="step">What the player's input led to.</param>
    public void Play(TrackStep step)
    {
        switch (step)
        {
            case TrackStep.Moved:
                sounds.Play(_move, Volume);
                break;
            case TrackStep.Finished:
                sounds.Play(_confirm, Volume, pitch: 1.5f);
                break;
            case TrackStep.Returned:
                sounds.Play(_back, Volume);
                break;
        }
    }
}
