using Microsoft.Extensions.DependencyInjection;

namespace GBlitz.Features.GliderSelection;

/// <summary>The screen before a race, where the player chooses and tunes a glider.</summary>
public static class GliderSelectionModule
{
    /// <summary>Registers the screen.</summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddGliderSelection(this IServiceCollection services)
    {
        services.AddSingleton<GliderSelection>();
        services.AddSingleton<SelectionScene>();
        services.AddSingleton<SelectionView>();
        services.AddSingleton<SelectionAudio>();
        services.AddSingleton<GliderSelectionScreen>();
        return services;
    }
}
