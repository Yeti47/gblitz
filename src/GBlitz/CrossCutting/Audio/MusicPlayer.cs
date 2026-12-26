using Microsoft.Extensions.Options;
using SDL;
using static SDL.SDL3_mixer;

namespace GBlitz.CrossCutting.Audio;

/// <summary>Plays background music.</summary>
public interface IMusicPlayer
{
    /// <summary>Plays a file from the start, over and over. To be called once.</summary>
    /// <param name="file">The file, below the asset folder.</param>
    void Loop(string file);

    /// <summary>Silences the music, or makes it audible again. It keeps running meanwhile.</summary>
    void ToggleMute();
}

/// <inheritdoc />
/// <param name="mixer">The sound device.</param>
/// <param name="options">The volume.</param>
public sealed unsafe class MusicPlayer(AudioMixer mixer, IOptions<AudioOptions> options)
    : IMusicPlayer
{
    private readonly float _volume = Math.Clamp(options.Value.MusicVolume, 0, 1);
    private MIX_Track* _track;
    private bool _isMuted;

    /// <inheritdoc />
    public void Loop(string file)
    {
        if (mixer.Mixer is null || _volume == 0)
        {
            return;
        }

        // decoded while playing: a whole song would take up 80 MB
        _track = mixer.CreateTrack(mixer.Load(file, predecode: false), _isMuted ? 0 : _volume);
        AudioMixer.Loop(_track);
    }

    /// <inheritdoc />
    public void ToggleMute()
    {
        _isMuted = !_isMuted;
        if (_track is not null)
        {
            MIX_SetTrackGain(_track, _isMuted ? 0 : _volume);
        }
    }
}
