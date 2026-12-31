using System.Numerics;
using System.Runtime.InteropServices;

namespace GBlitz.CrossCutting.Models;

/// <summary>A 3D model in main memory, independent of file format and GPU.</summary>
/// <param name="Meshes">The parts, each with one material.</param>
/// <param name="Sockets">Named attachment points for effects and cameras.</param>
public sealed record ModelData(
    IReadOnlyList<MeshData> Meshes,
    IReadOnlyDictionary<string, Matrix4x4> Sockets
)
{
    /// <summary>Radius around the origin that contains every vertex.</summary>
    public float Radius { get; } =
        Meshes
            .SelectMany(mesh => mesh.Vertices)
            .Select(vertex => vertex.Position.Length())
            .DefaultIfEmpty()
            .Max();
}

/// <summary>Triangles sharing a material, in model space.</summary>
/// <param name="Name">The part's name in the source file.</param>
/// <param name="Vertices">The vertices.</param>
/// <param name="Indices">Three per triangle, counter-clockwise from the front.</param>
/// <param name="Material">The surface.</param>
public sealed record MeshData(
    string Name,
    Vertex[] Vertices,
    uint[] Indices,
    MaterialData Material
);

/// <summary>A vertex, laid out as the shaders read it.</summary>
/// <param name="Position">Position in metres.</param>
/// <param name="Normal">Surface normal.</param>
/// <param name="Tangent">Tangent; W is the bitangent's sign.</param>
/// <param name="Uv">Texture coordinate, origin at the top left.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct Vertex(Vector3 Position, Vector3 Normal, Vector4 Tangent, Vector2 Uv);

/// <summary>A glTF metallic-roughness material. Images are encoded files (PNG); empty when not used.</summary>
public sealed record MaterialData
{
    /// <summary>Loads a material made by <c>assets/materials/build.py</c>. It repeats without seams.</summary>
    /// <param name="name">Name of its folder.</param>
    /// <returns>The material.</returns>
    public static MaterialData Load(string name)
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Assets", "materials", name);
        var light = Path.Combine(folder, "light.png"); // only some of them shine
        return new MaterialData
        {
            BaseColorImage = File.ReadAllBytes(Path.Combine(folder, "color.png")),
            NormalImage = File.ReadAllBytes(Path.Combine(folder, "normal.png")),
            OrmImage = File.ReadAllBytes(Path.Combine(folder, "orm.png")),
            EmissiveImage = File.Exists(light) ? File.ReadAllBytes(light) : [],
        };
    }

    /// <summary>Loads a sky from <c>assets/skies</c>.</summary>
    /// <param name="name">Name of its file.</param>
    /// <returns>A material for the inside of a mesh that surrounds the camera.</returns>
    public static MaterialData LoadSky(string name) =>
        new()
        {
            Surface = SurfaceKind.Sky,
            BaseColorImage = File.ReadAllBytes(
                Path.Combine(AppContext.BaseDirectory, "Assets", "skies", $"{name}.png")
            ),
        };

    /// <summary>Tint and opacity, multiplied with the base colour image.</summary>
    public Vector4 BaseColor { get; init; } = Vector4.One;

    /// <summary>Emitted light, multiplied with the emissive image.</summary>
    public Vector3 Emissive { get; init; }

    /// <summary>Multiplied with the ORM image's blue channel.</summary>
    public float Metallic { get; init; } = 1;

    /// <summary>Multiplied with the ORM image's green channel.</summary>
    public float Roughness { get; init; } = 1;

    /// <summary>Blended over what is behind it, and visible from both sides.</summary>
    public bool IsTransparent { get; init; }

    /// <summary>
    /// Only for a <see cref="SurfaceKind.Track"/>: metres that the images cover, on a surface without any markings. 0 is a
    /// road, with panels of the usual size.
    /// </summary>
    public float Tile { get; init; }

    /// <summary>
    /// Only for a <see cref="SurfaceKind.Track"/>: how wet it is, from 0 to 1. Water mirrors the thunderstorm of
    /// <see cref="SurfaceKind.Storm"/>, except where the road leads below an altitude of 0.
    /// </summary>
    public float Wetness { get; init; }

    /// <summary>What kind of surface it is.</summary>
    public SurfaceKind Surface { get; init; }

    /// <summary>Base colour, sRGB.</summary>
    public ReadOnlyMemory<byte> BaseColorImage { get; init; }

    /// <summary>Tangent-space normals, +Y up.</summary>
    public ReadOnlyMemory<byte> NormalImage { get; init; }

    /// <summary>Occlusion, roughness, metallic in R, G, B.</summary>
    public ReadOnlyMemory<byte> OrmImage { get; init; }

    /// <summary>Emitted light, sRGB.</summary>
    public ReadOnlyMemory<byte> EmissiveImage { get; init; }
}

/// <summary>Surfaces that are drawn differently.</summary>
public enum SurfaceKind
{
    /// <summary>Lit, with the material's images.</summary>
    Standard,

    /// <summary>
    /// A race track, with its markings. Texture coordinates are metres across (from the centre line) and along
    /// (from the start line). The tangent holds half the track's width (X), 1 where a jump is ahead (Y), and the middle (Z) and
    /// half width (W) of a recharge strip. A negative W is how much of it is under snow instead, from 0 to -1. A Y of -1 turns the strip into a surface that burns, and -2 into a magnetic one.
    /// With a W of 0, Z is how much of a rainbow the road is, from 0 to 1.
    /// The emitted light is the colour of the lines along its edges, and of what shines in the emissive image, if there is one.
    /// </summary>
    Track,

    /// <summary>
    /// Light without a surface, in the base colour. It fades with the texture coordinate's Y, from 0 to 1. With an
    /// X of 0, it is also soft towards the outline.
    /// </summary>
    Glow,

    /// <summary>
    /// A vast, level surface. Its images are combined so that their repetition doesn't show. Texture coordinates are
    /// metres.
    /// </summary>
    Terrain,

    /// <summary>
    /// Mountains, with snow where it would stay. The base colour image is the rock, and repeats. The normal map and the ORM
    /// image cover the whole landscape once, seen from above with -Z at the top; there, green is where snow gathers. The
    /// tangent's X is how deep a place is in the mist, from 0 to 1.
    /// The tangent's Y is how much more snow it holds than usual, and a Z of 1 gives it tilted layers of rock in different
    /// colours. The blue channel of the ORM image is how much of the sun is blocked.
    /// </summary>
    Mountain,

    /// <summary>
    /// Bare rock in the light of lamps. Its images repeat, and are projected from three sides: no texture coordinates needed.
    /// The tangent holds the light that arrives from lamps (X, Y, Z), and how open the place is to the sky, from 0 to 1 (W).
    /// The first texture coordinate is its heat: from 0 to 1, more and more of it glows with the emitted light.
    /// </summary>
    Rock,

    /// <summary>
    /// Rock and ice under snow, which stays wherever it isn't too steep. The images repeat, and are projected from three
    /// sides: the rock (base colour), the bumps of the snow (normals), the bumps of the ice (in place of the ORM image), and the
    /// ice (emissive). The tangent holds the light that arrives from lamps (X, Y, Z), and how open the place is to the sky,
    /// from 0 to 1 (W). The texture coordinate says whether it is rock (0) or ice (1), and how much snow stays: 0.5 is usual,
    /// 0 is none, and 1 even covers walls. The emitted light is what comes out of the ice.
    /// </summary>
    Snow,

    /// <summary>
    /// Forests, meadows, and mountains, mostly seen from above. The images repeat: the crowns of trees (base colour, and
    /// their bumps as normals), the meadow (emissive), and the rock on steep slopes (in place of the ORM image). The
    /// texture coordinate says how much of the ground is under trees (X), and how much snow lies there (Y), both from 0
    /// to 1. The tangent's W is how open the place is to the sky.
    /// </summary>
    Land,

    /// <summary>
    /// The upper or the lower side of a layer of clouds, as billows. The colour is that of the <c>CloudLayer</c>. The
    /// texture coordinate says how much sun reaches a place (X), and how open it is to the sky (Y), both from 0 to 1.
    /// </summary>
    Cloud,

    /// <summary>
    /// Twigs, on faces that are visible from both sides. The base colour's alpha is their outline. Snow lies on the
    /// front, along the ORM image's green channel, and has the bumps of the normal map; without any metal, there is none.
    /// The tangent holds the direction of
    /// the first texture coordinate (X, Y, Z), and how open the place is to the sky, from 0 to 1 (W).
    /// </summary>
    Foliage,

    /// <summary>
    /// A body of ice that isn't quite of this world: it glows along its outline, and shines through the haze. The images
    /// repeat, and are projected from three sides of the model: the ice (base colour), and its bumps (normals). The second
    /// texture coordinate runs from the root (0) to the tip (1) of a splinter, which light gathers in. The base colour's
    /// alpha is how many times the ice repeats per metre of the model, and the emitted light is that of the outline.
    /// </summary>
    Spirit,

    /// <summary>
    /// The base colour image as a panorama of the sky, infinitely far away: all around from left to right, with the sun in
    /// the middle, and from straight up to the horizon. The mesh only has to surround the camera.
    /// </summary>
    Sky,

    /// <summary>
    /// A sky full of storm clouds, computed instead of painted, infinitely far away. They move, and lightning strikes in the
    /// distance. Below the horizon, it is upside down: what water mirrors. The mesh only has to surround the camera.
    /// </summary>
    Storm,

    /// <summary>
    /// Calm water below a <see cref="Storm"/>. It only covers what is below it, so what it mirrors has to be there, upside
    /// down. A texture coordinate of 1 (X) is for where nothing is: there, it mirrors the sky by itself. The base
    /// colour is what comes back from the depth.
    /// </summary>
    Water,

    /// <summary>
    /// Grass that the wind runs through, with bare soil and puddles in between, and rock where it is steep. The images repeat:
    /// the grass (base colour, and its bumps as normals), and the rock (emissive), which the emitted light tints. No texture
    /// coordinates needed. The tangent's W is how open the place is to the sky.
    /// </summary>
    Prairie,

    /// <summary>
    /// The blades of grass on a <see cref="Prairie"/>, with the same base colour and image: a square patch of them. Copies are
    /// not placed by a matrix, but by the ground below them. How, and what the vertices hold, is written in grass.vert.
    /// </summary>
    Grass,

    /// <summary>
    /// Molten rock that flows, with a dark crust where the base colour image is dark. Texture coordinates are metres across
    /// and along the flow. The tangent holds how fast it flows (X) and how large the image is (Y), both in metres.
    /// </summary>
    Lava,

    /// <summary>
    /// Smoke that rises, on a shell around a column. The texture coordinate goes once around (X) and from the foot to the
    /// top (Y). The tangent holds how fast it rises in heights per second (X), and how many billows there are around (Y) and
    /// along (Z). The emitted light is that of the fire at its foot.
    /// </summary>
    Smoke,

    /// <summary>
    /// A screen that shows ads, or pictures of the race. The base colour image holds <c>4 x 2</c> ads, which follow each other;
    /// texture coordinates run from 0 to 1 across the screen. The tangent's X is which ad it begins with, or negative for
    /// a screen that shows the race, while there are pictures of it.
    /// </summary>
    Screen,
}
