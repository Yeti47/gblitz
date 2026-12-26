using System.Numerics;
using System.Text.Json;

namespace GBlitz.CrossCutting.Rendering.Hud;

/// <summary>The characters of the HUD: an atlas image, and where each of them is in it.</summary>
public sealed class HudFont
{
    private const char First = ' ';
    private const char Last = '~';

    private readonly Glyph[] _glyphs = new Glyph[Last - First + 1];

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

    /// <summary>A character. Everything but the atlas position is relative to the font size.</summary>
    internal readonly record struct Glyph(Vector4 Uv, Vector2 Offset, Vector2 Size, float Advance);
}
