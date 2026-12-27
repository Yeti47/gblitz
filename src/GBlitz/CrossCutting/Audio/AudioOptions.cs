namespace GBlitz.CrossCutting.Audio;

/// <summary>How loud things are.</summary>
public sealed class AudioOptions
{
    /// <summary>The configuration section these options are bound to.</summary>
    public const string SectionName = "Audio";

    /// <summary>Volume of the music, from 0 (off) to 1.</summary>
    public float MusicVolume { get; set; } = 0.65f;

    /// <summary>Volume of the sound effects and the announcer, from 0 (off) to 1.</summary>
    public float EffectsVolume { get; set; } = 0.8f;
}
