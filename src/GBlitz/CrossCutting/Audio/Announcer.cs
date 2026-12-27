using Microsoft.Extensions.Options;
using SDL;
using static SDL.SDL3_mixer;

namespace GBlitz.CrossCutting.Audio;

/// <summary>A voice that says one thing at a time. Lines are loaded once and then referred to by a number.</summary>
public interface IAnnouncer
{
    /// <summary>A line is being said right now.</summary>
    bool IsSpeaking { get; }

    /// <summary>Loads a line.</summary>
    /// <param name="file">The file, below the asset folder.</param>
    /// <returns>Its number, for <see cref="Say"/>.</returns>
    int AddLine(string file);

    /// <summary>Says a line right away, and breaks off the one before.</summary>
    /// <param name="line">The line.</param>
    void Say(int line);
}

/// <inheritdoc />
/// <param name="mixer">The sound device.</param>
/// <param name="options">The volume, shared with the sound effects.</param>
public sealed unsafe class Announcer(AudioMixer mixer, IOptions<AudioOptions> options) : IAnnouncer
{
    private const int BreakOffMilliseconds = 80; // short, but without a click

    private readonly float _volume = Math.Clamp(options.Value.EffectsVolume, 0, 1);

    // tracks, stored as numbers because pointers can't be type arguments
    private readonly List<nint> _lines = [];
    private MIX_Track* _current;

    /// <inheritdoc />
    public bool IsSpeaking => _current is not null && MIX_TrackPlaying(_current);

    private bool IsSilent => mixer.Mixer is null || _volume == 0;

    /// <inheritdoc />
    public int AddLine(string file)
    {
        if (!IsSilent)
        {
            _lines.Add((nint)mixer.CreateTrack(mixer.Load(file, predecode: true), _volume));
        }

        return _lines.Count - 1;
    }

    /// <inheritdoc />
    public void Say(int line)
    {
        if (IsSilent)
        {
            return;
        }

        var track = (MIX_Track*)_lines[line];
        if (_current is not null && _current != track)
        {
            MIX_StopTrack(_current, MIX_TrackMSToFrames(_current, BreakOffMilliseconds));
        }

        _current = track;
        MIX_PlayTrack(track, 0);
    }
}
