using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks.Veil;

/// <summary>The surfaces of Blacklight Veil. Images come from <c>assets/tracks/blacklight_veil</c>.</summary>
internal static class VeilMaterials
{
    /// <summary>How many upright neon signs the sheet holds, side by side.</summary>
    public const int Signs = 8;

    /// <summary>How many ads the screens' sheet holds, four by four.</summary>
    public const int Ads = 16;

    /// <summary>The colour of the UV light, in linear HDR.</summary>
    public static Vector3 Ultraviolet { get; } = new(1.3f, 0.35f, 3.6f);

    public static byte[] Image(string name) =>
        File.ReadAllBytes(
            Path.Combine(
                AppContext.BaseDirectory,
                "Assets",
                "tracks",
                "blacklight_veil",
                $"{name}.png"
            )
        );

    /// <summary>Light without a surface to see: neon tubes, lanterns, paint under UV light.</summary>
    public static MaterialData Glowing(Vector3 light) =>
        new()
        {
            BaseColor = new Vector4(0.02f, 0.02f, 0.02f, 1),
            Emissive = light,
            Metallic = 0,
        };

    /// <summary>The front of a skyscraper, with some of its windows lit.</summary>
    public static MaterialData Facade(string name) =>
        new()
        {
            BaseColorImage = Image(name),
            EmissiveImage = Image($"{name}_light"),
            Emissive = new Vector3(2.4f),
            Metallic = 0.2f,
            Roughness = 0.35f,
        };

    /// <summary>Rows of small shops with lit doors, lanterns, and neon.</summary>
    public static MaterialData Shops() =>
        new()
        {
            BaseColorImage = Image("shops"),
            EmissiveImage = Image("shops_light"),
            Emissive = new Vector3(2.6f),
            Metallic = 0,
            Roughness = 0.7f,
        };

    public static MaterialData NeonSigns() =>
        new()
        {
            BaseColor = new Vector4(0.05f, 0.05f, 0.05f, 1),
            EmissiveImage = Image("signs"),
            Emissive = new Vector3(3),
            Metallic = 0,
        };

    public static MaterialData Screens() =>
        new()
        {
            Surface = SurfaceKind.Screen,
            BaseColorImage = Image("screens"),
            Emissive = new Vector3(1.5f),
        };

    public static MaterialData Mural() =>
        new()
        {
            BaseColor = new Vector4(0.015f, 0.01f, 0.02f, 1),
            EmissiveImage = Image("mural"),
            Emissive = Ultraviolet,
            Metallic = 0,
        };
}
