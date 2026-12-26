using Microsoft.Extensions.Options;
using SDL;
using static SDL.SDL3_mixer;

namespace GBlitz.CrossCutting.Audio;

/// <summary>Plays sound effects. Sounds are loaded once and then referred to by a number.</summary>
public interface ISoundPlayer
{
    /// <summary>Loads a sound that plays all the time, silent at first.</summary>
    /// <param name="file">The file, below the asset folder.</param>
    /// <returns>Its number, for <see cref="SetLoop"/>.</returns>
    int AddLoop(string file);

    /// <summary>Changes how a loop sounds, from now on.</summary>
    /// <param name="loop">The loop.</param>
    /// <param name="volume">0 is silent, 1 is as recorded.</param>
    /// <param name="pitch">Playback speed; 2 is an octave higher.</param>
    /// <param name="pan">-1 is left, 1 is right.</param>
    void SetLoop(int loop, float volume, float pitch = 1, float pan = 0);

    /// <summary>Loads a sound that plays when something happens.</summary>
    /// <param name="file">The file, below the asset folder.</param>
    /// <returns>Its number, for <see cref="Play"/>.</returns>
    int AddEffect(string file);

    /// <summary>Plays an effect once. It may overlap with itself.</summary>
    /// <param name="effect">The effect.</param>
    /// <param name="volume">0 is silent, 1 is as recorded.</param>
    /// <param name="pitch">Playback speed; 2 is an octave higher.</param>
    /// <param name="pan">-1 is left, 1 is right.</param>
    void Play(int effect, float volume, float pitch = 1, float pan = 0);
}

/// <inheritdoc />
/// <param name="mixer">The sound device.</param>
/// <param name="options">The volume.</param>
public sealed unsafe class SoundPlayer(AudioMixer mixer, IOptions<AudioOptions> options)
    : ISoundPlayer
{
    private const int Voices = 3; // how often an effect can overlap with itself

    // what SDL_mixer accepts
    private const float MinPitch = 0.01f;
    private const float MaxPitch = 100;

    private readonly float _volume = Math.Clamp(options.Value.EffectsVolume, 0, 1);

    // tracks, stored as numbers because pointers can't be type arguments
    private readonly List<nint> _loops = [];
    private readonly List<nint[]> _effects = [];
    private int _voice;

    private bool IsSilent => mixer.Mixer is null || _volume == 0;

    /// <inheritdoc />
    public int AddLoop(string file)
    {
        if (!IsSilent)
        {
            var track = mixer.CreateTrack(mixer.Load(file, predecode: true), volume: 0);
            AudioMixer.Loop(track);
            _loops.Add((nint)track);
        }

        return _loops.Count - 1;
    }

    /// <inheritdoc />
    public void SetLoop(int loop, float volume, float pitch = 1, float pan = 0)
    {
        if (!IsSilent)
        {
            Shape((MIX_Track*)_loops[loop], volume, pitch, pan);
        }
    }

    /// <inheritdoc />
    public int AddEffect(string file)
    {
        if (!IsSilent)
        {
            var audio = mixer.Load(file, predecode: true);
            var voices = new nint[Voices];
            for (var i = 0; i < Voices; i++)
            {
                voices[i] = (nint)mixer.CreateTrack(audio, volume: 0);
            }

            _effects.Add(voices);
        }

        return _effects.Count - 1;
    }

    /// <inheritdoc />
    public void Play(int effect, float volume, float pitch = 1, float pan = 0)
    {
        if (!IsSilent)
        {
            _voice = (_voice + 1) % Voices;
            var track = (MIX_Track*)_effects[effect][_voice];
            Shape(track, volume, pitch, pan);
            MIX_PlayTrack(track, 0);
        }
    }

    private void Shape(MIX_Track* track, float volume, float pitch, float pan)
    {
        MIX_SetTrackGain(track, MathF.Max(0, volume) * _volume);
        MIX_SetTrackFrequencyRatio(track, Math.Clamp(pitch, MinPitch, MaxPitch));
        // equally loud everywhere: the squares of both sides add up to the same
        var (right, left) = MathF.SinCos((Math.Clamp(pan, -1, 1) + 1) * MathF.PI / 4);
        var gains = new MIX_StereoGains { left = left, right = right };
        MIX_SetTrackStereo(track, &gains);
    }
}
