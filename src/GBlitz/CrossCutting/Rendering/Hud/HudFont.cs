using System.Numerics;
using System.Text.Json;

namespace GBlitz.CrossCutting.Rendering.Hud;

/// <summary>The characters and crests of the HUD: an atlas image, and where each of them is in it.</summary>
public sealed class HudFont
{
    private const char First = ' ';
    private const char Last = '~';

    private readonly Glyph[] _glyphs = new Glyph[Last - First + 1];
    private readonly Dictionary<string, Picture> _crests = [];

    private HudFont(byte[] atlas) => Atlas = atlas;

    /// <summary>The atlas, as a PNG file.</summary>
    internal ReadOnlyMemory<byte> Atlas { get; }

    /// <summary>A completely filled spot in the atlas, for drawing shapes.</summary>
    internal Vector4 SolidUv { get; private init; }

    /// <summary>Loads a font made by <c>assets/fonts/hud/build.py</c>.</summary>
    /// <param name="folder">The folder with <c>hud.json</c> and <c>hud.png</c>.</param>
    /// <returns>The font.</returns>
    public static HudFont Load(string folder)
    {
        using var document = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(folder, "hud.json"))
        );
        var root = document.RootElement;
        var size = root.GetProperty("size").GetSingle();
        var atlas = new Vector2(
            root.GetProperty("width").GetSingle(),
            root.GetProperty("height").GetSingle()
        );
        var solid = new Vector2(3) / atlas; // the top left corner is filled
        var font = new HudFont(File.ReadAllBytes(Path.Combine(folder, "hud.png")))
        {
            SolidUv = new Vector4(solid, solid.X, solid.Y),
        };
        foreach (var entry in root.GetProperty("glyphs").EnumerateObject())
        {
            var values = entry.Value.EnumerateArray().Select(value => value.GetSingle()).ToArray();
            var position = new Vector2(values[0], values[1]);
            var extent = new Vector2(values[2], values[3]);
            font._glyphs[entry.Name[0] - First] = new Glyph(
                new Vector4(
                    position / atlas,
                    (position.X + extent.X) / atlas.X,
                    (position.Y + extent.Y) / atlas.Y
                ),
                new Vector2(values[4], values[5]),
                extent / size,
                values[6]
            );
        }

        var spread = root.GetProperty("spread").GetSingle();
        foreach (var entry in root.GetProperty("crests").EnumerateObject())
        {
            var layers = entry
                .Value.EnumerateArray()
                .Select(layer =>
                    layer.EnumerateArray().Select(value => value.GetSingle()).ToArray()
                )
                .ToArray();
            var extent = new Vector2(layers[0][2], layers[0][3]);
            font._crests[entry.Name] = new Picture(
                [
                    .. layers.Select(layer =>
                    {
                        var position = new Vector2(layer[0], layer[1]) / atlas;
                        var end = position + extent / atlas;
                        return new Vector4(position, end.X, end.Y);
                    }),
                ],
                // the border that the distances need is not part of the crest
                extent / (extent.Y - 2 * spread)
            );
        }

        return font;
    }

    /// <summary>Width of a text, relative to the font size.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The width.</returns>
    public float Measure(ReadOnlySpan<char> text)
    {
        var width = 0f;
        foreach (var character in text)
        {
            width += this[character].Advance;
        }

        return width;
    }

    internal Glyph this[char character] =>
        _glyphs[(character is >= First and <= Last ? character : '?') - First];

    /// <summary>A crest from <c>assets/factions</c>.</summary>
    /// <param name="name">Name of its folder.</param>
    /// <returns>Its layers.</returns>
    internal Picture Crest(string name) =>
        _crests.TryGetValue(name, out var crest)
            ? crest
            : throw new ArgumentException(
                $"There is no crest '{name}' in the HUD's atlas. Run assets/fonts/hud/build.py.",
                nameof(name)
            );

    /// <summary>A drawing of several layers, each in one colour.</summary>
    /// <param name="Layers">Atlas positions, from back to front.</param>
    /// <param name="Size">Size of every layer, relative to the height of what is drawn on it.</param>
    internal sealed record Picture(Vector4[] Layers, Vector2 Size);

    /// <summary>A character. Everything but the atlas position is relative to the font size.</summary>
    internal readonly record struct Glyph(Vector4 Uv, Vector2 Offset, Vector2 Size, float Advance);
}
