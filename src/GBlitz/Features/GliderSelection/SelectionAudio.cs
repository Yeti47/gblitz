using GBlitz.CrossCutting.Audio;

namespace GBlitz.Features.GliderSelection;

/// <summary>The music and the sounds of the selection.</summary>
/// <param name="music">Plays the music.</param>
/// <param name="sounds">Plays everything else.</param>
internal sealed class SelectionAudio(IMusicPlayer music, ISoundPlayer sounds)
{
    private const string Music = "music/glider_select.mp3";
    private const float Volume = 0.6f;

    private readonly int _move = sounds.AddEffect("sounds/menu_move.wav");
    private readonly int _confirm = sounds.AddEffect("sounds/menu_confirm.wav");
    private readonly int _back = sounds.AddEffect("sounds/menu_back.wav");
    private readonly int _deny = sounds.AddEffect("sounds/menu_deny.wav");

    /// <summary>Starts the music.</summary>
    public void Start() => music.Loop(Music);

    /// <summary>Turns the music off or on.</summary>
    public void ToggleMusic() => music.ToggleMute();

    /// <summary>Makes a step audible.</summary>
    /// <param name="step">What the player's input led to.</param>
    public void Play(SelectionStep step)
    {
        switch (step)
        {
            case SelectionStep.Moved:
                sounds.Play(_move, Volume);
                break;
            case SelectionStep.Chosen:
                sounds.Play(_confirm, Volume);
                break;
            case SelectionStep.Finished:
                sounds.Play(_confirm, Volume, pitch: 1.5f);
                break;
            case SelectionStep.Returned:
                sounds.Play(_back, Volume);
                break;
            case SelectionStep.Refused:
                sounds.Play(_deny, Volume);
                break;
        }
    }
}
