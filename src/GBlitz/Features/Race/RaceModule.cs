using GBlitz.Features.Gliders;
using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Tracks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GBlitz.Features.Race;

/// <summary>Racing: one glider against the clock.</summary>
public static class RaceModule
{
    /// <summary>Registers the race.</summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Holds the <see cref="RaceOptions"/>.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddRace(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.AddOptions<RaceOptions>().Bind(configuration.GetSection(RaceOptions.SectionName));
        services.AddSingleton(provider =>
            GliderRoster.Find(provider.GetRequiredService<IOptions<RaceOptions>>().Value.Glider)
        );
        services.AddSingleton(provider =>
        {
            var options = provider.GetRequiredService<IOptions<RaceOptions>>().Value;
            var glider = provider.GetRequiredService<GliderDesign>();
            var stats = TuneOption.Apply(glider.Stats, options.Tune);
            provider
                .GetRequiredService<ILogger<GliderDesign>>()
                .LogInformation("{Glider}: {Stats}", glider.Name, stats);
            return stats.ToTuning();
        });
        services.AddSingleton(_ => new Track(FrostlineRing.Layout));
        services.AddSingleton(provider =>
        {
            var options = provider.GetRequiredService<IOptions<RaceOptions>>().Value;
            return new RaceSession(
                provider.GetRequiredService<Track>(),
                provider.GetRequiredService<GliderTuning>(),
                options.Laps,
                options.Demo || options.BenchmarkFrames > 0
            );
        });
        services.AddSingleton<RaceScene>();
        services.AddSingleton<RaceView>();
        services.AddSingleton<RaceAudio>();
        services.AddSingleton<RaceGame>();
        services.AddSingleton<RaceBenchmark>();
        return services;
    }

    /// <summary>Races, or measures a race if the options say so.</summary>
    /// <param name="services">The built services.</param>
    public static void RunRace(this IServiceProvider services)
    {
        var options = services.GetRequiredService<IOptions<RaceOptions>>().Value;
        if (options.BenchmarkFrames > 0)
        {
            services.GetRequiredService<RaceBenchmark>().Run();
            return;
        }

        var limit = options.Seconds > 0 ? TimeSpan.FromSeconds(options.Seconds) : TimeSpan.MaxValue;
        services.GetRequiredService<RaceGame>().Run(limit);
    }
}
