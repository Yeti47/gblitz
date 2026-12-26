namespace GBlitz.CrossCutting.Audio;

/// <summary>How loud things are.</summary>
public sealed class AudioOptions
{
    /// <summary>The configuration section these options are bound to.</summary>
    public const string SectionName = "Audio";

    /// <summary>Volume of the music, from 0 (off) to 1. The default leaves headroom for sound effects.</summary>
    public float MusicVolume { get; set; } = 0.6f;
}
