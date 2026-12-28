using Microsoft.Extensions.DependencyInjection;

namespace GBlitz.Features.Tracks;

/// <summary>The tracks to choose from.</summary>
public static class TracksModule
{
    /// <summary>Registers the tracks' models.</summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddTracks(this IServiceCollection services) =>
        services.AddSingleton<TrackModels>();
}
