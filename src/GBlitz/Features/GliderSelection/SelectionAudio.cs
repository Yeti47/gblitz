using GBlitz.CrossCutting.Audio;
using GBlitz.Features.Gliders;

namespace GBlitz.Features.GliderSelection;

/// <summary>The music, the sounds, and the announcer of the selection.</summary>
/// <param name="music">Plays the music.</param>
/// <param name="sounds">Plays everything else.</param>
/// <param name="announcer">Asks for a glider, and says which one was chosen.</param>
internal sealed class SelectionAudio(IMusicPlayer music, ISoundPlayer sounds, IAnnouncer announcer)
{
    private const string Music = "music/glider_select.mp3";
    private const float Volume = 0.6f;

    private readonly int _move = sounds.AddEffect("sounds/menu_move.wav");
    private readonly int _confirm = sounds.AddEffect("sounds/menu_confirm.wav");
    private readonly int _back = sounds.AddEffect("sounds/menu_back.wav");
    private readonly int _deny = sounds.AddEffect("sounds/menu_deny.wav");
    private readonly int _chooseGlider = announcer.AddLine("announcer/choose_glider.wav");

    // by faction, in the order of the roster
    private readonly int[][] _callouts =
    [
        .. GliderRoster.Factions.Select(gliders =>
            gliders.Select(design => announcer.AddLine(design.Callout)).ToArray()
        ),
    ];
    private bool _isAsking;

    /// <summary>Starts the music. The announcer will ask for a glider.</summary>
    public void Start()
    {
        music.Loop(Music);
        _isAsking = true;
    }

    /// <summary>Asks for a glider once there is something to choose from, unless the player was faster.</summary>
    /// <param name="hasArrived">The camera has arrived at the gliders.</param>
    public void Follow(bool hasArrived)
    {
        if (_isAsking && hasArrived)
        {
            _isAsking = false;
            announcer.Say(_chooseGlider);
        }
    }

    /// <summary>Turns the music off or on.</summary>
    public void ToggleMusic() => music.ToggleMute();

    /// <summary>Makes a step audible.</summary>
    /// <param name="step">What the player's input led to.</param>
    /// <param name="selection">What is selected now.</param>
    public void Play(SelectionStep step, GliderSelection selection)
    {
        switch (step)
        {
            case SelectionStep.Moved:
                sounds.Play(_move, Volume);
                break;
            case SelectionStep.Chosen:
                sounds.Play(_confirm, Volume);
                announcer.Say(_callouts[selection.Faction][selection.Index]);
                _isAsking = false;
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
