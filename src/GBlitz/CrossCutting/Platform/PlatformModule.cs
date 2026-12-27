using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GBlitz.CrossCutting.Platform;

/// <summary>SDL: the window, the GPU device, input, and the targets a frame can be drawn to.</summary>
public static class PlatformModule
{
    /// <summary>Registers the platform services.</summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Holds the <see cref="GraphicsOptions"/>.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddPlatform(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services
            .AddOptions<GraphicsOptions>()
            .Bind(configuration.GetSection(GraphicsOptions.SectionName));
        services.AddSingleton<GraphicsContext>();
        services.AddSingleton<WindowTarget>();
        services.AddSingleton<OffscreenTarget>();
        services.AddSingleton<IViewerInputReader, SdlViewerInputReader>();
        services.AddSingleton<SdlInputReader>();
        services.AddSingleton<IPilotInputReader>(provider =>
            provider.GetRequiredService<SdlInputReader>()
        );
        services.AddSingleton<IMenuInputReader>(provider =>
            provider.GetRequiredService<SdlInputReader>()
        );
        return services;
    }
}
