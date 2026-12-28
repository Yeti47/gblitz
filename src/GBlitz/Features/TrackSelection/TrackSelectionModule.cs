using Microsoft.Extensions.DependencyInjection;

namespace GBlitz.Features.TrackSelection;

/// <summary>The screen between the glider selection and the race, where the player chooses a track.</summary>
public static class TrackSelectionModule
{
    /// <summary>Registers the screen.</summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddTrackSelection(this IServiceCollection services)
    {
        services.AddSingleton<TrackSelection>();
        services.AddSingleton<TrackScene>();
        services.AddSingleton<TrackView>();
        services.AddSingleton<TrackSelectionAudio>();
        services.AddSingleton<TrackSelectionScreen>();
        return services;
    }
}
