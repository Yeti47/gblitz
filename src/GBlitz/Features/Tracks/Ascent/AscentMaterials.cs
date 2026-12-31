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

    /// <summary>
    /// The same for the Valkyries, who are seen against the sun: their front would only mirror the violet sky behind the player.
    /// A soft light from the front is part of their pictures.
    /// </summary>
    private static MaterialData ShadedGold { get; } =
        PlainGold with
        {
            BaseColor = new Vector4(1.0f, 0.66f, 0.22f, 1),
            Emissive = new Vector3(0.62f, 0.31f, 0.055f),
        };

    /// <summary>Dark metal, for shafts and beaks.</summary>
    private static MaterialData Bronze { get; } =
        PlainGold with
        {
            BaseColor = new Vector4(0.32f, 0.22f, 0.13f, 1),
        };

    /// <summary>Warm, pale stone.</summary>
    public static MaterialData Ivory { get; } =
        new()
        {
            BaseColor = new Vector4(0.74f, 0.60f, 0.46f, 1),
            Metallic = 0,
            Roughness = 0.55f,
        };

    /// <summary>The bark of the world tree.</summary>
    public static MaterialData Bark { get; } =
        MaterialData.Load("bark") with
        {
            BaseColor = new Vector4(2.0f, 1.55f, 1.15f, 1),
        };

    /// <summary>The same in the light of the sap, for what has to be seen in time.</summary>
    public static MaterialData PaleBark { get; } =
        Bark with
        {
            BaseColor = new Vector4(2.6f, 2.0f, 1.4f, 1),
            EmissiveImage = Bark.BaseColorImage,
            Emissive = new Vector3(0.55f, 0.30f, 0.09f),
        };

    /// <summary>Lines of light.</summary>
    public static MaterialData Glow { get; } =
        new()
        {
            BaseColor = new Vector4(0.02f, 0.02f, 0.02f, 1),
            Emissive = new Vector3(5.0f, 3.1f, 1.0f),
            Metallic = 0,
        };

    /// <summary>Lines of light where it burns.</summary>
    public static MaterialData Ember { get; } =
        Glow with
        {
            Emissive = new Vector3(4.6f, 1.75f, 0.15f),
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

    /// <summary>The surfaces of the swans, made by <c>assets/tracks/glorys_ascent/statues.py</c>.</summary>
    public static IReadOnlyDictionary<string, MaterialData> Swan { get; } =
        new Dictionary<string, MaterialData>
        {
            ["gold"] = PlainGold,
            ["ivory"] = Ivory,
            ["steel"] = Bronze,
            ["glow"] = Glow,
        };

    /// <summary>
    /// The surfaces of the Valkyries, made by <c>assets/tracks/glorys_ascent/valkyrie.py</c>. Pictures of her sculpture give
    /// the light model its fine shapes.
    /// </summary>
    public static IReadOnlyDictionary<string, MaterialData> Valkyrie { get; } =
        new Dictionary<string, MaterialData>
        {
            ["gold"] = Sculpted(ShadedGold, "gold"),
            ["wings"] = Sculpted(ShadedGold, "wings"),
            ["ivory"] = Sculpted(
                Ivory with
                {
                    Emissive = new Vector3(0.24f, 0.155f, 0.085f),
                },
                "ivory"
            ),
            ["plain"] = PlainGold,
            ["steel"] = Bronze,
            ["stone"] = Ivory,
            ["carved"] = Gold,
            ["shield"] = Shield,
            ["glow"] = Glow,
        };

    /// <summary>Places copies of a statue.</summary>
    /// <param name="name">Its file.</param>
    /// <param name="surfaces">Of its parts, by their names.</param>
    /// <param name="places">Where they stand.</param>
    /// <returns>Their parts, in blocks.</returns>
    public static IEnumerable<MeshData> PlaceStatues(
        string name,
        IReadOnlyDictionary<string, MaterialData> surfaces,
        IReadOnlyList<Matrix4x4> places
    ) =>
        new GlbModelLoader()
            .Load($"tracks/glorys_ascent/{name}.glb")
            .Meshes.SelectMany(mesh =>
                Blocks.Split((mesh with { Material = surfaces[mesh.Name] }).At(places))
            );

    private static MaterialData Sculpted(MaterialData material, string part) =>
        material with
        {
            NormalImage = Image($"valkyrie_{part}_normal"),
            OrmImage = Image($"valkyrie_{part}_orm"),
            EmissiveImage = Image($"valkyrie_{part}_light"),
        };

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
