using System.Numerics;
using GBlitz.CrossCutting.Rendering.Hud;

namespace GBlitz.Tests.CrossCutting.Rendering.Hud;

public sealed class HudCanvasTests
{
    private static readonly HudFont Font = HudFont.Load(
        Path.Combine(AppContext.BaseDirectory, "Assets", "fonts")
    );

    [Fact]
    public void Text_ScalesWithTheResolution()
    {
        var canvas = new HudCanvas(Font);
        canvas.Clear(1920, 1080);
        canvas.Text("A", 100, 200, 50, Vector4.One);
        var small = Assert.Single(canvas.Quads.ToArray());

        canvas.Clear(3840, 2160);
        canvas.Text("A", 100, 200, 50, Vector4.One);
        var large = Assert.Single(canvas.Quads.ToArray());

        Assert.Equal(1920, canvas.Width);
        Assert.Equal((small.Top * 2, small.Bottom * 2), (large.Top, large.Bottom));
    }

    [Fact]
    public void Crest_StacksItsLayers_AroundItsMiddle()
    {
        var canvas = new HudCanvas(Font);
        canvas.Clear(1920, 1080);
        Vector4[] colors = [Vector4.UnitX, Vector4.UnitY, Vector4.UnitZ];

        canvas.Crest("talon_federation", new Vector2(300, 200), 100, colors);

        var layers = canvas.Quads.ToArray();
        Assert.Equal(colors, layers.Select(layer => layer.Color));
        Assert.Equal(3, layers.Select(layer => layer.Uv).Distinct().Count());
        Assert.All(layers, layer =>
        {
            Assert.Equal(300, (layer.Top.X + layer.Bottom.Z) / 2, tolerance: 0.01f);
            Assert.Equal(200, (layer.Top.Y + layer.Bottom.W) / 2, tolerance: 0.01f);
        });
    }

    [Fact]
    public void Crest_Unknown_SaysWhatToDo()
    {
        var canvas = new HudCanvas(Font);

        var error = Assert.Throws<ArgumentException>(() =>
            canvas.Crest("nobody", Vector2.Zero, 100, [])
        );

        Assert.Contains("build.py", error.Message);
    }

    [Theory]
    [InlineData(1920, 1080, 1920, 1080)]
    [InlineData(2560, 1080, 2560, 1080)]
    [InlineData(960, 1080, 1920, 2160)]
    [InlineData(1280, 800, 1920, 1200)]
    public void Canvas_HasRoomForA16To9Picture_InEveryWindow(
        uint pixelWidth,
        uint pixelHeight,
        float width,
        float height
    )
    {
        var canvas = new HudCanvas(Font);

        canvas.Clear(pixelWidth, pixelHeight);

        Assert.Equal(width, canvas.Width, tolerance: 0.01f);
        Assert.Equal(height, canvas.Height, tolerance: 0.01f);
    }

    [Fact]
    public void Align_MovesTheTextByItsWidth()
    {
        var canvas = new HudCanvas(Font);
        canvas.Clear(1920, 1080);
        canvas.Text("574", 500, 0, 100, Vector4.One);
        canvas.Text("574", 500, 0, 100, Vector4.One, HudAlign.Right);
        canvas.Text("574", 500, 0, 100, Vector4.One, HudAlign.Center);

        var width = Font.Measure("574") * 100;
        var left = canvas.Quads[0].Top.X;
        Assert.Equal(left - width, canvas.Quads[3].Top.X, tolerance: 0.01f);
        Assert.Equal(left - width / 2, canvas.Quads[6].Top.X, tolerance: 0.01f);
    }

    [Fact]
    public void Line_HasTheSameThicknessInEveryDirection()
    {
        var canvas = new HudCanvas(Font);
        canvas.Clear(1920, 1080);
        canvas.Line(new Vector2(10, 10), new Vector2(40, 50), 8, Vector4.One);

        var line = Assert.Single(canvas.Quads.ToArray());
        var top = new Vector2(line.Top.X, line.Top.Y);
        var bottom = new Vector2(line.Bottom.X, line.Bottom.Y);
        Assert.Equal(8, Vector2.Distance(top, bottom), tolerance: 0.001f);
        Assert.Equal(new Vector2(10, 10), (top + bottom) / 2);
    }

    [Fact]
    public void Segments_FillFromTheLeft_WithTheLastOneCutOff()
    {
        var canvas = new HudCanvas(Font);
        canvas.Clear(1920, 1080);
        canvas.Segments(100, 0, 396, 20, count: 4, share: 0.625f, Vector4.One);

        Assert.Equal(3, canvas.Quads.Length);
        Assert.Equal(100 + 0.625f * 396, canvas.Quads[2].Bottom.X, tolerance: 0.01f);

        canvas.Clear(1920, 1080);
        canvas.Segments(100, 0, 396, 20, count: 4, share: 0, Vector4.One);
        Assert.Equal(0, canvas.Quads.Length);
    }

    [Fact]
    public void Opacity_FadesWhatFollows_UntilTheCanvasIsCleared()
    {
        var canvas = new HudCanvas(Font);
        canvas.Clear(1920, 1080);
        canvas.Opacity = 0.5f;
        canvas.Bar(0, 0, 10, 10, new Vector4(1, 1, 1, 0.8f));
        Assert.Equal(0.4f, canvas.Quads[0].Color.W, tolerance: 0.001f);

        canvas.Clear(1920, 1080);
        canvas.Bar(0, 0, 10, 10, new Vector4(1, 1, 1, 0.8f));
        Assert.Equal(0.8f, canvas.Quads[0].Color.W, tolerance: 0.001f);
    }

    [Fact]
    public void Digits_AreEquallyWide_SoTimesDoNotJitter()
    {
        Assert.Single("0123456789".Select(digit => Font.Measure([digit])).Distinct());
    }

    [Fact]
    public void FullCanvas_IgnoresTheRest()
    {
        var canvas = new HudCanvas(Font);
        canvas.Clear(1920, 1080);
        for (var i = 0; i < HudCanvas.MaxQuads + 10; i++)
        {
            canvas.Bar(0, 0, 10, 10, Vector4.One);
        }

        Assert.Equal(HudCanvas.MaxQuads, canvas.Quads.Length);
    }
}
