using System.Numerics;

namespace GBlitz.Features.Factions;

/// <summary>A faction's emblem.</summary>
/// <param name="Name">Name of its folder in <c>assets/factions</c>.</param>
/// <param name="Shade">Its dark tone in menus, as shown on screen (sRGB). The light one is the faction's accent.</param>
public sealed record Crest(string Name, Vector3 Shade)
{
    /// <summary>Reads its image.</summary>
    /// <returns>A square PNG file with a transparent background.</returns>
    public byte[] ReadImage() =>
        File.ReadAllBytes(
            Path.Combine(AppContext.BaseDirectory, "Assets", "factions", Name, "crest.png")
        );
}
