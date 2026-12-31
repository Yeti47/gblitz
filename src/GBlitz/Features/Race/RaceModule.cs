using GBlitz.CrossCutting.Platform;
using GBlitz.CrossCutting.Rendering;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Features.Gliders;
using GBlitz.Features.Tracks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
        // Every race gets new objects instead of resetting old ones: nothing can be left over from the last one. Only the
        // models of gliders and tracks stay, which never change.
        services.AddSingleton<RaceStarter>(provider =>
            setup =>
            {
                var options = provider.GetRequiredService<IOptions<RaceOptions>>().Value;
                var track = provider.GetRequiredService<TrackModels>().Get(setup.Track);
                var session = new RaceSession(
                    track.Track,
                    setup.Glider.Stats.ToTuning(),
                    options.Laps,
                    options.Demo || options.BenchmarkFrames > 0,
                    options.Shortcuts
                );
                var scene = new RaceScene(
                    track,
                    setup.Glider.Design,
                    provider.GetRequiredService<GliderModels>(),
                    provider.GetRequiredService<IModelUploader>(),
                    provider.GetRequiredService<ISceneRenderer>()
                );
                return new RaceView(
                    session,
                    scene,
                    provider.GetRequiredService<HudCanvas>(),
                    provider.GetRequiredService<IOptions<GraphicsOptions>>()
                );
            }
        );
        services.AddSingleton<RaceAnnouncer>();
        services.AddSingleton<RaceAudio>();
        services.AddSingleton<RaceGame>();
        services.AddSingleton<RaceBenchmark>();
        return services;
    }
}

/// <summary>Prepares a race.</summary>
/// <param name="setup">The glider and the track.</param>
/// <returns>The race. To be disposed when it is over.</returns>
internal delegate RaceView RaceStarter(RaceSetup setup);
