using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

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

    /// <summary>Opens the showroom, or measures it if the options say so.</summary>
    /// <param name="services">The built services.</param>
    public static void RunShowroom(this IServiceProvider services)
    {
        if (services.GetRequiredService<IOptions<ShowroomOptions>>().Value.BenchmarkFrames > 0)
        {
            services.GetRequiredService<ShowroomBenchmark>().Run();
        }
        else
        {
            services.GetRequiredService<ShowroomViewer>().Run();
        }
    }
}
