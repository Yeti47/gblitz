using System.Diagnostics;
using GBlitz.Features.GliderSelection;
using GBlitz.Features.Race;
using GBlitz.Features.Tracks;
using GBlitz.Features.TrackSelection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace GBlitz.Features.Game;

/// <summary>The way through the game: from choosing a glider and a track to the race, and back.</summary>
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

        var gliders = services.GetRequiredService<GliderSelectionScreen>();
        var tracks = services.GetRequiredService<TrackSelectionScreen>();
        services.GetRequiredService<TrackModels>().Prepare(); // while the player is busy with the gliders
        var isReturning = false;
        while (gliders.TryChoose(TimeLeft(), isReturning, out var glider))
        {
            var step = tracks.Choose(TimeLeft(), out var track);
            isReturning = step == TrackStep.Returned;
            if (isReturning)
            {
                continue;
            }

            if (step == TrackStep.Quit || !race.Run(new RaceSetup(glider, track), TimeLeft()))
            {
                return;
            }
        }

        TimeSpan TimeLeft() => limit - Stopwatch.GetElapsedTime(started);
    }
}
