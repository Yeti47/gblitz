using GBlitz.CrossCutting.Platform;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SDL;
using static SDL.SDL3;
using static SDL.SDL3_mixer;

namespace GBlitz.CrossCutting.Audio;

/// <summary>
/// The sound device, shared by music and effects. SDL_mixer decodes and mixes on its own thread. Without a working
/// device the game stays silent, as that is no reason not to race.
/// </summary>
public sealed unsafe class AudioMixer : IDisposable
{
    private const uint DefaultPlaybackDevice = 0xFFFFFFFF; // SDL_AUDIO_DEVICE_DEFAULT_PLAYBACK, a macro in C

    /// <summary>Opens the sound device.</summary>
    /// <param name="graphics">Owns SDL, which has to outlive the mixer.</param>
    /// <param name="options">When everything is turned off, no device is opened.</param>
    /// <param name="logger">Receives a warning if there is no sound.</param>
    public AudioMixer(
        GraphicsContext graphics,
        IOptions<AudioOptions> options,
        ILogger<AudioMixer> logger
    )
    {
        ArgumentNullException.ThrowIfNull(graphics);
        if (options.Value is { MusicVolume: <= 0, EffectsVolume: <= 0 })
        {
            return;
        }

        if (MIX_Init())
        {
            Mixer = MIX_CreateMixerDevice((SDL_AudioDeviceID)DefaultPlaybackDevice, null);
        }

        if (Mixer is null)
        {
            logger.LogWarning("Playing without sound: {Error}", SDL_GetError());
        }
    }

    /// <summary>Null without a sound device.</summary>
    internal MIX_Mixer* Mixer { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Mixer is not null)
        {
            MIX_DestroyMixer(Mixer); // including its tracks
        }

        MIX_Quit(); // including all loaded audio
    }

    /// <summary>Loads a file from the asset folder.</summary>
    internal MIX_Audio* Load(string file, bool predecode)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", file);
        return SdlGuard.Check(MIX_LoadAudio(Mixer, path, predecode), $"load {path}");
    }

    /// <summary>Creates something that plays one sound at a time.</summary>
    internal MIX_Track* CreateTrack(MIX_Audio* audio, float volume)
    {
        var track = SdlGuard.Check(MIX_CreateTrack(Mixer), "create an audio track");
        SdlGuard.Check(MIX_SetTrackAudio(track, audio), "select a sound");
        MIX_SetTrackGain(track, volume);
        return track;
    }

    /// <summary>Plays a track from the start, without end.</summary>
    internal static void Loop(MIX_Track* track)
    {
        const int forever = -1;
        var properties = SDL_CreateProperties();
        SDL_SetNumberProperty(properties, MIX_PROP_PLAY_LOOPS_NUMBER, forever);
        var isPlaying = MIX_PlayTrack(track, properties);
        SDL_DestroyProperties(properties);
        SdlGuard.Check(isPlaying, "play a loop");
    }
}
