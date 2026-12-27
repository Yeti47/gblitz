using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GBlitz.CrossCutting.Audio;

/// <summary>Everything audible.</summary>
public static class AudioModule
{
    /// <summary>Registers the audio services.</summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Holds the <see cref="AudioOptions"/>.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddAudio(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services
            .AddOptions<AudioOptions>()
            .Bind(configuration.GetSection(AudioOptions.SectionName));
        services.AddSingleton<AudioMixer>();
        services.AddSingleton<IMusicPlayer, MusicPlayer>();
        services.AddSingleton<ISoundPlayer, SoundPlayer>();
        services.AddSingleton<IAnnouncer, Announcer>();
        return services;
    }
}
