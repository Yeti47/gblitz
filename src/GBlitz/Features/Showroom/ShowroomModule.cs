using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GBlitz.Features.Showroom;

/// <summary>A viewer for the gliders, which also measures how fast they are drawn.</summary>
public static class ShowroomModule
{
    /// <summary>Registers the showroom.</summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Holds the <see cref="ShowroomOptions"/>.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddShowroom(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services
            .AddOptions<ShowroomOptions>()
            .Bind(configuration.GetSection(ShowroomOptions.SectionName));
        services.AddSingleton<Showroom>();
        services.AddSingleton<ShowroomViewer>();
        services.AddSingleton<ShowroomBenchmark>();
        return services;
    }
}
