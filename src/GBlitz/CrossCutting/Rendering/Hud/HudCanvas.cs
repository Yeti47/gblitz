using System.Numerics;

namespace GBlitz.CrossCutting.Rendering.Hud;

/// <summary>Where a text is, relative to its position.</summary>
public enum HudAlign
{
    /// <summary>Starts there.</summary>
    Left,

    /// <summary>Is centred there.</summary>
    Center,

    /// <summary>Ends there.</summary>
    Right,
}

/// <summary>
/// Collects what to draw in front of the scene. Whatever the resolution, the canvas is at least 1920 units wide and 1080
/// high, and exactly that in one direction: a wide window makes it wider, and a narrow one higher. Never allocates after
/// creation.
/// </summary>
/// <param name="font">The characters.</param>
public sealed class HudCanvas(HudFont font)
{
    /// <summary>The most characters and bars in one frame.</summary>
    public const int MaxQuads = 1024;

    /// <summary>The least height of the canvas.</summary>
    public const float MinHeight = 1080;

    /// <summary>The least width of the canvas. It has the shape of the picture that a camera fills.</summary>
    public const float MinWidth = MinHeight * Camera.FullAspectRatio;

    private readonly HudQuad[] _quads = new HudQuad[MaxQuads];
    private int _count;
    private float _scale;

    /// <summary>Width of the canvas.</summary>
    public float Width { get; private set; }

    /// <summary>Height of the canvas.</summary>
    public float Height { get; private set; }

    /// <summary>Everything added since <see cref="Clear"/>.</summary>
    public ReadOnlySpan<HudQuad> Quads => _quads.AsSpan(0, _count);

    /// <summary>Starts over, for a new frame.</summary>
    /// <param name="pixelWidth">Width of the frame.</param>
    /// <param name="pixelHeight">Height of the frame.</param>
    public void Clear(uint pixelWidth, uint pixelHeight)
    {
        _count = 0;
        _scale = MathF.Min(pixelWidth / MinWidth, pixelHeight / MinHeight);
        Width = pixelWidth / _scale;
        Height = pixelHeight / _scale;
    }

    /// <summary>Adds a line of text.</summary>
    /// <param name="text">The text; ASCII only.</param>
    /// <param name="x">Horizontal position.</param>
    /// <param name="baseline">The line the letters stand on.</param>
    /// <param name="size">Font size.</param>
    /// <param name="color">Colour and opacity.</param>
    /// <param name="align">Which part of the text is at <paramref name="x"/>.</param>
    public void Text(
        ReadOnlySpan<char> text,
        float x,
        float baseline,
        float size,
        Vector4 color,
        HudAlign align = HudAlign.Left
    )
    {
        x -= align switch
        {
            HudAlign.Center => font.Measure(text) * size / 2,
            HudAlign.Right => font.Measure(text) * size,
            _ => 0,
        };
        foreach (var character in text)
        {
            var glyph = font[character];
            if (character != ' ')
            {
                var corner = new Vector2(x, baseline) + glyph.Offset * size;
                var opposite = corner + glyph.Size * size;
                Add(
                    corner,
                    new Vector2(opposite.X, corner.Y),
                    new Vector2(corner.X, opposite.Y),
                    opposite,
                    glyph.Uv,
                    color
                );
            }

            x += glyph.Advance * size;
        }
    }

    /// <summary>Adds a crest.</summary>
    /// <param name="name">Name of its folder in <c>assets/factions</c>.</param>
    /// <param name="center">Its middle.</param>
    /// <param name="height">Its height.</param>
    /// <param name="colors">The colours of its outline, its dark tone, and its light tone.</param>
    public void Crest(string name, Vector2 center, float height, ReadOnlySpan<Vector4> colors)
    {
        var crest = font.Crest(name);
        var half = crest.Size * height / 2;
        for (var i = 0; i < crest.Layers.Length; i++)
        {
            Add(
                center - half,
                center + new Vector2(half.X, -half.Y),
                center + new Vector2(-half.X, half.Y),
                center + half,
                crest.Layers[i],
                colors[i],
                hasRim: i == 0 // the others would darken the layers below them
            );
        }
    }

    /// <summary>Adds a filled bar, slanted like the font.</summary>
    /// <param name="x">Left edge.</param>
    /// <param name="y">Upper edge.</param>
    /// <param name="width">Width.</param>
    /// <param name="height">Height.</param>
    /// <param name="color">Colour and opacity.</param>
    public void Bar(float x, float y, float width, float height, Vector4 color)
    {
        const float slant = 0.21f; // the font leans by 12 degrees
        Quad(
            new Vector2(x + height * slant, y),
            new Vector2(x + height * slant + width, y),
            new Vector2(x, y + height),
            new Vector2(x + width, y + height),
            color
        );
    }

    /// <summary>Adds a filled shape with four corners. Its edges are not smoothed: cover them with lines.</summary>
    /// <param name="topLeft">First corner.</param>
    /// <param name="topRight">Second corner.</param>
    /// <param name="bottomLeft">Third corner, below the first.</param>
    /// <param name="bottomRight">Fourth corner. The same as the third for a triangle.</param>
    /// <param name="color">Colour and opacity.</param>
    public void Quad(
        Vector2 topLeft,
        Vector2 topRight,
        Vector2 bottomLeft,
        Vector2 bottomRight,
        Vector4 color
    ) => Add(topLeft, topRight, bottomLeft, bottomRight, font.SolidUv, color);

    /// <summary>Adds a straight line with smooth edges.</summary>
    /// <param name="start">One end.</param>
    /// <param name="end">The other end.</param>
    /// <param name="thickness">Its thickness.</param>
    /// <param name="color">Colour and opacity.</param>
    public void Line(Vector2 start, Vector2 end, float thickness, Vector4 color)
    {
        var direction = end - start;
        if (direction == Vector2.Zero)
        {
            return;
        }

        direction = Vector2.Normalize(direction);
        var side = new Vector2(direction.Y, -direction.X) * (thickness / 2);
        Add(
            start + side,
            end + side,
            start - side,
            end - side,
            font.SolidUv,
            color,
            isSmooth: true
        );
    }

    private void Add(
        Vector2 topLeft,
        Vector2 topRight,
        Vector2 bottomLeft,
        Vector2 bottomRight,
        Vector4 uv,
        Vector4 color,
        bool isSmooth = false,
        bool hasRim = true
    )
    {
        if (_count < MaxQuads)
        {
            _quads[_count++] = new HudQuad(
                new Vector4(topLeft, topRight.X, topRight.Y) * _scale,
                new Vector4(bottomLeft, bottomRight.X, bottomRight.Y) * _scale,
                uv,
                color,
                new Vector4(isSmooth ? 1 : 0, hasRim ? 0 : 1, 0, 0)
            );
        }
    }
}
