using Microsoft.Extensions.DependencyInjection;

namespace GBlitz.Features.Gliders;

/// <summary>The gliders of the game: what they can do and what they look like.</summary>
public static class GlidersModule
{
    /// <summary>Registers the gliders.</summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddGliders(this IServiceCollection services) =>
        services.AddSingleton<GliderModels>();
}
