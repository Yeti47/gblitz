using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks.Peak;

/// <summary>The surfaces of Blizzard Peak. Every one is loaded once, because meshes only share images that are the same.</summary>
internal sealed class PeakMaterials
{
    /// <summary>Rock, ice, and the snow on both.</summary>
    public MaterialData Snow { get; } = LoadSnow();

    /// <summary>The crystals on the lake.</summary>
    public MaterialData Crystal { get; } =
        MaterialData.Load("crystal") with
        {
            BaseColor = new Vector4(0.62f, 0.82f, 1.05f, 1),
            Emissive = new Vector3(0.012f, 0.060f, 0.105f), // light that gets lost inside
        };

    /// <summary>The frozen lake.</summary>
    public MaterialData Lake { get; } =
        MaterialData.Load("lake") with
        {
            Surface = SurfaceKind.Terrain,
            BaseColor = new Vector4(0.62f, 0.86f, 1, 1),
        };

    /// <summary>The boughs of the firs, and the snow that they carry.</summary>
    public MaterialData Boughs { get; } =
        MaterialData.Load("fir") with
        {
            Surface = SurfaceKind.Foliage,
            BaseColor = new Vector4(0.80f, 0.95f, 1, 1),
        };

    /// <summary>The trunks of the firs, and the dark between their boughs.</summary>
    public MaterialData Shade { get; } = Plain(new Vector3(0.022f, 0.030f, 0.028f));

    /// <summary>A surface of one colour.</summary>
    /// <param name="color">The colour.</param>
    /// <returns>The material.</returns>
    public static MaterialData Plain(Vector3 color) =>
        new()
        {
            BaseColor = new Vector4(color, 1),
            Metallic = 0,
            Roughness = 0.9f,
        };

    /// <summary>A surface that glows by itself.</summary>
    /// <param name="light">Its light, in linear HDR.</param>
    /// <returns>The material.</returns>
    public static MaterialData Glowing(Vector3 light) =>
        Plain(new Vector3(0.02f)) with
        {
            Emissive = light,
        };

    private static MaterialData LoadSnow()
    {
        var ice = MaterialData.Load("glacier");
        return new MaterialData
        {
            Surface = SurfaceKind.Snow,
            BaseColor = new Vector4(0.50f, 0.51f, 0.58f, 1),
            Emissive = new Vector3(0.5f, 0.95f, 1.35f),
            BaseColorImage = MaterialData.Load("rock").BaseColorImage,
            NormalImage = MaterialData.Load("snow").NormalImage,
            OrmImage = ice.NormalImage,
            EmissiveImage = ice.BaseColorImage,
        };
    }
}
