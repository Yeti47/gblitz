using GBlitz.CrossCutting.Platform;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SDL;
using static SDL.SDL3;
using static SDL.SDL3_mixer;

namespace GBlitz.CrossCutting.Audio;

/// <summary>Plays background music.</summary>
public interface IMusicPlayer
{
    /// <summary>Plays a file from the start, over and over, instead of whatever was playing.</summary>
    /// <param name="file">The file, below the asset folder.</param>
    void Loop(string file);

    /// <summary>Silences the music, or makes it audible again. It keeps running meanwhile.</summary>
    void ToggleMute();
}

/// <summary>
/// Plays music with SDL_mixer, which decodes and mixes on its own thread. Without a working sound device the
/// game stays silent, as that is no reason not to race.
/// </summary>
public sealed unsafe class MusicPlayer : IMusicPlayer, IDisposable
{
    private const uint DefaultPlaybackDevice = 0xFFFFFFFF; // SDL_AUDIO_DEVICE_DEFAULT_PLAYBACK, a macro in C
    private const int Forever = -1;

    private readonly ILogger<MusicPlayer> _logger;
    private readonly float _volume;
    private readonly MIX_Mixer* _mixer;
    private readonly MIX_Track* _track;
    private MIX_Audio* _audio;
    private bool _isMuted;

    /// <summary>Opens the sound device.</summary>
    /// <param name="graphics">Owns SDL, which has to outlive the player.</param>
    /// <param name="options">The volume.</param>
    /// <param name="logger">Receives a warning if there is no sound.</param>
    public MusicPlayer(
        GraphicsContext graphics,
        IOptions<AudioOptions> options,
        ILogger<MusicPlayer> logger
    )
    {
        ArgumentNullException.ThrowIfNull(graphics);
        _logger = logger;
        _volume = Math.Clamp(options.Value.MusicVolume, 0, 1);
        if (_volume == 0)
        {
            return;
        }

        if (MIX_Init())
        {
            _mixer = MIX_CreateMixerDevice((SDL_AudioDeviceID)DefaultPlaybackDevice, null);
            _track = _mixer is null ? null : MIX_CreateTrack(_mixer);
        }

        if (_track is null)
        {
            _logger.LogWarning("Playing without sound: {Error}", SDL_GetError());
            return;
        }

        MIX_SetTrackGain(_track, _volume);
    }

    /// <inheritdoc />
    public void Loop(string file)
    {
        if (_track is null)
        {
            return;
        }

        var path = Path.Combine(AppContext.BaseDirectory, "Assets", file);
        var audio = SdlGuard.Check(MIX_LoadAudio(_mixer, path, predecode: false), $"load {path}");
        SdlGuard.Check(MIX_SetTrackAudio(_track, audio), $"select {path}");
        MIX_DestroyAudio(_audio); // null at first, which is fine
        _audio = audio;

        var properties = SDL_CreateProperties();
        SDL_SetNumberProperty(properties, MIX_PROP_PLAY_LOOPS_NUMBER, Forever);
        var isPlaying = MIX_PlayTrack(_track, properties);
        SDL_DestroyProperties(properties);
        SdlGuard.Check(isPlaying, $"play {path}");
        _logger.LogInformation("Playing {File}", file);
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

    /// <inheritdoc />
    public void Dispose()
    {
        if (_mixer is not null)
        {
            MIX_DestroyMixer(_mixer); // including its tracks
            MIX_DestroyAudio(_audio);
        }

        MIX_Quit();
    }
}
