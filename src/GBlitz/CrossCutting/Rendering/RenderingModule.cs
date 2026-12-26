using GBlitz.CrossCutting.Rendering.Hud;
using Microsoft.Extensions.DependencyInjection;

namespace GBlitz.CrossCutting.Rendering;

/// <summary>Drawing 3D scenes: models, materials, lighting.</summary>
public static class RenderingModule
{
    /// <summary>Registers the renderer.</summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddRendering(this IServiceCollection services)
    {
        services.AddSingleton(_ =>
            HudFont.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "fonts"))
        );
        services.AddSingleton<HudCanvas>();
        services.AddSingleton<ISceneRenderer, SceneRenderer>();
        services.AddSingleton<IModelUploader, ModelUploader>();
        return services;
    }
}
