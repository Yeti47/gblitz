using GBlitz.CrossCutting.Audio;
using GBlitz.Features.Tracks;

namespace GBlitz.Features.TrackSelection;

/// <summary>The sounds and the announcer of the track selection.</summary>
/// <param name="music">Keeps playing what the glider selection has started.</param>
/// <param name="sounds">Plays everything else.</param>
/// <param name="announcer">Asks for a track, and says which one was chosen.</param>
internal sealed class TrackSelectionAudio(
    IMusicPlayer music,
    ISoundPlayer sounds,
    IAnnouncer announcer
)
{
    private const float Volume = 0.6f; // as in the glider selection

    private readonly int _move = sounds.AddEffect("sounds/menu_move.wav");
    private readonly int _confirm = sounds.AddEffect("sounds/menu_confirm.wav");
    private readonly int _back = sounds.AddEffect("sounds/menu_back.wav");
    private readonly int _chooseTrack = announcer.AddLine("announcer/choose_track.wav");

    // in the order of the roster
    private readonly int[] _callouts =
    [
        .. TrackRoster.All.Select(design => announcer.AddLine(design.Callout)),
    ];
    private bool _isAsking;

    /// <summary>The announcer is still talking.</summary>
    public bool IsSpeaking => announcer.IsSpeaking;

    /// <summary>The announcer will ask for a track.</summary>
    public void Start() => _isAsking = true;

    /// <summary>Asks for a track once there is one to see, and once the glider's name has been said.</summary>
    /// <param name="hasArrived">The track is visible.</param>
    public void Follow(bool hasArrived)
    {
        if (_isAsking && hasArrived && !announcer.IsSpeaking)
        {
            _isAsking = false;
            announcer.Say(_chooseTrack);
        }
    }

    /// <summary>Turns the music off or on.</summary>
    public void ToggleMusic() => music.ToggleMute();

    /// <summary>Makes a step audible.</summary>
    /// <param name="step">What the player's input led to.</param>
    /// <param name="selection">What is selected now.</param>
    public void Play(TrackStep step, TrackSelection selection)
    {
        switch (step)
        {
            case TrackStep.Moved:
                sounds.Play(_move, Volume);
                break;
            case TrackStep.Chosen:
                sounds.Play(_confirm, Volume, pitch: 1.5f);
                announcer.Say(_callouts[selection.Index]);
                _isAsking = false;
                break;
            case TrackStep.Returned:
                sounds.Play(_back, Volume);
                break;
        }
    }
}
