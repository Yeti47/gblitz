using System.Diagnostics;
using GBlitz.Features.GliderSelection;
using GBlitz.Features.Race;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace GBlitz.Features.Game;

/// <summary>The way through the game: from choosing a glider to the race, and back.</summary>
public static class GameModule
{
    /// <summary>Plays the game, or measures a race if the options say so.</summary>
    /// <param name="services">The built services.</param>
    public static void RunGame(this IServiceProvider services)
    {
        var options = services.GetRequiredService<IOptions<RaceOptions>>().Value;
        if (options.BenchmarkFrames > 0)
        {
            services.GetRequiredService<RaceBenchmark>().Run();
            return;
        }

        var race = services.GetRequiredService<RaceGame>();
        var limit = options.Seconds > 0 ? TimeSpan.FromSeconds(options.Seconds) : TimeSpan.MaxValue;
        var started = Stopwatch.GetTimestamp();
        if (options.IsDecided && !race.Run(options.ToSetup(), limit))
        {
            return;
        }

        var selection = services.GetRequiredService<GliderSelectionScreen>();
        while (
            selection.TryChoose(limit - Stopwatch.GetElapsedTime(started), out var setup)
            && race.Run(setup, limit - Stopwatch.GetElapsedTime(started))
        ) { }
    }
}
