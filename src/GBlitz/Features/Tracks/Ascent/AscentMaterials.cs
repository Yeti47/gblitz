using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks.Ascent;

/// <summary>The surfaces of the palace and everything that belongs to it.</summary>
internal static class AscentMaterials
{
    /// <summary>Metres that a picture of <see cref="Facade"/> covers: two rows of four windows.</summary>
    public const float FacadeTile = 36;

    /// <summary>Metres that a picture of <see cref="Gold"/> covers.</summary>
    public const float GoldTile = 9;

    /// <summary>Gold with carved knotwork.</summary>
    public static MaterialData Gold { get; } =
        MaterialData.Load("gilded") with
        {
            BaseColor = new Vector4(3.1f, 2.9f, 2.5f, 1),
        };

    /// <summary>Walls with tall windows, which shine.</summary>
    public static MaterialData Facade { get; } =
        MaterialData.Load("palace") with
        {
            BaseColor = new Vector4(1.35f, 1.15f, 0.92f, 1),
            Emissive = new Vector3(3.4f, 2.2f, 1.0f),
        };

    /// <summary>Smooth gold, for statues and thin trim.</summary>
    public static MaterialData PlainGold { get; } =
        new()
        {
            BaseColor = new Vector4(1.0f, 0.74f, 0.34f, 1),
            Metallic = 1,
            Roughness = 0.34f,
        };

    /// <summary>Warm, pale stone.</summary>
    public static MaterialData Ivory { get; } =
        new()
        {
            BaseColor = new Vector4(0.74f, 0.60f, 0.46f, 1),
            Metallic = 0,
            Roughness = 0.55f,
        };

    /// <summary>Lines of light.</summary>
    public static MaterialData Glow { get; } =
        new()
        {
            BaseColor = new Vector4(0.02f, 0.02f, 0.02f, 1),
            Emissive = new Vector3(5.0f, 3.1f, 1.0f),
            Metallic = 0,
        };

    /// <summary>Crystal that has caught the sun.</summary>
    public static MaterialData Crystal { get; } =
        new()
        {
            BaseColor = new Vector4(0.85f, 0.88f, 1, 1),
            Emissive = new Vector3(1.5f, 1.35f, 1.9f),
            Metallic = 0,
            Roughness = 0.08f,
        };

    /// <summary>Two banners side by side.</summary>
    public static MaterialData Banners { get; } =
        new()
        {
            BaseColorImage = Image("banners"),
            // the sun shines through them
            EmissiveImage = Image("banners"),
            BaseColor = new Vector4(1.5f, 1.3f, 1.2f, 1),
            Emissive = new Vector3(0.45f, 0.32f, 0.24f),
            Metallic = 0,
            Roughness = 0.8f,
        };

    /// <summary>The front of a round shield.</summary>
    public static MaterialData Shield { get; } =
        new()
        {
            BaseColorImage = Image("shield"),
            EmissiveImage = Image("shield"), // most of them are seen against the sun
            Emissive = new Vector3(0.75f, 0.55f, 0.42f),
            BaseColor = new Vector4(1.6f, 1.4f, 1.2f, 1),
            Metallic = 0.35f,
            Roughness = 0.45f,
        };

    /// <summary>The surfaces of the models that <c>assets/tracks/glorys_ascent/statues.py</c> makes.</summary>
    public static IReadOnlyDictionary<string, MaterialData> Statues { get; } =
        new Dictionary<string, MaterialData>
        {
            ["gold"] = PlainGold,
            ["ivory"] = Ivory,
            ["steel"] = PlainGold with { BaseColor = new Vector4(0.32f, 0.22f, 0.13f, 1) },
            ["enamel"] = Ivory with
            {
                BaseColor = new Vector4(0.42f, 0.018f, 0.03f, 1),
                Roughness = 0.3f,
            },
            ["glow"] = Glow,
        };

    /// <summary>Places copies of a statue.</summary>
    /// <param name="name">Its file.</param>
    /// <param name="places">Where they stand.</param>
    /// <returns>Their parts, in blocks.</returns>
    public static IEnumerable<MeshData> PlaceStatues(
        string name,
        IReadOnlyList<Matrix4x4> places
    ) =>
        new GlbModelLoader()
            .Load($"tracks/glorys_ascent/{name}.glb")
            .Meshes.SelectMany(mesh =>
                Blocks.Split((mesh with { Material = Statues[mesh.Name] }).At(places))
            );

    private static byte[] Image(string name) =>
        File.ReadAllBytes(
            Path.Combine(
                AppContext.BaseDirectory,
                "Assets",
                "tracks",
                "glorys_ascent",
                $"{name}.png"
            )
        );
}
